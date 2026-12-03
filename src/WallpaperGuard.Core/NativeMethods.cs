using System.ComponentModel;
using System.Runtime.InteropServices;

namespace WallpaperGuard.Core;

internal static class NativeMethods
{
    [DllImport("kernel32.dll", EntryPoint = "CreateHardLinkW", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool CreateHardLink(
        string newFileName,
        string existingFileName,
        IntPtr securityAttributes);

    internal static void ThrowIfFalse(bool ok, string message)
    {
        if (!ok)
            throw new Win32Exception(Marshal.GetLastWin32Error(), message);
    }
}
