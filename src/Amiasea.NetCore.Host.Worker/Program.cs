using Wolverine;
using Microsoft.Extensions.Configuration.AzureAppConfiguration;
using Azure.Identity;

var builder = Host.CreateApplicationBuilder(args);

var appConfigEndpoint = builder.Configuration["Aspire:AppConfiguration:Endpoint"];
if (!string.IsNullOrWhiteSpace(appConfigEndpoint) && Uri.TryCreate(appConfigEndpoint, UriKind.Absolute, out var endpoint))
{
    builder.Configuration.AddAzureAppConfiguration(options =>
    {
        options.Connect(endpoint, new DefaultAzureCredential());
    });
}

builder.UseWolverine(opts =>
{
});

var host = builder.Build();
host.Run();
