using Wolverine;
using Microsoft.Extensions.Configuration.AzureAppConfiguration;
using Azure.Identity;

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

var host = builder.Build();
host.Run();
