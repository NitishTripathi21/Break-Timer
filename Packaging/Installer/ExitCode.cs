namespace BreakReminderInstaller;

/// <summary>
/// Exit codes the installer reports. The Microsoft Store asks for a return code
/// per install scenario, so these have to be stable and documented.
/// </summary>
/// <remarks>
/// The values are the standard Windows Installer ones rather than an invented
/// scheme, because deployment tooling and administrators already recognise them.
/// Documented at
/// https://github.com/NitishTripathi21/Break-Reminder-Releases/blob/main/INSTALLER-EXIT-CODES.md
/// </remarks>
internal static class ExitCode
{
    /// <summary>Installed successfully.</summary>
    public const int Success = 0;

    /// <summary>Disk full. Win32 ERROR_DISK_FULL.</summary>
    public const int DiskFull = 112;

    /// <summary>The user closed or cancelled setup. ERROR_INSTALL_USEREXIT.</summary>
    public const int CancelledByUser = 1602;

    /// <summary>Any other failure during installation. ERROR_INSTALL_FAILURE.</summary>
    public const int Failure = 1603;

    /// <summary>Another copy of setup is already running. ERROR_INSTALL_ALREADY_RUNNING.</summary>
    public const int AlreadyInProgress = 1618;

    /// <summary>
    /// Blocked by device policy, for example AppLocker or a software
    /// restriction policy preventing setup from running its install step.
    /// ERROR_INSTALL_PACKAGE_REJECTED.
    /// </summary>
    public const int PackageRejected = 1625;
}
