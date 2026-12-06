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

    /// <summary>
    /// 查询某个卷回收站里的条目数与占用。返回非 0 表示读不到（例如回收站被组策略关掉）。
    /// **只读**，用来实测"送进回收站"这一步到底有没有发生，不信 SHFileOperation 的返回值。
    /// </summary>
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHQueryRecycleBin(string? pszRootPath, ref SHQueryRecycleBinInfo info);

    /// <summary>回收站条目数；读不到返回 null（调用方须当作"不可验证"处理，不能当成可用）。</summary>
    internal static long? QueryRecycleBinItems(string volumeRoot)
    {
        try
        {
            var info = new SHQueryRecycleBinInfo
            {
                cbSize = (uint)Marshal.SizeOf<SHQueryRecycleBinInfo>()
            };
            return SHQueryRecycleBin(volumeRoot, ref info) == 0 ? info.i64NumItems : null;
        }
        catch
        {
            return null;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SHQueryRecycleBinInfo
    {
        public uint cbSize;
        public long i64Size;
        public long i64NumItems;
    }

    internal const uint FoDelete = 0x0003;

    internal const ushort FofSilent = 0x0004;
    internal const ushort FofNoConfirmation = 0x0010;
    internal const ushort FofAllowUndo = 0x0040;
    internal const ushort FofNoConfirmMkDir = 0x0200;
    internal const ushort FofNoErrorUi = 0x0400;

    /// <summary>
    /// 目标卷没有回收站（或回收站放不下）时，仍然弹"将永久删除"的确认框，而不是静默变成永久删除。
    /// 与 FOF_ALLOWUNDO 配合使用：能把不可逆操作变成"用户显式同意"。
    /// </summary>
    internal const ushort FofWantNukeWarning = 0x4000;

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
