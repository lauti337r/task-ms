using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using TaskTracker.Api.Controllers;
using TaskTracker.Application.Common;
using TaskTracker.Application.Tasks;
using TaskTracker.Domain.Tasks;

namespace TaskTracker.Api.Tests.Controllers;

/// <summary>Unit tests: the controller only maps HTTP to the service and results to status codes.</summary>
public class TasksControllerTests
{
    private static readonly Guid UserId = Guid.Parse("55555555-5555-5555-5555-555555555555");
    private static readonly CancellationToken Ct = CancellationToken.None;
    private static readonly TaskResponse Sample = new(
        Guid.Parse("66666666-6666-6666-6666-666666666666"), "Title", null, TaskItemStatus.Todo, null, DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch);

    private readonly ITaskService _service = Substitute.For<ITaskService>();
    private readonly TasksController _controller;

    public TasksControllerTests()
    {
        _controller = new TasksController(_service)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", UserId.ToString())], "Test")),
                },
            },
        };
    }

    [Fact]
    public async Task List_ReturnsOkWithTheCallersTasks()
    {
        _service.ListAsync(UserId, Ct).Returns([Sample]);

        var response = await _controller.List(Ct);

        response.Result.Should().BeOfType<OkObjectResult>().Which.Value.Should().BeEquivalentTo(new[] { Sample });
    }

    [Fact]
    public async Task Get_WhenFound_ReturnsOk()
    {
        _service.GetAsync(UserId, Sample.Id, Ct).Returns(Result<TaskResponse>.Success(Sample));

        var response = await _controller.Get(Sample.Id, Ct);

        response.Result.Should().BeOfType<OkObjectResult>().Which.Value.Should().Be(Sample);
    }

    [Fact]
    public async Task Get_WhenNotFound_Returns404Problem()
    {
        _service.GetAsync(UserId, Sample.Id, Ct).Returns(Result<TaskResponse>.NotFound());

        var response = await _controller.Get(Sample.Id, Ct);

        ProblemStatus(response.Result).Should().Be(StatusCodes.Status404NotFound);
    }

    [Fact]
    public async Task Create_WhenValid_Returns201PointingAtTheNewTask()
    {
        var request = new CreateTaskRequest { Title = "Title" };
        _service.CreateAsync(UserId, request, Ct).Returns(Result<TaskResponse>.Success(Sample));

        var response = await _controller.Create(request, Ct);

        var created = response.Result.Should().BeOfType<CreatedAtActionResult>().Subject;
        created.ActionName.Should().Be(nameof(TasksController.Get));
        created.RouteValues.Should().Contain("id", Sample.Id);
        created.Value.Should().Be(Sample);
    }

    [Fact]
    public async Task Create_WhenInvalid_Returns400WithFieldErrors()
    {
        var request = new CreateTaskRequest { Title = "" };
        _service.CreateAsync(UserId, request, Ct)
            .Returns(Result<TaskResponse>.Invalid(new Dictionary<string, string[]> { ["title"] = ["Title is required."] }));

        var response = await _controller.Create(request, Ct);

        var problem = response.Result.Should().BeOfType<ObjectResult>().Subject;
        problem.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        problem.Value.Should().BeOfType<ValidationProblemDetails>().Which.Errors.Should().ContainKey("title");
    }

    [Fact]
    public async Task Update_WhenValid_ReturnsOk()
    {
        var request = new UpdateTaskRequest { Title = "Title", Status = TaskItemStatus.Done };
        _service.UpdateAsync(UserId, Sample.Id, request, Ct).Returns(Result<TaskResponse>.Success(Sample));

        var response = await _controller.Update(Sample.Id, request, Ct);

        response.Result.Should().BeOfType<OkObjectResult>().Which.Value.Should().Be(Sample);
    }

    [Fact]
    public async Task Update_WhenNotFound_Returns404Problem()
    {
        var request = new UpdateTaskRequest { Title = "Title", Status = TaskItemStatus.Done };
        _service.UpdateAsync(UserId, Sample.Id, request, Ct).Returns(Result<TaskResponse>.NotFound());

        var response = await _controller.Update(Sample.Id, request, Ct);

        ProblemStatus(response.Result).Should().Be(StatusCodes.Status404NotFound);
    }

    [Fact]
    public async Task Delete_WhenDeleted_Returns204()
    {
        _service.DeleteAsync(UserId, Sample.Id, Ct).Returns(Result.Success());

        var response = await _controller.Delete(Sample.Id, Ct);

        response.Should().BeOfType<NoContentResult>();
    }

    [Fact]
    public async Task Delete_WhenNotFound_Returns404Problem()
    {
        _service.DeleteAsync(UserId, Sample.Id, Ct).Returns(Result.NotFound());

        var response = await _controller.Delete(Sample.Id, Ct);

        ProblemStatus(response).Should().Be(StatusCodes.Status404NotFound);
    }

    private static int? ProblemStatus(IActionResult? result)
    {
        var problem = result.Should().BeOfType<ObjectResult>().Subject;
        problem.Value.Should().BeAssignableTo<ProblemDetails>();
        return problem.StatusCode;
    }
}
