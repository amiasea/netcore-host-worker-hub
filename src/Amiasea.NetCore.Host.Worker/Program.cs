using Wolverine;
using Microsoft.Extensions.Configuration.AzureAppConfiguration;
using Microsoft.Extensions.DependencyInjection;
using Azure.Identity;
using Quartz;

var builder = Host.CreateApplicationBuilder(args);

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

// Quartz scheduler hosted in this process, configured from the "Quartz"
// configuration section (seeded into App Configuration by the AppHost).
// Capabilities register their jobs and triggers through the same service collection.
builder.AddQuartz();
builder.AddQuartzHostedService();

var host = builder.Build();
host.Run();
