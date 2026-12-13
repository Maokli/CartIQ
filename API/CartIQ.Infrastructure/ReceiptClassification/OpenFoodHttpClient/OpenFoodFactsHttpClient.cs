using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using CartIQ.Infrastructure.ReceiptClassification.OpenFoodHttpClient.Converter;
using CartIQ.Infrastructure.ReceiptClassification.OpenFoodHttpClient.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenFoodFacts.Api;
using StackExchange.Redis;
using Product = CartIQ.Domain.Entities.Products.Product;

namespace CartIQ.Infrastructure.ReceiptClassification.OpenFoodHttpClient;

/// <summary>
/// Calls Open Food Facts' product-name search:
///   GET /cgi/search.pl?search_terms={name}&amp;search_simple=1&amp;action=process&amp;json=1
///
/// Why not /api/v2/search? v2 has no full-text parameter (documented limitation), so name search
/// is only available through this legacy v1 endpoint (or the separate Search-a-licious service).
///
/// Two levels of API:
///   * <see cref="SearchProductsAsync"/> : name in, CartIQ <see cref="Product"/> entities out (uses the mapper).
///   * <see cref="SearchByNameAsync"/>   : the raw, 1:1 OFF response.
/// </summary>
public sealed class OpenFoodFactsHttpClient
{
    /// <summary>Options required to map the API 1:1 onto the model classes. Reuse them if you deserialize elsewhere.</summary>
    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        // C# PascalCase <-> API snake_case. Names with digits/hyphens carry explicit [JsonPropertyName].
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        // API sometimes sends numbers as strings ("count": "24").
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
        Converters =
        {
            new FlexibleStringConverter(),
            new FlexibleStringListConverter(),
        },
    };

    private readonly HttpClient _http;
    private readonly OpenFoodFactsProductMapper _mapper;
    private readonly OpenFoodFactsRequestThrottle _throttle;
    private readonly OpenFoodFactsOptions _options;
    private readonly ILogger<OpenFoodFactsHttpClient> _logger;
    private readonly IConnectionMultiplexer _cache;

    /// <remarks>BaseAddress, User-Agent and credentials are configured once, in the DI registration.</remarks>
    public OpenFoodFactsHttpClient(
        HttpClient http,
        OpenFoodFactsProductMapper mapper,
        OpenFoodFactsRequestThrottle throttle,
        IOptions<OpenFoodFactsOptions> options,
        ILogger<OpenFoodFactsHttpClient> logger,
        IConnectionMultiplexer cache)
    {
        _http = http;
        _mapper = mapper;
        _throttle = throttle;
        _options = options.Value;
        _logger = logger;
        _cache = cache;
    }

    // ------------------------------------------------------------------------------------------
    // Public API
    // ------------------------------------------------------------------------------------------

    /// <summary>Searches by name and maps the hits to entities. Hits without barcode/name are skipped, duplicates removed.</summary>
    /// <param name="maxResults">Requested page size (1-100). The result can be shorter after filtering.</param>
    public async Task<IReadOnlyList<Product>> SearchProductsAsync(
        string name,
        int maxResults = 10,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxResults, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(maxResults, 100);

        var response = await SearchByNameAsync(
            name, page: 1, pageSize: maxResults,
            fields: OpenFoodFactsProductMapper.RequiredFields,
            cancellationToken: cancellationToken).ConfigureAwait(false);

        var products = _mapper.ToEntities(response.Products);

        _logger.LogDebug("Open Food Facts '{Name}': {Raw} hit(s), {Mapped} usable product(s)",
            name, response.Products.Count, products.Count);

        return products;
    }

    /// <summary>Raw search: the complete, 1:1 mapped OFF response.</summary>
    /// <param name="name">Free-text product name, e.g. "nutella".</param>
    /// <param name="page">1-based page number.</param>
    /// <param name="pageSize">Results per page.</param>
    /// <param name="fields">Optional field whitelist (e.g. "code","product_name"). Null returns the full product; limiting it is lighter on OFF's servers.</param>
    public async Task<ProductSearchResponse> SearchByNameAsync(
        string name,
        int page = 1,
        int pageSize = 24,
        IEnumerable<string>? fields = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        var cacheDatabase = _cache.GetDatabase();
        var url = BuildSearchUrl(name, page, pageSize, fields);
        var cachedResult = await cacheDatabase.StringGetAsync(url);

        var json = string.Empty;
        if (cachedResult.HasValue)
        {
            json = cachedResult;
            _logger.LogDebug($"Retrieved cached result for {url}");
        }
        else
        {
            json = await GetJsonWithRetriesAsync(url, cancellationToken)
                .ConfigureAwait(false);
            
            await cacheDatabase.StringSetAsync(url, json, TimeSpan.FromDays(10), When.NotExists);
        }

        var result = Deserialize(json);
        LogMappingWarnings(result.MappingWarnings);
        return result;
    }

    /// <summary>
    /// Parses a search response. Values that don't fit the model are dropped and listed in
    /// <see cref="ProductSearchResponse.MappingWarnings"/> instead of failing the whole document.
    /// </summary>
    public static ProductSearchResponse Deserialize(string json)
    {
        var root = JsonNode.Parse(json) ?? throw new JsonException("Open Food Facts returned an empty JSON document.");
        var warnings = new List<string>();
        root = ResponseSanitizer.Sanitize(root, typeof(ProductSearchResponse), warnings);

        var result = root.Deserialize<ProductSearchResponse>(JsonOptions)
                     ?? throw new JsonException("Open Food Facts returned an empty JSON document.");
        result.MappingWarnings = warnings;
        return result;
    }

    // ------------------------------------------------------------------------------------------
    // Transport helpers
    // ------------------------------------------------------------------------------------------

    private static string BuildSearchUrl(string name, int page, int pageSize, IEnumerable<string>? fields)
    {
        var url = $"cgi/search.pl?search_terms={Uri.EscapeDataString(name)}" +
                  $"&search_simple=1&action=process&json=1&page={page}&page_size={pageSize}";

        return fields is null
            ? url
            : $"{url}&fields={Uri.EscapeDataString(string.Join(',', fields))}";
    }

    /// <summary>GET with the shared request throttle and retry/backoff on 429/5xx. Returns the response body.</summary>
    private async Task<string> GetJsonWithRetriesAsync(string relativeUrl, CancellationToken cancellationToken)
    {
        for (var attempt = 0; ; attempt++)
        {
            await _throttle.WaitTurnAsync(cancellationToken).ConfigureAwait(false);

            using var response = await _http.GetAsync(relativeUrl, cancellationToken).ConfigureAwait(false);

            if (response.IsSuccessStatusCode)
                return await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

            if (!IsRetryable(response.StatusCode) || attempt >= _options.MaxRetries)
                throw CreateHttpFailure(response.StatusCode);

            var delay = ComputeRetryDelay(attempt);
            _logger.LogWarning("Open Food Facts answered {Status}; retry {Attempt}/{Max} in {Delay:0.0}s",
                (int)response.StatusCode, attempt + 1, _options.MaxRetries, delay.TotalSeconds);

            await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
        }
    }

    private static bool IsRetryable(HttpStatusCode status) =>
        status == HttpStatusCode.TooManyRequests || (int)status >= 500;

    /// <summary>2s, 4s, 8s ... plus up to 1s of jitter.</summary>
    private static TimeSpan ComputeRetryDelay(int attempt) =>
        TimeSpan.FromSeconds(2 * Math.Pow(2, attempt)) + TimeSpan.FromMilliseconds(Random.Shared.Next(0, 1000));

    private static HttpRequestException CreateHttpFailure(HttpStatusCode status)
    {
        var hint = status == HttpStatusCode.ServiceUnavailable
            ? " Open Food Facts answers 503 when a rate limit (10 searches/min/IP, plus global limits) is hit, " +
              "when the server is overloaded, or when a page isn't served to anonymous/bot-looking clients. " +
              "Check OpenFoodFacts:ContactEmail (it goes into the User-Agent)."
            : string.Empty;

        return new HttpRequestException($"Open Food Facts returned {(int)status} ({status}).{hint}", null, status);
    }

    private void LogMappingWarnings(IReadOnlyCollection<string> warnings)
    {
        if (warnings.Count == 0)
            return;

        _logger.LogWarning(
            "Open Food Facts: {Count} value(s) didn't match the model and were dropped (first: {First})",
            warnings.Count, warnings.First());

        foreach (var warning in warnings)
            _logger.LogDebug("Open Food Facts mapping warning {Warning}", warning);
    }
}
