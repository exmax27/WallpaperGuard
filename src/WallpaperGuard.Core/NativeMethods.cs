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

    /// <summary>
    /// 送进回收站。**只用于把文件移入回收站（FOF_ALLOWUNDO）**，不要用它做永久删除。
    /// 注意：SHFileOperation 不认 \\?\ 长路径前缀，也不接受超过 MAX_PATH 的路径，
    /// 调用方必须传普通绝对路径。
    /// </summary>
    [DllImport("shell32.dll", EntryPoint = "SHFileOperationW", CharSet = CharSet.Unicode, SetLastError = false)]
    internal static extern int SHFileOperation(ref SHFileOpStruct fileOp);

    internal const uint FoDelete = 0x0003;

    internal const ushort FofSilent = 0x0004;
    internal const ushort FofNoConfirmation = 0x0010;
    internal const ushort FofAllowUndo = 0x0040;
    internal const ushort FofNoConfirmMkDir = 0x0200;
    internal const ushort FofNoErrorUi = 0x0400;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct SHFileOpStruct
    {
        public IntPtr hwnd;
        public uint wFunc;

        /// <summary>双 null 结尾的路径列表。</summary>
        [MarshalAs(UnmanagedType.LPWStr)]
        public string pFrom;

        [MarshalAs(UnmanagedType.LPWStr)]
        public string? pTo;

        public ushort fFlags;

        [MarshalAs(UnmanagedType.Bool)]
        public bool fAnyOperationsAborted;

        public IntPtr hNameMappings;

        [MarshalAs(UnmanagedType.LPWStr)]
        public string? lpszProgressTitle;
    }

    internal static void ThrowIfFalse(bool ok, string message)
    {
        if (!ok)
            throw new Win32Exception(Marshal.GetLastWin32Error(), message);
    }
}
