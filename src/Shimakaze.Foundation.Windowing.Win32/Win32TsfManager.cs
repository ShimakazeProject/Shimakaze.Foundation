using System;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

using Windows.Win32.Foundation;
using Windows.Win32.System.Com;
using Windows.Win32.UI.TextServices;

namespace Shimakaze.Foundation.Windowing.Win32;

/// <summary>
/// 管理 Win32 窗口的 TSF（Text Services Framework）生命周期与焦点（基于 CsWin32 <c>allowMarshaling: false</c> 兼容 NativeAOT）。
/// </summary>
[SupportedOSPlatform("windows5.1.2600")]
internal sealed unsafe partial class Win32TsfManager : IDisposable
{
    private ITfThreadMgr* _threadMgr;
    private ITfDocumentMgr* _docMgr;
    private ITfContext* _context;
    private readonly uint _clientId;
    private Win32TsfTextStore? _textStore;
    private IUnknown* _textStoreUnknown;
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

        _threadMgr = (ITfThreadMgr*)threadMgrPtr;
        uint clientId = 0;
        _threadMgr->Activate(&clientId);
        _clientId = clientId;

        ITfDocumentMgr* docMgrPtr = null;
        _threadMgr->CreateDocumentMgr(&docMgrPtr);
        _docMgr = docMgrPtr;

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

        _textStoreUnknown = (IUnknown*)Win32TsfTextStore.TsfComWrappers.Instance
            .GetOrCreateComInterfaceForObject(_textStore, CreateComInterfaceFlags.None);

        ITfContext* contextPtr = null;
        uint editCookie = 0;
        _docMgr->CreateContext(_clientId, 0, _textStoreUnknown, &contextPtr, &editCookie);
        _context = contextPtr;

        if (_context is null)
        {
            Dispose();
            return;
        }

        _docMgr->Push(_context);
    }

    /// <summary>
    /// 获取一个值，指示当前是否处于 TSF 组合输入状态。
    /// </summary>
    public bool IsComposing => _textStore?.IsComposing ?? false;

    /// <summary>
    /// 设置输入法候选框的参考位置（相对于窗口客户区）。
    /// </summary>
    /// <param name="position">
    /// 相对于窗口客户区的坐标。
    /// </param>
    public void SetImePosition(LogicalPoint position) => _textStore?.SetImePosition(position);

    /// <summary>
    /// 在窗口获得焦点时激活 TSF 文档管理器。
    /// </summary>
    public void OnSetFocus()
    {
        if (_threadMgr is not null && _docMgr is not null)
            _threadMgr->SetFocus(_docMgr);
    }

    /// <summary>
    /// 在窗口失去焦点时清除 TSF 焦点。
    /// </summary>
    public void OnKillFocus()
    {
        if (_threadMgr is not null)
            _threadMgr->SetFocus(null);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;

        if (_docMgr is not null)
        {
            _docMgr->Pop(1u); // TF_POPF_ALL
            _docMgr->Release();
            _docMgr = null;
        }

        if (_context is not null)
        {
            _context->Release();
            _context = null;
        }

        if (_textStoreUnknown is not null)
        {
            _textStoreUnknown->Release();
            _textStoreUnknown = null;
        }

        if (_threadMgr is not null)
        {
            if (_clientId is not 0)
                _threadMgr->Deactivate();

            _threadMgr->Release();
            _threadMgr = null;
        }

        _textStore?.Dispose();
        _textStore = null;
    }

    [LibraryImport("msctf.dll")]
    private static partial int TF_CreateThreadMgr(out nint pptim);
}