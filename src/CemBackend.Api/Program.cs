using CemBackend.Api.Extensions;
using CemBackend.Api.Middleware;
using CemBackend.Api.OpenApi;
using CemBackend.Application;
using CemBackend.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Serilog;
using Serilog.Formatting.Compact;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSerilog((services, logger) => logger
    .ReadFrom.Configuration(builder.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext()
    .WriteTo.Console(new RenderedCompactJsonFormatter()), preserveStaticLogger: true);
builder.Services.AddApplication();
builder.Services.AddPresentation();
builder.Services.AddApiDocumentation();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHealthChecks().AddDbContextCheck<ApplicationDbContext>("database");

await using var app = builder.Build();
if (args is ["--create-schema"])
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.EnsureCreatedAsync();
    return;
}

app.UseMiddleware<RequestContextLoggingMiddleware>();
app.UseSerilogRequestLogging(options => options.Logger = app.Services.GetRequiredService<Serilog.ILogger>());
app.UseApiErrors();
app.MapApiDocumentation();
app.MapHealthChecks("/health");
app.MapControllers();
await app.RunAsync();

public partial class Program;
