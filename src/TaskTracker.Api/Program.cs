using TaskTracker.Infrastructure.Hosting;

// Tasks API: CRUD on the signed-in user's tasks. Shared setup lives in ApiHosting.
const string Title = "TaskTracker Tasks API";

var builder = WebApplication.CreateBuilder(args);
builder.AddTaskTrackerApi(Title);

var app = builder.Build();
await app.RunTaskTrackerApiAsync(swaggerSegment: "tasks", Title);
