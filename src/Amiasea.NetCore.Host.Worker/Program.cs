using Azure.Identity;
using Amiasea.NetCore.Host.Worker;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration.AzureAppConfiguration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using OpenAI;
using Quartz;
using System.ClientModel;
using Wolverine;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls("http://+:8081");

var connectionString = builder.Configuration["AppConfiguration:ConnectionString"];
var endpoint = builder.Configuration["AppConfiguration:Endpoint"];

if (!string.IsNullOrWhiteSpace(connectionString))
{
    builder.Configuration.AddAzureAppConfiguration(options =>
    {
        options.Connect(connectionString);
    });
}
else if (!string.IsNullOrWhiteSpace(endpoint) && Uri.TryCreate(endpoint, UriKind.Absolute, out var uri))
{
    builder.Configuration.AddAzureAppConfiguration(options =>
    {
        options.Connect(uri, new DefaultAzureCredential());
    });
}

builder.UseWolverine(opts =>
{
});
builder.AddQuartz();
builder.AddQuartzHostedService();

var llmBaseUrl = builder.Configuration["LiteLLM:BaseUrl"];
var llmApiKey = builder.Configuration["LiteLLM:ApiKey"];
var llmProbe = new LlmLivenessProbe(
    builder.Configuration["LlmLiveness:Model"] ?? "default",
    builder.Configuration["LlmLiveness:Prompt"] ?? "ping");

builder.Services.AddHealthChecks()
    .AddCheck("self", () => HealthCheckResult.Healthy(), ["live"]);

builder.Services.AddSingleton(llmProbe);

if (!string.IsNullOrWhiteSpace(llmBaseUrl))
{
    builder.Services.AddHttpClient("llm", (_, client) =>
    {
        client.BaseAddress = new Uri(llmBaseUrl);
    });

    builder.Services.AddSingleton<IChatClient>(sp =>
    {
        var httpClient = sp.GetRequiredService<IHttpClientFactory>().CreateClient("llm");
        var openAiClient = new OpenAIClient(
            new ApiKeyCredential(llmApiKey ?? string.Empty),
            new OpenAIClientOptions { Endpoint = httpClient.BaseAddress! });
        return openAiClient.GetChatClient(llmProbe.Model).AsIChatClient();
    });

    builder.Services.AddHealthChecks().AddCheck<LlmLivenessHealthCheck>("llm-liveness");
}

var app = builder.Build();

app.MapHealthChecks("/health");
app.MapHealthChecks("/alive", new HealthCheckOptions
{
    Predicate = r => r.Tags.Contains("live")
});

await WaitForHealthyAsync(app.Services, app.Configuration, CancellationToken.None);

static async Task WaitForHealthyAsync(
    IServiceProvider services,
    IConfiguration configuration,
    CancellationToken cancellationToken)
{
    var timeout = TimeSpan.FromSeconds(
        configuration.GetValue("Health:StartupTimeoutSeconds", 120));
    var interval = TimeSpan.FromSeconds(
        configuration.GetValue("Health:StartupRetryIntervalSeconds", 2));

    var healthCheckService = services.GetRequiredService<HealthCheckService>();
    var deadline = DateTime.UtcNow + timeout;

    while (DateTime.UtcNow < deadline)
    {
        var report = await healthCheckService.CheckHealthAsync(cancellationToken);
        if (report.Status == HealthStatus.Healthy)
        {
            return;
        }

        await Task.Delay(interval, cancellationToken);
    }

    var finalReport = await healthCheckService.CheckHealthAsync(cancellationToken);
    Console.Error.WriteLine($"Host failed to become healthy within {timeout}.");
    foreach (var entry in finalReport.Entries)
    {
        Console.Error.WriteLine($"  {entry.Key}: {entry.Value.Status} - {entry.Value.Description}");
    }

    Environment.Exit(1);
}

await app.RunAsync();