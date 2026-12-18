using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;

using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Controls.Dialogs;
using Windows.Win32.UI.Shell;
using Windows.Win32.UI.Shell.Common;

namespace Shimakaze.Foundation.Windowing.Win32;

/// <summary>
/// 表示基于 Win32 API 的 <see cref="IFileDialog"/> 实现。
/// </summary>
[SupportedOSPlatform("windows5.1.2600")]
internal sealed partial class Win32FileDialog : IFileDialog
{
    private const int FileBufferSize = 32768;
    private const int MaxPathLength = 260;

    /// <inheritdoc />
    public unsafe IReadOnlyList<string> OpenFile(Window? owner, OpenFileDialogOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        char[] buffer = new char[FileBufferSize];
        string? filter = BuildFilterString(options.Filters);
        OPEN_FILENAME_FLAGS flags = OPEN_FILENAME_FLAGS.OFN_EXPLORER | OPEN_FILENAME_FLAGS.OFN_FILEMUSTEXIST;
        if (options.AllowMultiple)
            flags |= OPEN_FILENAME_FLAGS.OFN_ALLOWMULTISELECT;

        fixed (char* pBuffer = buffer)
        fixed (char* pFilter = filter)
        fixed (char* pTitle = options.Title)
        fixed (char* pInitialDir = options.InitialDirectory)
        {
            OPENFILENAMEW ofn = new()
            {
                lStructSize = (uint)Unsafe.SizeOf<OPENFILENAMEW>(),
                hwndOwner = GetOwnerHwnd(owner),
                lpstrFilter = pFilter,
                lpstrFile = new PWSTR(pBuffer),
                nMaxFile = (uint)buffer.Length,
                lpstrInitialDir = pInitialDir,
                lpstrTitle = pTitle,
                Flags = flags
            };

            if (!GetOpenFileNameW(ref ofn))
                return [];

            return ParseSelectedFiles(buffer, options.AllowMultiple);
        }
    }

    /// <inheritdoc />
    public unsafe string? SaveFile(Window? owner, SaveFileDialogOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        char[] buffer = new char[MaxPathLength];
        if (!string.IsNullOrEmpty(options.DefaultFileName))
        {
            int copyLength = Math.Min(options.DefaultFileName.Length, buffer.Length - 1);
            options.DefaultFileName.AsSpan(0, copyLength).CopyTo(buffer);
        }

        string? filter = BuildFilterString(options.Filters);
        OPEN_FILENAME_FLAGS flags = OPEN_FILENAME_FLAGS.OFN_EXPLORER | OPEN_FILENAME_FLAGS.OFN_OVERWRITEPROMPT;

        fixed (char* pBuffer = buffer)
        fixed (char* pFilter = filter)
        fixed (char* pTitle = options.Title)
        fixed (char* pInitialDir = options.InitialDirectory)
        {
            OPENFILENAMEW ofn = new()
            {
                lStructSize = (uint)Unsafe.SizeOf<OPENFILENAMEW>(),
                hwndOwner = GetOwnerHwnd(owner),
                lpstrFilter = pFilter,
                lpstrFile = new PWSTR(pBuffer),
                nMaxFile = (uint)buffer.Length,
                lpstrInitialDir = pInitialDir,
                lpstrTitle = pTitle,
                Flags = flags
            };

            if (!GetSaveFileNameW(ref ofn))
                return null;

            return ReadNullTerminatedString(buffer);
        }
    }

    /// <inheritdoc />
    public unsafe string? PickFolder(Window? owner, FolderPickerOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        char[] displayName = new char[MaxPathLength];
        char[] pathBuffer = new char[MaxPathLength];

        fixed (char* pDisplayName = displayName)
        fixed (char* pTitle = options.Title)
        fixed (char* pPathBuffer = pathBuffer)
        {
            BROWSEINFOW bi = new()
            {
                hwndOwner = GetOwnerHwnd(owner),
                pszDisplayName = new PWSTR(pDisplayName),
                lpszTitle = pTitle,
                ulFlags = 0x00000040u | 0x00000001u // BIF_NEWDIALOGSTYLE | BIF_RETURNONLYFSDIRS
            };

            ITEMIDLIST* pidl = PInvoke.SHBrowseForFolder(in bi);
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
        => owner is Win32Window win32Window
            ? new HWND((void*)win32Window.Handle)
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
        List<string> results = new(parts.Count - 1);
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

    [LibraryImport("comdlg32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static unsafe partial bool GetOpenFileNameW(ref OPENFILENAMEW lpofn);

    [LibraryImport("comdlg32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static unsafe partial bool GetSaveFileNameW(ref OPENFILENAMEW lpofn);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private unsafe struct OPENFILENAMEW
    {
        public uint lStructSize;
        public HWND hwndOwner;
        public HINSTANCE hInstance;
        public char* lpstrFilter;
        public PWSTR lpstrCustomFilter;
        public uint nMaxCustFilter;
        public uint nFilterIndex;
        public PWSTR lpstrFile;
        public uint nMaxFile;
        public PWSTR lpstrFileTitle;
        public uint nMaxFileTitle;
        public char* lpstrInitialDir;
        public char* lpstrTitle;
        public OPEN_FILENAME_FLAGS Flags;
        public ushort nFileOffset;
        public ushort nFileExtension;
        public char* lpstrDefExt;
        public LPARAM lCustData;
        public nint lpfnHook;
        public char* lpTemplateName;
        public void* pvReserved;
        public uint dwReserved;
        public uint FlagsEx;
    }
}
