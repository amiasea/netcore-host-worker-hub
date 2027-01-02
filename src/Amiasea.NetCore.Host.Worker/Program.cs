using Azure.Identity;
using Amiasea.NetCore.Host.Worker;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration.AzureAppConfiguration;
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

await app.RunAsync();