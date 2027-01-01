using System.Net.Http.Headers;
using System.Text;
using CartIQ.Application.ReceiptClassification.Interfaces;
using CartIQ.Infrastructure.ReceiptClassification.OpenFoodHttpClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace CartIQ.Infrastructure.ReceiptClassification;

public static class ReceiptClassificationServiceCollectionExtensions
{
    /// <summary>Registers <see cref="IProductEnricher"/> (Open Food Facts), options bound from the "OpenFoodFacts" section.</summary>
    public static IServiceCollection AddOpenFoodFactsProductEnricher(
        this IServiceCollection services, IConfiguration configuration)
    {
        AddValidatedOptions(services).Bind(configuration.GetSection(OpenFoodFactsOptions.SectionName));
        return AddOpenFoodFactsServices(services);
    }

    /// <summary>Same, configured in code (tests, quick setups).</summary>
    public static IServiceCollection AddOpenFoodFactsProductEnricher(
        this IServiceCollection services, Action<OpenFoodFactsOptions> configure)
    {
        AddValidatedOptions(services).Configure(configure);
        return AddOpenFoodFactsServices(services);
    }

    private static OptionsBuilder<OpenFoodFactsOptions> AddValidatedOptions(IServiceCollection services) =>
        services.AddOptions<OpenFoodFactsOptions>()
            .Validate(o => IsPlausibleEmail(o.ContactEmail),
                $"{OpenFoodFactsOptions.SectionName}:ContactEmail must be set to a real contact address " +
                "(Open Food Facts requires it in the User-Agent).")
            .Validate(o => Uri.TryCreate(o.BaseUrl, UriKind.Absolute, out _),
                $"{OpenFoodFactsOptions.SectionName}:BaseUrl must be an absolute URL.")
            .Validate(o => o.MaxRetries >= 0,
                $"{OpenFoodFactsOptions.SectionName}:MaxRetries must be 0 or more.")
            .Validate(o => o.MinRequestInterval >= TimeSpan.Zero,
                $"{OpenFoodFactsOptions.SectionName}:MinRequestInterval must not be negative.")
            .ValidateOnStart();

    private static IServiceCollection AddOpenFoodFactsServices(IServiceCollection services)
    {
        // Stateless / shared across the app. The throttle MUST be a singleton (typed HttpClients are transient).
        services.TryAddSingleton<OpenFoodFactsProductMapper>();
        services.TryAddSingleton<OpenFoodFactsRequestThrottle>();

        services.AddHttpClient<OpenFoodFactsHttpClient>(ConfigureHttpClient);
        services.TryAddScoped<IProductsSearchClient, OpenFoodFactsProductSearchClient>();
        return services;
    }

    private static void ConfigureHttpClient(IServiceProvider services, HttpClient http)
    {
        var options = services.GetRequiredService<IOptions<OpenFoodFactsOptions>>().Value;

        http.BaseAddress = new Uri(options.BaseUrl);

        // OFF: "AppName/Version (contact)". Requests that look like anonymous bots get throttled/blocked.
        http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue(options.AppName, options.AppVersion));
        http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue($"({options.ContactEmail})"));

        if (!string.IsNullOrEmpty(options.BasicAuthUsername))
        {
            var credentials = Convert.ToBase64String(
                Encoding.UTF8.GetBytes($"{options.BasicAuthUsername}:{options.BasicAuthPassword}"));
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", credentials);
        }
    }

    private static bool IsPlausibleEmail(string? value) =>
        !string.IsNullOrWhiteSpace(value) && value.Contains('@') && !value.Contains(' ');
}
