using TaskTracker.Domain.Tasks;

namespace TaskTracker.Domain.Tests;

public class ArchitectureTests
{
    [Fact]
    public void Domain_DependsOnNothingButTheBaseClassLibrary()
    {
        var references = typeof(TaskRules).Assembly.GetReferencedAssemblies().Select(a => a.Name);

        references.Should().OnlyContain(name => name == "System.Runtime" || name!.StartsWith("System.", StringComparison.Ordinal),
            "the domain is the innermost layer and must not reference other projects or packages");
    }
}
