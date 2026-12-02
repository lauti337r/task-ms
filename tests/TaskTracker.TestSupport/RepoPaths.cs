namespace TaskTracker.TestSupport;

public static class RepoPaths
{
    /// <summary>The repository root (the folder holding TaskTracker.slnx).</summary>
    public static string Root { get; } = FindRoot();

    private static string FindRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "TaskTracker.slnx")))
            {
                return dir.FullName;
            }
        }

        throw new InvalidOperationException("Could not find TaskTracker.slnx above the test output folder.");
    }
}
