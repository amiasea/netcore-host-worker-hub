using Wolverine;

var builder = Host.CreateApplicationBuilder(args);

builder.UseWolverine();

var host = builder.Build();
host.Run();
