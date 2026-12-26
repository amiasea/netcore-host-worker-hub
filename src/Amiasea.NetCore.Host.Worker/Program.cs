using JasperFx;
using JasperFx.CodeGeneration;
using Wolverine;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.CritterStackDefaults(x =>
{
    x.Production.GeneratedCodeMode = TypeLoadMode.Dynamic;
});

builder.UseWolverine(opts =>
{
  
});

var host = builder.Build();
host.Run();
