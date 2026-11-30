using CartIQ.Infrastructure.ReceiptClassification.OpenFoodHttpClient.Converter;
using CartIQ.Infrastructure.ReceiptClassification.OpenFoodHttpClient.Models;

namespace CartIQ.Infrastructure.ReceiptClassification.OpenFoodHttpClient;

using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;


/// <summary>
/// Calls Open Food Facts' product-name search:
///   GET /cgi/search.pl?search_terms={name}&amp;search_simple=1&amp;action=process&amp;json=1
///
/// Why not /api/v2/search? v2 has no full-text parameter (documented limitation), so name search
/// is only available through this legacy v1 endpoint (or the separate Search-a-licious service).
///
/// OFF limits search to 10 requests/min/IP and answers HTTP 503 when limits (or its global limits) are hit.
/// </summary>
public sealed class OpenFoodFactsHttpClient
{
    public const string DefaultBaseAddress = "https://world.openfoodfacts.org/";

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

    private readonly HttpClient _http;

    /// <summary>How many times to retry on 429/5xx (exponential backoff 2s, 4s, 8s + jitter). 0 disables retries.</summary>
    public int MaxRetries { get; set; } = 3;

    /// <summary>Optional progress/diagnostic sink (e.g. Console.WriteLine).</summary>
    public Action<string>? Log { get; set; }

    /// <param name="http">
    /// Works with IHttpClientFactory typed clients. BaseAddress is filled in if missing.
    /// IMPORTANT: OFF asks every client to send a descriptive User-Agent "AppName/Version (contact@email)";
    /// requests that look like bots are throttled/blocked. A placeholder is added only if none is set.
    /// </param>
    public OpenFoodFactsHttpClient(HttpClient http)
    {
        _http = http;
        _http.BaseAddress ??= new Uri(DefaultBaseAddress);

        if (_http.DefaultRequestHeaders.UserAgent.Count == 0)
            _http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("CartIQ", "1.0"));
    }

    /// <summary>Searches products by name.</summary>
    /// <param name="name">Free-text product name, e.g. "nutella".</param>
    /// <param name="page">1-based page number.</param>
    /// <param name="pageSize">Results per page (the site offers 20/50/100/250/500/1000).</param>
    /// <param name="fields">Optional field whitelist (e.g. "code","product_name"). Null returns the full product. Prefer limiting this: it is lighter on OFF's servers.</param>
    public async Task<ProductSearchResponse> SearchByNameAsync(
        string name,
        int page = 1,
        int pageSize = 24,
        IEnumerable<string>? fields = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var url = $"cgi/search.pl?search_terms={Uri.EscapeDataString(name)}" +
                  $"&search_simple=1&action=process&json=1&page={page}&page_size={pageSize}";

        if (fields is not null)
            url += $"&fields={Uri.EscapeDataString(string.Join(',', fields))}";

        for (var attempt = 0; ; attempt++)
        {
            var response = await _http.GetAsync(url, cancellationToken).ConfigureAwait(false);

            if (response.IsSuccessStatusCode)
            {
                using (response)
                {
                    var json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                    var result = Deserialize(json);
                    foreach (var warning in result.MappingWarnings)
                        Log?.Invoke($"  mapping warning {warning}");
                    return result;
                }
            }

            var status = response.StatusCode;
            response.Dispose();

            var retryable = status == HttpStatusCode.TooManyRequests || (int)status >= 500;
            if (!retryable || attempt >= MaxRetries)
            {
                var hint = status == HttpStatusCode.ServiceUnavailable
                    ? " Open Food Facts answers 503 when a rate limit (10 searches/min/IP, plus global limits) is hit, " +
                      "when the server is overloaded, or when a page isn't served to anonymous/bot-looking clients. " +
                      "Check that your User-Agent is 'AppName/Version (real@email)'."
                    : "";
                throw new HttpRequestException($"Open Food Facts returned {(int)status} ({status}).{hint}", null, status);
            }

            var delay = TimeSpan.FromSeconds(2 * Math.Pow(2, attempt)) + TimeSpan.FromMilliseconds(Random.Shared.Next(0, 1000));
            Log?.Invoke($"  got {(int)status}, retry {attempt + 1}/{MaxRetries} in {delay.TotalSeconds:0.0}s ...");
            await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
        }
    }
}
