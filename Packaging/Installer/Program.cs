using System.Diagnostics;
using System.IO.Compression;
using System.Reflection;
using System.Windows.Forms;

namespace BreakReminderInstaller;

internal static class Program
{
    private static readonly (string ResourceName, string FileName)[] EmbeddedFiles =
    [
        ("BreakReminderPayload.zip", "BreakReminderPayload.zip"),
        ("Install-BreakReminder.ps1", "Install-BreakReminder.ps1"),
        ("Uninstall-BreakReminder.ps1", "Uninstall-BreakReminder.ps1")
    ];

    [STAThread]
    private static int Main()
    {
        var stagingDirectory = Path.Combine(
            Path.GetTempPath(),
            $"BreakReminderSetup-{Guid.NewGuid():N}");

        try
        {
            Directory.CreateDirectory(stagingDirectory);
            ExtractEmbeddedFiles(stagingDirectory);

            var installScript = Path.Combine(stagingDirectory, "Install-BreakReminder.ps1");
            using var installer = Process.Start(new ProcessStartInfo
            {
                FileName = "powershell.exe",
                WorkingDirectory = stagingDirectory,
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden,
                ArgumentList =
                {
                    "-NoProfile",
                    "-ExecutionPolicy",
                    "Bypass",
                    "-File",
                    installScript
                }
            });

            if (installer is null)
            {
                throw new InvalidOperationException("Windows PowerShell could not be started.");
            }

            installer.WaitForExit();
            if (installer.ExitCode != 0)
            {
                throw new InvalidOperationException($"The installation script exited with code {installer.ExitCode}.");
            }

            return 0;
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                $"Break Reminder could not be installed.\n\n{exception.Message}",
                "Break Reminder Setup",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return 1;
        }
        finally
        {
            TryDeleteDirectory(stagingDirectory);
        }
    }

    private static void ExtractEmbeddedFiles(string stagingDirectory)
    {
        var assembly = Assembly.GetExecutingAssembly();

        foreach (var (resourceName, fileName) in EmbeddedFiles)
        {
            using var resource = assembly.GetManifestResourceStream(resourceName)
                ?? throw new InvalidOperationException($"Installer resource is missing: {resourceName}");
            using var output = File.Create(Path.Combine(stagingDirectory, fileName));
            resource.CopyTo(output);
        }

        var payloadZip = Path.Combine(stagingDirectory, "BreakReminderPayload.zip");
        using var archive = ZipFile.OpenRead(payloadZip);
        if (!archive.Entries.Any(entry => string.Equals(entry.FullName, "BreakReminder.exe", StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException("The installer payload does not contain BreakReminder.exe.");
        }
    }

    private static void TryDeleteDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
        }
        catch
        {
            // Temporary cleanup is best effort and must not mask an install result.
        }
    }
}
