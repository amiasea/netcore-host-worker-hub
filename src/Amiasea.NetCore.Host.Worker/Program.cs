using Wolverine;

var builder = Host.CreateApplicationBuilder(args);

builder.UseWolverine(opts =>
{
    var isDebug = builder.Configuration["Configuration"] == "Debug"
        || !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("CapabilityProjects"));

    if (isDebug)
    {
        opts.RestoreV6Defaults();
    }
});

var host = builder.Build();
host.Run();
