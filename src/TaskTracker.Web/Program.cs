// MVC host for the Angular production build (copied into wwwroot by the Dockerfile).
// It knows nothing about tasks or users: it serves files, /config.json and security headers.
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();

var app = builder.Build();

var apiOrigin = builder.Configuration["ApiBaseUrl"] ?? "";
var contentSecurityPolicy = string.Join("; ",
    "default-src 'self'",
    "script-src 'self'",
    "style-src 'self' 'unsafe-inline'", // Angular injects component styles at runtime
    "img-src 'self' data:",
    "font-src 'self'",
    $"connect-src 'self' {apiOrigin}".TrimEnd(),
    "object-src 'none'",
    "base-uri 'self'",
    "form-action 'self'",
    "frame-ancestors 'none'");

app.Use(async (context, next) =>
{
    var headers = context.Response.Headers;
    headers["X-Content-Type-Options"] = "nosniff";
    headers["Referrer-Policy"] = "no-referrer";
    headers["X-Frame-Options"] = "DENY";
    headers.ContentSecurityPolicy = contentSecurityPolicy;
    await next();
});

// Angular names bundles like main-RAPV7PHV.js: those never change, so cache them
// for a year. Everything else (index.html, favicon) is revalidated on each load
// so a new deployment's bundle names are picked up at once.
var staticFiles = new StaticFileOptions
{
    OnPrepareResponse = file => file.Context.Response.Headers.CacheControl =
        HashedAsset().IsMatch(file.File.Name) ? "public, max-age=31536000, immutable" : "no-cache",
};

app.UseDefaultFiles();
app.UseStaticFiles(staticFiles);
app.MapControllers();

// Deep links such as /tasks are Angular routes: serve the app shell.
app.MapFallbackToFile("index.html", staticFiles);

app.Run();

internal static partial class Program
{
    [System.Text.RegularExpressions.GeneratedRegex(@"-[A-Za-z0-9_]{8}\.(?:js|css|woff2?)$")]
    private static partial System.Text.RegularExpressions.Regex HashedAsset();
}
