namespace CemBackend.Api.OpenApi;

internal static class OpenApiExtensions
{
    public static void AddApiDocumentation(this IServiceCollection services)
    {
        services.AddOpenApi("v1", options => options.AddDocumentTransformer((document, _, _) =>
        {
            document.Info.Title = "CemBackend Notes API";
            document.Info.Version = "v1";
            document.Info.Description = "Create, search and edit notes. The summary can lag writes by up to 30 seconds.";
            return Task.CompletedTask;
        }));
    }

    public static void MapApiDocumentation(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
            return;

        app.MapOpenApi();
        app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "CemBackend v1"));
    }
}
