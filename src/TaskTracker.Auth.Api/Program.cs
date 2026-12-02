using TaskTracker.Infrastructure.Hosting;

// Auth API: register, login (issues JWTs), /me and /public. Shared setup lives in ApiHosting.
const string Title = "TaskTracker Auth API";

var builder = WebApplication.CreateBuilder(args);
builder.AddTaskTrackerApi(Title);

var app = builder.Build();
await app.RunTaskTrackerApiAsync(swaggerSegment: "auth", Title);
