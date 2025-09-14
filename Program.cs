using SampleBlazorAIChat.Components;
using SampleBlazorAIChat.Data;
using SampleBlazorAIChat.Services;
using SampleBlazorAIChat.Services.AI;
using SampleBlazorAIChat.Services.Interfaces;
using SampleBlazorAIChat.Services.FileProcessing;
using Microsoft.EntityFrameworkCore;
using MudBlazor.Services;
using Serilog;
using Markdig;

// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft", Serilog.Events.LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File("logs/app-.txt", rollingInterval: RollingInterval.Day)
    .CreateLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);
    builder.Host.UseSerilog();

    // Add services to the container.
    builder.Services.AddRazorComponents()
        .AddInteractiveServerComponents();

    // Add MudBlazor services
    builder.Services.AddMudServices();

    // Configure Entity Framework
    builder.Services.AddDbContext<ApplicationDbContext>(options =>
        options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

    // Add data protection services for API key encryption
    builder.Services.AddDataProtection();

    // Register AI services
    builder.Services.AddScoped<OpenAIProviderService>();
    builder.Services.AddScoped<GeminiProviderService>();
    builder.Services.AddScoped<IAIProviderFactory, AIProviderFactory>();

    // Register configuration service (need to implement this)
    builder.Services.AddScoped<IConfigurationService, ConfigurationService>();

    // Register file processing services
    builder.Services.AddScoped<IFileValidationService, FileValidationService>();
    builder.Services.AddScoped<ITextExtractionService, TextExtractionService>();
    builder.Services.AddScoped<IFileStorageService, FileStorageService>();
    builder.Services.AddScoped<IFileProcessingService, FileProcessingService>();

    // Register conversation management services
    builder.Services.AddScoped<IConversationSearchService, ConversationSearchService>();
    builder.Services.AddScoped<IConversationManagementService, ConversationManagementService>();
    builder.Services.AddScoped<IConversationExportService, ConversationExportService>();
    builder.Services.AddScoped<IAnalyticsService, AnalyticsService>();

    // Register user preference service
    builder.Services.AddScoped<IUserPreferenceService, UserPreferenceService>();

    // Add Markdig services for markdown rendering
    builder.Services.AddSingleton<MarkdownPipeline>(provider =>
    {
        return new MarkdownPipelineBuilder()
            .UseAdvancedExtensions()
            .Build();
    });

    var app = builder.Build();

    // Configure the HTTP request pipeline.
    if (!app.Environment.IsDevelopment())
    {
        app.UseExceptionHandler("/Error", createScopeForErrors: true);
        app.UseHsts();
    }

    app.UseHttpsRedirection();
    app.UseAntiforgery();

    app.MapStaticAssets();
    app.MapRazorComponents<App>()
        .AddInteractiveServerRenderMode();

    Log.Information("Starting SampleBlazorAIChat application");
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
