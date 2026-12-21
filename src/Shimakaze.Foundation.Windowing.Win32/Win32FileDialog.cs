using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Controls.Dialogs;
using Windows.Win32.UI.Shell;

namespace Shimakaze.Foundation.Windowing.Win32;

/// <summary>
/// 表示基于 Win32 API 的 <see cref="IFileDialog"/> 实现。
/// </summary>
[SupportedOSPlatform("windows5.1.2600")]
internal sealed partial class Win32FileDialog : IFileDialog
{
    private const int FileBufferSize = 32768;
    private const int MaxPathLength = 260;
    private const uint BffmInitialized = 1u;
    private const uint BffmSetSelectionW = 0x0400u + 103u; // WM_USER + 103

    private static Task<T> RunOnStaThreadAsync<T>(Func<T> action, CancellationToken cancellationToken)
    {
        TaskCompletionSource<T> tcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
        if (cancellationToken.IsCancellationRequested)
        {
            tcs.SetCanceled(cancellationToken);
            return tcs.Task;
        }

        Thread thread = new(() =>
        {
            try
            {
                tcs.SetResult(action());
            }
            catch (Exception ex)
            {
                tcs.SetException(ex);
            }
        })
        {
            IsBackground = true,
            Name = "Shimakaze.Win32FileDialog.STA"
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return tcs.Task;
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<string>> OpenFileAsync(Window? owner, OpenFileDialogOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        return RunOnStaThreadAsync<IReadOnlyList<string>>(() => OpenFileCore(owner, options), cancellationToken);
    }

    private static unsafe List<string> OpenFileCore(Window? owner, OpenFileDialogOptions options)
    {
        char[] buffer = new char[FileBufferSize];
        string? filter = BuildFilterString(options.Filters);
        var flags = OPEN_FILENAME_FLAGS.OFN_EXPLORER | OPEN_FILENAME_FLAGS.OFN_FILEMUSTEXIST;
        if (options.AllowMultiple)
            flags |= OPEN_FILENAME_FLAGS.OFN_ALLOWMULTISELECT;

        fixed (char* pBuffer = buffer)
        fixed (char* pFilter = filter)
        fixed (char* pTitle = options.Title)
        fixed (char* pInitialDir = options.InitialDirectory)
        {
            if (!CallGetOpenFileName(GetOwnerHwnd(owner), pFilter, pBuffer, (uint)buffer.Length, pInitialDir, pTitle, flags))
                return [];

            return ParseSelectedFiles(buffer, options.AllowMultiple);
        }
    }

    /// <inheritdoc />
    public Task<string?> SaveFileAsync(Window? owner, SaveFileDialogOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        return RunOnStaThreadAsync(() => SaveFileCore(owner, options), cancellationToken);
    }

    private static unsafe string? SaveFileCore(Window? owner, SaveFileDialogOptions options)
    {
        char[] buffer = new char[FileBufferSize];
        if (!string.IsNullOrEmpty(options.DefaultFileName))
        {
            int copyLength = Math.Min(options.DefaultFileName.Length, buffer.Length - 1);
            options.DefaultFileName.AsSpan(0, copyLength).CopyTo(buffer);
        }

        string? filter = BuildFilterString(options.Filters);
        var flags = OPEN_FILENAME_FLAGS.OFN_EXPLORER | OPEN_FILENAME_FLAGS.OFN_OVERWRITEPROMPT;

        fixed (char* pBuffer = buffer)
        fixed (char* pFilter = filter)
        fixed (char* pTitle = options.Title)
        fixed (char* pInitialDir = options.InitialDirectory)
        {
            if (!CallGetSaveFileName(GetOwnerHwnd(owner), pFilter, pBuffer, (uint)buffer.Length, pInitialDir, pTitle, flags))
                return null;

            return ReadNullTerminatedString(buffer);
        }
    }

    /// <inheritdoc />
    public Task<string?> PickFolderAsync(Window? owner, FolderPickerOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        return RunOnStaThreadAsync(() => PickFolderCore(owner, options), cancellationToken);
    }

    private static unsafe string? PickFolderCore(Window? owner, FolderPickerOptions options)
    {
        char[] displayName = new char[MaxPathLength];
        char[] pathBuffer = new char[FileBufferSize];

        fixed (char* pDisplayName = displayName)
        fixed (char* pTitle = options.Title)
        fixed (char* pPathBuffer = pathBuffer)
        fixed (char* pInitialDir = options.InitialDirectory)
        {
            BROWSEINFOW bi = new()
            {
                hwndOwner = GetOwnerHwnd(owner),
                pszDisplayName = new PWSTR(pDisplayName),
                lpszTitle = pTitle,
                ulFlags = 0x00000040u | 0x00000001u, // BIF_NEWDIALOGSTYLE | BIF_RETURNONLYFSDIRS
                lpfn = pInitialDir is not null ? &BrowseCallbackProc : null,
                lParam = new LPARAM((nint)pInitialDir)
            };

            var pidl = PInvoke.SHBrowseForFolder(in bi);
            if (pidl is null)
                return null;

            try
            {
                if (!PInvoke.SHGetPathFromIDList(pidl, new PWSTR(pPathBuffer)))
                    return null;

                return ReadNullTerminatedString(pathBuffer);
            }
            finally
            {
                PInvoke.CoTaskMemFree(pidl);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int BrowseCallbackProc(HWND hwnd, uint uMsg, LPARAM lParam, LPARAM lpData)
    {
        if (uMsg is BffmInitialized && lpData.Value is not 0)
            PInvoke.SendMessage(hwnd, BffmSetSelectionW, new WPARAM(1), lpData);

        return 0;
    }

    /// <summary>
    /// 获取所有者窗口的 Win32 句柄。
    /// </summary>
    /// <param name="owner">
    /// 所有者窗口实例。
    /// </param>
    /// <returns>
    /// 原生窗口句柄；若未指定则返回 <see cref="HWND.Null"/>。
    /// </returns>
    private static unsafe HWND GetOwnerHwnd(Window? owner)
        => owner is Win32Window { NativeHandle: Win32NativeHandle nativeHandle }
            ? new HWND((void*)nativeHandle.Hwnd)
            : HWND.Null;

    /// <summary>
    /// 将过滤器列表构建为 Win32 双空字符结尾的过滤器字符串。
    /// </summary>
    /// <param name="filters">
    /// 文件过滤器列表。
    /// </param>
    /// <returns>
    /// 格式化后的过滤器字符串；若列表为空则返回 <see langword="null"/>。
    /// </returns>
    private static string? BuildFilterString(IReadOnlyList<FileDialogFilter> filters)
    {
        if (filters.Count is 0)
            return null;

        StringBuilder builder = new();
        foreach (var filter in filters)
        {
            if (filter.Extensions.Count is 0)
                continue;

            builder.Append(filter.Name);
            builder.Append('\0');

            for (int i = 0; i < filter.Extensions.Count; i++)
            {
                if (i > 0)
                    builder.Append(';');

                string ext = filter.Extensions[i].TrimStart('.');
                builder.Append("*.");
                builder.Append(ext);
            }

            builder.Append('\0');
        }

        if (builder.Length is 0)
            return null;

        builder.Append('\0');
        return builder.ToString();
    }

    /// <summary>
    /// 从 Win32 文件名缓冲区解析用户选择的文件路径列表。
    /// </summary>
    /// <param name="buffer">
    /// Win32 文件名缓冲区。
    /// </param>
    /// <param name="allowMultiple">
    /// 是否允许多选。
    /// </param>
    /// <returns>
    /// 解析出的文件路径列表。
    /// </returns>
    private static List<string> ParseSelectedFiles(char[] buffer, bool allowMultiple)
    {
        if (!allowMultiple)
        {
            string single = ReadNullTerminatedString(buffer);
            return string.IsNullOrEmpty(single) ? [] : [single];
        }

        List<string> parts = [];
        int start = 0;
        while (start < buffer.Length)
        {
            int end = Array.IndexOf(buffer, '\0', start);
            if (end < 0 || end == start)
                break;

            parts.Add(new string(buffer, start, end - start));
            start = end + 1;
        }

        if (parts.Count is 0)
            return [];

        if (parts.Count is 1)
            return [parts[0]];

        string directory = parts[0];
        List<string> results = [with(parts.Count - 1)];
        for (int i = 1; i < parts.Count; i++)
            results.Add(Path.Combine(directory, parts[i]));

        return results;
    }

    /// <summary>
    /// 从字符数组中读取以空字符结尾的字符串。
    /// </summary>
    /// <param name="buffer">
    /// 字符缓冲区。
    /// </param>
    /// <returns>
    /// 读取到的字符串。
    /// </returns>
    private static string ReadNullTerminatedString(char[] buffer)
    {
        int length = Array.IndexOf(buffer, '\0');
        return length >= 0
            ? new string(buffer, 0, length)
            : new string(buffer);
    }

    private static unsafe bool CallGetOpenFileName(
        HWND hwndOwner,
        char* lpstrFilter,
        char* lpstrFile,
        uint nMaxFile,
        char* lpstrInitialDir,
        char* lpstrTitle,
        OPEN_FILENAME_FLAGS flags)
    {
        if (IntPtr.Size == 4)
        {
            OPENFILENAMEW_X86 ofn = new()
            {
                LStructSize = (uint)Unsafe.SizeOf<OPENFILENAMEW_X86>(),
                HwndOwner = hwndOwner,
                LpstrFilter = lpstrFilter,
                LpstrFile = new PWSTR(lpstrFile),
                NMaxFile = nMaxFile,
                LpstrInitialDir = lpstrInitialDir,
                LpstrTitle = lpstrTitle,
                Flags = flags
            };
            return GetOpenFileNameW(&ofn);
        }

        OPENFILENAMEW ofn64 = new()
        {
            LStructSize = (uint)Unsafe.SizeOf<OPENFILENAMEW>(),
            HwndOwner = hwndOwner,
            LpstrFilter = lpstrFilter,
            LpstrFile = new PWSTR(lpstrFile),
            NMaxFile = nMaxFile,
            LpstrInitialDir = lpstrInitialDir,
            LpstrTitle = lpstrTitle,
            Flags = flags
        };
        return GetOpenFileNameW(&ofn64);
    }

    private static unsafe bool CallGetSaveFileName(
        HWND hwndOwner,
        char* lpstrFilter,
        char* lpstrFile,
        uint nMaxFile,
        char* lpstrInitialDir,
        char* lpstrTitle,
        OPEN_FILENAME_FLAGS flags)
    {
        if (IntPtr.Size == 4)
        {
            OPENFILENAMEW_X86 ofn = new()
            {
                LStructSize = (uint)Unsafe.SizeOf<OPENFILENAMEW_X86>(),
                HwndOwner = hwndOwner,
                LpstrFilter = lpstrFilter,
                LpstrFile = new PWSTR(lpstrFile),
                NMaxFile = nMaxFile,
                LpstrInitialDir = lpstrInitialDir,
                LpstrTitle = lpstrTitle,
                Flags = flags
            };
            return GetSaveFileNameW(&ofn);
        }

        OPENFILENAMEW ofn64 = new()
        {
            LStructSize = (uint)Unsafe.SizeOf<OPENFILENAMEW>(),
            HwndOwner = hwndOwner,
            LpstrFilter = lpstrFilter,
            LpstrFile = new PWSTR(lpstrFile),
            NMaxFile = nMaxFile,
            LpstrInitialDir = lpstrInitialDir,
            LpstrTitle = lpstrTitle,
            Flags = flags
        };
        return GetSaveFileNameW(&ofn64);
    }

    [LibraryImport("comdlg32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static unsafe partial bool GetOpenFileNameW(OPENFILENAMEW* lpofn);

    [LibraryImport("comdlg32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static unsafe partial bool GetOpenFileNameW(OPENFILENAMEW_X86* lpofn);

    [LibraryImport("comdlg32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static unsafe partial bool GetSaveFileNameW(OPENFILENAMEW* lpofn);

    [LibraryImport("comdlg32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static unsafe partial bool GetSaveFileNameW(OPENFILENAMEW_X86* lpofn);

    [StructLayout(LayoutKind.Sequential, Pack = 1, CharSet = CharSet.Unicode)]
    private unsafe struct OPENFILENAMEW_X86
    {
        public uint LStructSize;
        public HWND HwndOwner;
        public HINSTANCE HINSTANCE;
        public char* LpstrFilter;
        public PWSTR LpstrCustomFilter;
        public uint NMaxCustFilter;
        public uint NFilterIndex;
        public PWSTR LpstrFile;
        public uint NMaxFile;
        public PWSTR LpstrFileTitle;
        public uint NMaxFileTitle;
        public char* LpstrInitialDir;
        public char* LpstrTitle;
        public OPEN_FILENAME_FLAGS Flags;
        public ushort NFileOffset;
        public ushort NFileExtension;
        public char* LpstrDefExt;
        public LPARAM LCustData;
        public nint LpfnHook;
        public char* LpTemplateName;
        public void* PvReserved;
        public uint DwReserved;
        public uint FlagsEx;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private unsafe struct OPENFILENAMEW
    {
        public uint LStructSize;
        public HWND HwndOwner;
        public HINSTANCE HINSTANCE;
        public char* LpstrFilter;
        public PWSTR LpstrCustomFilter;
        public uint NMaxCustFilter;
        public uint NFilterIndex;
        public PWSTR LpstrFile;
        public uint NMaxFile;
        public PWSTR LpstrFileTitle;
        public uint NMaxFileTitle;
        public char* LpstrInitialDir;
        public char* LpstrTitle;
        public OPEN_FILENAME_FLAGS Flags;
        public ushort NFileOffset;
        public ushort NFileExtension;
        public char* LpstrDefExt;
        public LPARAM LCustData;
        public nint LpfnHook;
        public char* LpTemplateName;
        public void* PvReserved;
        public uint DwReserved;
        public uint FlagsEx;
    }
}