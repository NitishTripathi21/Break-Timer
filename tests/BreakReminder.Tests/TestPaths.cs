namespace BreakReminder.Tests;

/// <summary>
/// Hands out scratch directories under a single per-run root and deletes the
/// root when the run ends. Without this every test leaves a settings file and a
/// log behind in the temp folder, and they accumulate run after run.
/// </summary>
[TestClass]
public static class TestPaths
{
    private static readonly string Root = Path.Combine(
        Path.GetTempPath(),
        "BreakReminderTests",
        $"run-{Guid.NewGuid():N}");

    public static string CreateScratchDirectory()
    {
        var directory = Path.Combine(Root, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        return directory;
    }

    [AssemblyCleanup]
    public static void Cleanup()
    {
        try
        {
            if (Directory.Exists(Root)) Directory.Delete(Root, recursive: true);
        }
        catch
        {
            // A held file handle must not fail an otherwise green run.
        }
    }
}
