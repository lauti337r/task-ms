using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskTracker.Application.Tasks;
using TaskTracker.Infrastructure.Hosting;

namespace TaskTracker.Api.Controllers;

#pragma warning disable CS9113 // Stub: parameters are used once implemented.
[ApiController]
[Authorize]
[Route("api/tasks")]
public sealed class TasksController(ITaskService tasks) : ResultControllerBase
{
    [HttpGet]
    public Task<ActionResult<IReadOnlyList<TaskResponse>>> List(CancellationToken cancellationToken) => throw new NotImplementedException();

    [HttpGet("{id:guid}")]
    public Task<ActionResult<TaskResponse>> Get(Guid id, CancellationToken cancellationToken) => throw new NotImplementedException();

    [HttpPost]
    public Task<ActionResult<TaskResponse>> Create(CreateTaskRequest request, CancellationToken cancellationToken) => throw new NotImplementedException();

    [HttpPut("{id:guid}")]
    public Task<ActionResult<TaskResponse>> Update(Guid id, UpdateTaskRequest request, CancellationToken cancellationToken) => throw new NotImplementedException();

    [HttpDelete("{id:guid}")]
    public Task<ActionResult> Delete(Guid id, CancellationToken cancellationToken) => throw new NotImplementedException();
}
