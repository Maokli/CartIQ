using CartIQ.Application.Common.Interfaces;
using CartIQ.Application.Files.Interfaces;
using CartIQ.Application.Messaging;
using CartIQ.Application.OCR.Interfaces;
using CartIQ.Application.Products.Interfaces;
using CartIQ.Infrastructure.Data;
using CartIQ.Infrastructure.Data.Repositories;
using CartIQ.Infrastructure.FileUpload;
using CartIQ.Infrastructure.Messaging;
using CartIQ.Infrastructure.OCR;
using CartIQ.Infrastructure.Realtime.ReceiptStatus;
using CartIQ.Infrastructure.ReceiptClassification;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OllamaSharp;

namespace CartIQ.Infrastructure;

public static class DependencyInjection
{
    public static void AddInfrastructureServices(this IHostApplicationBuilder builder)
    {
        // TODO: SELECT BASED ON RUNTIME CONFIG

        builder.Services.AddDbContext<ApplicationDbContext>(options =>
        {
            DatabaseConfiguration.Configure(options,  builder.Configuration);
        });
        
        builder.Services.AddScoped<ApplicationDbContextInitializer>();
        builder.Services.AddScoped<IReceiptsRepository, ReceiptsRepository>();
        builder.Services.AddScoped<IReceiptItemsRepository, ReceiptItemsRepository>();
        builder.Services.AddScoped<IProductsRepository, ProductsRepository>();
        builder.Services.AddScoped<IFileUploadService, DiskFileUploadService>();
        builder.Services.AddScoped<IFileMetadataRepository, FileMetadataRepository>();
        builder.Services.AddScoped<IRawOcrResultsRepository, RawOcrResultsRepository>();
        builder.Services.AddScoped<IProductMappingRepository, ProductMappingRepository>();
        builder.Services.AddScoped<IEventPublisher, EventPublisher>();

        // Http clients
        builder.Services.ConfigureHttpClientDefaults(http =>
        {
            http.ConfigureHttpClient(client =>
            {
                client.Timeout = TimeSpan.FromMinutes(10);
            });
        });
        // builder.Services.AddHttpClient<IOcrService, McpOcrAPiOCRService>(client =>
        // {
        //     client.BaseAddress = new Uri(
        //         builder.Configuration["services:ocr:http:0"]!);
        // });
        builder.Services.AddScoped<IOcrService, DummyOCRService>();
        builder.AddOllamaApiClient("llm");
        
        builder.Services.AddChatClient((services) =>
        {
            var ollamaApiClient = (OllamaApiClient)services.GetRequiredService<IOllamaApiClient>();
            
            return ollamaApiClient;
        });
        // Redis
        builder.AddRedisClient(connectionName: "cache");

        builder.Services.AddOpenFoodFactsProductEnricher(builder.Configuration);
    }
    /// <summary>
    /// Registers services that belong only to the presentation layer.
    /// </summary>
    public static void AddRealtimeSpecificInfrastructureServices(this IHostApplicationBuilder builder)
    {
        builder.AddMassTransitRabbitMq("message-broker", 
            massTransitConfiguration: registration =>
            {
                registration.AddConsumer<ReceiptProcessingEventConsumer>();
            }
        );
    }
}