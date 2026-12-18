using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

using Windows.Win32.Foundation;
using Windows.Win32.UI.TextServices;

namespace Shimakaze.Foundation.Windowing.Win32;

/// <summary>
/// 管理 Win32 窗口的 TSF（Text Services Framework）生命周期与焦点。
/// </summary>
[SupportedOSPlatform("windows5.1.2600")]
internal sealed partial class Win32TsfManager : IDisposable
{
    private ITfThreadMgr? _threadMgr;
    private ITfDocumentMgr? _docMgr;
    private ITfContext? _context;
    private readonly uint _clientId;
    private Win32TsfTextStore? _textStore;
    private bool _disposed;

    /// <summary>
    /// 初始化 <see cref="Win32TsfManager"/> 类的新实例。
    /// </summary>
    /// <param name="hwnd">窗口句柄。</param>
    /// <param name="onCompositionStart">组合输入开始回调。</param>
    /// <param name="onCompositionUpdate">组合输入更新回调。</param>
    /// <param name="onCompositionEnd">组合输入结束回调。</param>
    /// <param name="onTextCommitted">文本提交回调。</param>
    public Win32TsfManager(
        HWND hwnd,
        Action onCompositionStart,
        Action<string, int> onCompositionUpdate,
        Action onCompositionEnd,
        Action<string> onTextCommitted)
    {
        if (TF_CreateThreadMgr(out nint threadMgrPtr) < 0 || threadMgrPtr is 0)
            return;

        try
        {
            _threadMgr = Marshal.GetObjectForIUnknown(threadMgrPtr) as ITfThreadMgr;
        }
        finally
        {
            Marshal.Release(threadMgrPtr);
        }

        if (_threadMgr is null)
            return;
        _threadMgr.Activate(out _clientId);
        _threadMgr.CreateDocumentMgr(out _docMgr);

        if (_docMgr is null)
        {
            Dispose();
            return;
        }

        _textStore = new Win32TsfTextStore(
            hwnd,
            onCompositionStart,
            onCompositionUpdate,
            onCompositionEnd,
            onTextCommitted);

        _docMgr.CreateContext(_clientId, 0, _textStore, out _context, out _);
        if (_context is null)
        {
            Dispose();
            return;
        }

        _docMgr.Push(_context);
    }

    /// <summary>
    /// 设置输入法候选框的参考位置（相对于窗口客户区）。
    /// </summary>
    /// <param name="position">
    /// 相对于窗口客户区的坐标。
    /// </param>
    public void SetImePosition(Point position) => _textStore?.SetImePosition(position);

    /// <summary>
    /// 在窗口获得焦点时激活 TSF 文档管理器。
    /// </summary>
    public void OnSetFocus()
    {
        if (_threadMgr is not null && _docMgr is not null)
            _threadMgr.SetFocus(_docMgr);
    }

    /// <summary>
    /// 在窗口失去焦点时清除 TSF 焦点。
    /// </summary>
    public void OnKillFocus() => _threadMgr?.SetFocus(null);

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;

        if (_docMgr is not null)
        {
            _docMgr.Pop(1u); // TF_POPF_ALL
            Marshal.ReleaseComObject(_docMgr);
            _docMgr = null;
        }

        if (_context is not null)
        {
            Marshal.ReleaseComObject(_context);
            _context = null;
        }

        if (_threadMgr is not null)
        {
            if (_clientId is not 0)
                _threadMgr.Deactivate();

            Marshal.ReleaseComObject(_threadMgr);
            _threadMgr = null;
        }

        _textStore = null;
    }

    [LibraryImport("msctf.dll")]
    private static partial int TF_CreateThreadMgr(out nint pptim);
}