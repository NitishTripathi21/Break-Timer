using System.ComponentModel;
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

    // The Store runs this unattended. /silent (or /S, /quiet) has to install
    // without a window of its own, without launching the app, and without any
    // error dialog, reporting failure through the exit code instead.
    private static readonly string[] SilentSwitches = ["/silent", "-silent", "/s", "-s", "/quiet", "-quiet"];

    // Scoped to the session rather than the machine: this installs per user, so
    // two users installing at once is not a conflict.
    private const string SetupMutexName = @"Local\BreakReminderSetup";

    [STAThread]
    private static int Main(string[] args)
    {
        var silent = args.Any(a => SilentSwitches.Contains(a, StringComparer.OrdinalIgnoreCase));

        using var mutex = new Mutex(true, SetupMutexName, out var acquired);
        if (!acquired)
        {
            Report(silent, "Break Reminder setup is already running. Finish that first, then try again.");
            return ExitCode.AlreadyInProgress;
        }

        var stagingDirectory = Path.Combine(
            Path.GetTempPath(),
            $"BreakReminderSetup-{Guid.NewGuid():N}");

        try
        {
            Directory.CreateDirectory(stagingDirectory);
            ExtractEmbeddedFiles(stagingDirectory);
            return RunInstallScript(stagingDirectory, silent);
        }
        catch (IOException exception) when (IsDiskFull(exception))
        {
            Report(silent, "There is not enough free disk space to install Break Reminder.");
            return ExitCode.DiskFull;
        }
        catch (UnauthorizedAccessException exception)
        {
            Report(silent, $"Break Reminder could not be installed.\n\n{exception.Message}");
            return ExitCode.PackageRejected;
        }
        catch (Exception exception)
        {
            Report(silent, $"Break Reminder could not be installed.\n\n{exception.Message}");
            return ExitCode.Failure;
        }
        finally
        {
            TryDeleteDirectory(stagingDirectory);
            if (acquired) mutex.ReleaseMutex();
        }
    }

    private static int RunInstallScript(string stagingDirectory, bool silent)
    {
        var installScript = Path.Combine(stagingDirectory, "Install-BreakReminder.ps1");
        var startInfo = new ProcessStartInfo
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
        };

        // Added only when needed: an empty argument would reach PowerShell as a
        // positional parameter.
        if (silent) startInfo.ArgumentList.Add("-Silent");

        Process? installer;
        try
        {
            installer = Process.Start(startInfo);
        }
        catch (Win32Exception exception)
        {
            // Setup itself launched, so something on the device stopped it from
            // running its install step: AppLocker, a software restriction
            // policy, or endpoint protection.
            Report(silent, $"Break Reminder setup was blocked by a policy on this device.\n\n{exception.Message}");
            return ExitCode.PackageRejected;
        }

        if (installer is null)
        {
            Report(silent, "Windows PowerShell could not be started.");
            return ExitCode.Failure;
        }

        using (installer)
        {
            installer.WaitForExit();
            if (installer.ExitCode == 0) return ExitCode.Success;

            // The script already classifies what went wrong, so its code is
            // passed straight through instead of being flattened to a generic
            // failure.
            Report(silent, $"Break Reminder could not be installed. The installation step reported code {installer.ExitCode}.");
            return installer.ExitCode;
        }
    }

    private static bool IsDiskFull(IOException exception)
    {
        const int ErrorHandleDiskFull = 0x27;
        const int ErrorDiskFull = 0x70;
        var code = exception.HResult & 0xFFFF;
        return code is ErrorHandleDiskFull or ErrorDiskFull;
    }

    private static void Report(bool silent, string message)
    {
        if (silent) return;
        MessageBox.Show(message, "Break Reminder Setup", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
