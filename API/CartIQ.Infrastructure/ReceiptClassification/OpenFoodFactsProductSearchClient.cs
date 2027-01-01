using System.Text;
using System.Text.RegularExpressions;
using CartIQ.Application.ReceiptClassification.Interfaces;
using CartIQ.Domain.Entities.Products;
using CartIQ.Domain.Utils;
using CartIQ.Infrastructure.ReceiptClassification.OpenFoodHttpClient;

namespace CartIQ.Infrastructure.ReceiptClassification;

/// <summary>
/// <see cref="IProductEnricher"/> backed by Open Food Facts: cleans the inferred name into a search term,
/// then lets the client search and map. Classification and persistence stay with the caller.
/// </summary>
public sealed class OpenFoodFactsProductSearchClient : IProductsSearchClient
{
    private const int MinSearchTermLength = 2;
    private const int MaxSearchTermLength = 100;

    private static readonly Regex Whitespace = new(@"\s+", RegexOptions.Compiled);

    private readonly OpenFoodFactsHttpClient _client;

    public OpenFoodFactsProductSearchClient(OpenFoodFactsHttpClient client) => _client = client;

    public async Task<IReadOnlyList<Product>> SearchAsync(string productName,
        int pageIndex,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var searchTerm = ToSearchTerm(productName);
        if (searchTerm is null)
            return Array.Empty<Product>();

        return await _client.SearchProductsAsync(searchTerm, pageIndex, pageSize, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Receipt-derived names are messy: control characters, line breaks, runs of spaces, sometimes very long.
    /// Returns null when nothing searchable is left.
    /// </summary>
    internal static string? ToSearchTerm(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return null;

        var visible = new StringBuilder(name.Length);
        foreach (var c in name)
            if (!char.IsControl(c) || char.IsWhiteSpace(c))
                visible.Append(c);

        var term = Whitespace.Replace(visible.ToString(), " ").Trim();
        if (term.Length > MaxSearchTermLength)
            term = term[..MaxSearchTermLength].TrimEnd();

        return term.Length >= MinSearchTermLength ? term : null;
    }
}
