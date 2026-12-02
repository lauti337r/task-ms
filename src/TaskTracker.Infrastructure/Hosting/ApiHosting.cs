using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using TaskTracker.Infrastructure.Persistence;
using TaskTracker.Infrastructure.Security;

namespace TaskTracker.Infrastructure.Hosting;

/// <summary>
/// Everything the two APIs have in common, so each Program.cs reads as a
/// short list of steps (DECISIONS.md D30).
/// </summary>
public static class ApiHosting
{
    public static WebApplicationBuilder AddTaskTrackerApi(this WebApplicationBuilder builder, string title)
    {
        var services = builder.Services;

        services.AddControllers(options =>
                // Validation errors use the JSON (camelCase) names, matching the service's errors.
                options.ModelMetadataDetailsProviders.Add(new SystemTextJsonValidationMetadataProvider()))
            .AddJsonOptions(options =>
                // "Todo" / "InProgress" / "Done" only; numbers are rejected (D10).
                options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));
        services.AddProblemDetails();
        services.AddHealthChecks();

        // Nothing here uses DataProtection (JWTs are signed with Jwt:SigningKey), but
        // AddAuthentication registers it and its startup service still initialises a
        // file key ring, logging two "keys not persisted/encrypted" warnings. Use an
        // in-memory provider and silence only those two loggers, so any other
        // DataProtection warning still shows.
        services.AddDataProtection().UseEphemeralDataProtectionProvider();
        builder.Logging.AddFilter("Microsoft.AspNetCore.DataProtection.Repositories.FileSystemXmlRepository", LogLevel.Error);
        builder.Logging.AddFilter("Microsoft.AspNetCore.DataProtection.KeyManagement.XmlKeyManager", LogLevel.Error);
        services.AddTaskTrackerCore();

        AddJwtAuthentication(services);
        AddConfiguredCors(services);
        AddOpenApiWithBearer(services, title);
        return builder;
    }

    /// <summary>Middleware, endpoints, then database migration (and Development seed) before serving.</summary>
    public static async Task RunTaskTrackerApiAsync(this WebApplication app, string swaggerSegment, string title)
    {
        app.UseExceptionHandler();
        app.UseStatusCodePages();

        if (app.Environment.IsDevelopment())
        {
            // Served under the same path the gateway exposes, so no URL rewriting is needed.
            app.MapOpenApi($"/swagger/{swaggerSegment}/{{documentName}}.json");
            app.UseSwaggerUI(options =>
            {
                options.RoutePrefix = $"swagger/{swaggerSegment}";
                options.SwaggerEndpoint("v1.json", title);
                options.DocumentTitle = title;
            });
        }

        app.UseCors();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();
        app.MapHealthChecks("/health");

        await app.Services.GetRequiredService<DatabaseInitializer>().InitializeAsync(app.Lifetime.ApplicationStopping);
        await app.RunAsync();
    }

    private static void AddJwtAuthentication(IServiceCollection services)
    {
        services.AddOptions<JwtOptions>()
            .BindConfiguration(JwtOptions.SectionName)
            .Validate(o => !string.IsNullOrWhiteSpace(o.Issuer) && !string.IsNullOrWhiteSpace(o.Audience), "Jwt:Issuer and Jwt:Audience are required.")
            .Validate(o => Encoding.UTF8.GetByteCount(o.SigningKey) >= JwtOptions.MinimumKeyBytes, $"Jwt:SigningKey must be at least {JwtOptions.MinimumKeyBytes} bytes.")
            .Validate(o => o.LifetimeMinutes > 0, "Jwt:LifetimeMinutes must be positive.")
            .ValidateOnStart();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearer, jwt) =>
            {
                bearer.TokenValidationParameters = jwt.Value.CreateValidationParameters();
                bearer.MapInboundClaims = false; // keep "sub" and "email" as issued
            });
        services.AddAuthorization();
    }

    /// <summary>
    /// Allowed origins come from Cors:AllowedOrigins (built from PUBLIC_HOST in .env).
    /// CORS only restrains browsers; the JWT is what protects the endpoints.
    /// </summary>
    private static void AddConfiguredCors(IServiceCollection services)
    {
        services.AddCors();
        services.AddOptions<CorsOptions>().Configure<IConfiguration>((cors, configuration) =>
        {
            var origins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
            cors.AddDefaultPolicy(policy => policy
                .WithOrigins(origins)
                .WithMethods("GET", "POST", "PUT", "DELETE")
                .WithHeaders("Authorization", "Content-Type"));
        });
    }

    private static void AddOpenApiWithBearer(IServiceCollection services, string title) =>
        services.AddOpenApi(options => options.AddDocumentTransformer((document, _, _) =>
        {
            document.Info.Title = title;
            document.Components ??= new OpenApiComponents();
            document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
            document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Paste the token from POST /api/auth/login.",
            };
            document.Security = [new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference("Bearer", document)] = [] }];
            return Task.CompletedTask;
        }));
}
