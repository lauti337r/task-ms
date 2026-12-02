using TaskTracker.Application.Tasks;

namespace TaskTracker.Application.Tests;

public class ArchitectureTests
{
    [Fact]
    public void Application_DependsOnlyOnDomainAndBaseClassLibrary()
    {
        var references = typeof(TaskService).Assembly.GetReferencedAssemblies().Select(a => a.Name!);

        references.Should().OnlyContain(
            // netstandard: BCL facade that code-coverage instrumentation adds.
            name => name == "TaskTracker.Domain" || name == "netstandard" || name.StartsWith("System.", StringComparison.Ordinal),
            "the application layer defines ports; infrastructure, ASP.NET Core and Npgsql belong to outer layers");
    }
}
