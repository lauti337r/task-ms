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

app.UseDefaultFiles();
app.UseStaticFiles();
app.MapControllers();

// Deep links such as /tasks are Angular routes: serve the app shell.
app.MapFallbackToFile("index.html");

app.Run();
