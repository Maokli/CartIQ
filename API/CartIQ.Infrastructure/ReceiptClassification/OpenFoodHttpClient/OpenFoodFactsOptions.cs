namespace CartIQ.Infrastructure.ReceiptClassification.OpenFoodHttpClient;

/// <summary>Bound from the "OpenFoodFacts" configuration section.</summary>
public sealed class OpenFoodFactsOptions
{
    public const string SectionName = "OpenFoodFacts";

    /// <summary>Production: https://world.openfoodfacts.org/  Staging: https://world.openfoodfacts.net/</summary>
    public string BaseUrl { get; set; } = "https://world.openfoodfacts.org/";

    /// <summary>Goes into the User-Agent as "AppName/AppVersion (ContactEmail)", which OFF asks every client to send.</summary>
    public string AppName { get; set; } = "CartIQ";
    public string AppVersion { get; set; } = "1.0";

    /// <summary>Required. A real contact address: requests that look like anonymous bots get throttled or blocked.</summary>
    public string ContactEmail { get; set; } = string.Empty;

    /// <summary>Retries on 429/5xx with exponential backoff (2s, 4s, 8s + jitter). 0 disables.</summary>
    public int MaxRetries { get; set; } = 3;

    /// <summary>
    /// Minimum gap between two requests, shared by the whole application. OFF allows 10 searches/min/IP,
    /// so 6 s keeps you under the limit. Use 00:00:00 to disable (e.g. against a local fake).
    /// </summary>
    public TimeSpan MinRequestInterval { get; set; } = TimeSpan.FromSeconds(6);

    /// <summary>Only needed for the staging server (documented credentials: off / off).</summary>
    public string? BasicAuthUsername { get; set; }
    public string? BasicAuthPassword { get; set; }
}
