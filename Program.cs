using System.Text.Json.Serialization;
using desafioMyde.Common.Extensions;
using desafioMyde.Common.Middleware;
using desafioMyde.Common.OpenApi;
using desafioMyde.Infrastructure.Data;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(opts =>
        opts.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddCustomOpenApi();
builder.Services.AddDatabase(builder.Configuration);
builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddApplicationServices();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddRateLimiting();

var app = builder.Build();

// OpenAPI spec always available; Scalar UI only in non-production environments
app.MapOpenApi();
if (!app.Environment.IsProduction())
{
    app.MapScalarApiReference(opts => opts
        .WithTitle("desafioMyde API")
        .WithDefaultHttpClient(ScalarTarget.CSharp, ScalarClient.HttpClient));
}

app.UseHttpsRedirection();
app.UseRateLimiter();
app.UseMiddleware<ExceptionHandlerMiddleware>();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// Run migrations and seed on startup
await DatabaseSeeder.SeedAsync(app);

app.Run();

// Expose Program class for WebApplicationFactory in integration tests
public partial class Program { }


