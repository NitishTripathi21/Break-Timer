using System.Runtime.InteropServices;
using System.Text;

namespace BreakReminder.Interop;

internal static class AppModel
{
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetCurrentPackageFullName(ref int packageFullNameLength, StringBuilder? packageFullName);

    private const int AppModelErrorNoPackage = 15700;

    /// <summary>
    /// Whether the process is running from an MSIX package. Registry writes are
    /// redirected inside a package, so anything that expects to reach the real
    /// hive has to know the difference.
    /// </summary>
    internal static bool IsPackaged()
    {
        try
        {
            var length = 0;
            return GetCurrentPackageFullName(ref length, null) != AppModelErrorNoPackage;
        }
        catch (EntryPointNotFoundException)
        {
            // Only reachable on Windows versions with no packaging support.
            return false;
        }
    }
}
