using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using QuranCircles.Api.Errors;
using QuranCircles.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseDefaultServiceProvider(options =>
{
    options.ValidateOnBuild = true;
    options.ValidateScopes = true;
});

builder.Logging.ClearProviders().AddJsonConsole();

builder.Services.AddControllers(options =>
    options.ModelMetadataDetailsProviders.Add(new SystemTextJsonValidationMetadataProvider()));
builder.Services.AddProblemDetails(options =>
    options.CustomizeProblemDetails = ApiProblemDetails.Customize);
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddDataServices(builder.Configuration);

if (builder.Environment.IsDevelopment())
{
    builder.Services.AddOpenApi("v1", options =>
        options.AddDocumentTransformer((document, _, _) =>
        {
            document.Info.Title = "Quran Circles API";
            document.Info.Version = "v1";
            return Task.CompletedTask;
        }));
}

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages(context => ApiProblemDetails.WriteAsync(context.HttpContext));

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.DocumentTitle = "Quran Circles API";
        options.SwaggerEndpoint("/openapi/v1.json", "Quran Circles API v1");
    });
}

app.MapControllers();
app.Run();
