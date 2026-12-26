using Wolverine;

var builder = Host.CreateApplicationBuilder(args);

builder.UseWolverine(opts =>
{
  
});

var host = builder.Build();
host.Run();
