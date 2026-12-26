using System;
using System.Collections;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;

using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.Com;
using Windows.Win32.UI.TextServices;

namespace Shimakaze.Foundation.Windowing.Win32;

/// <summary>
/// 表示基于 TSF <c>ITextStoreACP.Interface</c> 的文本存储实现，使用 CsWin32 <c>allowMarshaling: false</c> 兼容 NativeAOT。
/// </summary>
[SupportedOSPlatform("windows5.1.2600")]
internal sealed unsafe class Win32TsfTextStore(
    HWND hwnd,
    Action onCompositionStart,
    Action<string, int> onCompositionUpdate,
    Action onCompositionEnd,
    Action<string> onTextCommitted)
    : ITextStoreACP.Interface, ITfContextOwnerCompositionSink.Interface, IDisposable
{
    private const uint TsLfSync = 0x00000001u;
    private static readonly HRESULT SOk = (HRESULT)0;
    private static readonly HRESULT EFail = (HRESULT)unchecked((int)0x80004005);
    private static readonly HRESULT ENoInterface = (HRESULT)unchecked((int)0x80004002);
    private static readonly HRESULT ENotImpl = (HRESULT)unchecked((int)0x80004001);
    private static readonly HRESULT TsENoLayout = (HRESULT)unchecked((int)0x80040202);

    private readonly StringBuilder _text = new();
    private ITextStoreACPSink* _sink;
    private uint _lockType;
    private bool _hasPendingLock;
    private uint _pendingLockType;
    private int _selectionStart;
    private int _selectionEnd;
    private LogicalPoint _imePosition;

    /// <summary>
    /// 获取一个值，指示当前是否处于 TSF 组合输入状态。
    /// </summary>
    public bool IsComposing { get; private set; }

    /// <summary>
    /// 设置输入法候选框的参考位置（相对于窗口客户区）。
    /// </summary>
    /// <param name="position">
    /// 相对于窗口客户区的坐标。
    /// </param>
    public void SetImePosition(LogicalPoint position) => _imePosition = position;

    /// <inheritdoc />
    public void Dispose()
    {
        if (_sink is not null)
        {
            _sink->Release();
            _sink = null;
        }
    }

    /// <inheritdoc />
    public HRESULT AdviseSink(Guid* riid, IUnknown* punk, uint dwMask)
    {
        if (riid is null || punk is null)
            return EFail;

        if (*riid != ITextStoreACPSink.IID_Guid)
            return ENoInterface;

        ITextStoreACPSink* sink = null;
        var iid = ITextStoreACPSink.IID_Guid;
        var hr = punk->QueryInterface(&iid, (void**)&sink);
        if (hr.Failed || sink is null)
            return hr.Failed ? hr : ENoInterface;

        if (_sink is not null)
            _sink->Release();

        _sink = sink;
        return SOk;
    }

    /// <inheritdoc />
    public HRESULT UnadviseSink(IUnknown* punk)
    {
        if (_sink is not null)
        {
            _sink->Release();
            _sink = null;
        }

        return SOk;
    }

    /// <inheritdoc />
    public HRESULT RequestLock(uint dwLockFlags, HRESULT* phrSession)
    {
        if (phrSession is null)
            return EFail;

        if (_sink is null)
        {
            *phrSession = EFail;
            return SOk;
        }

        if (_lockType is not 0)
        {
            if ((dwLockFlags & TsLfSync) is not 0)
            {
                *phrSession = EFail;
                return SOk;
            }

            _hasPendingLock = true;
            _pendingLockType = dwLockFlags;
            *phrSession = SOk;
            return SOk;
        }

        _lockType = dwLockFlags;
        _sink->OnLockGranted((TEXT_STORE_LOCK_FLAGS)dwLockFlags);
        *phrSession = SOk;
        _lockType = 0;

        if (_hasPendingLock && _sink is not null)
        {
            _hasPendingLock = false;
            uint pending = _pendingLockType;
            _lockType = pending;
            _sink->OnLockGranted((TEXT_STORE_LOCK_FLAGS)pending);
            _lockType = 0;
        }

        return SOk;
    }

    /// <inheritdoc />
    public HRESULT GetStatus(TS_STATUS* pdcs)
    {
        if (pdcs is not null)
            *pdcs = default;

        return SOk;
    }

    /// <inheritdoc />
    public HRESULT QueryInsert(int acpTestStart, int acpTestEnd, uint cch, int* pacpResultStart, int* pacpResultEnd)
    {
        int len = _text.Length;
        int start = Math.Clamp(acpTestStart, 0, len);
        int end = Math.Clamp(acpTestEnd, start, len);
        if (pacpResultStart is not null)
            *pacpResultStart = start;
        if (pacpResultEnd is not null)
            *pacpResultEnd = end;
        return SOk;
    }

    /// <inheritdoc />
    public HRESULT GetSelection(uint ulIndex, uint ulCount, TS_SELECTION_ACP* pSelection, uint* pcFetched)
    {
        if (pcFetched is null)
            return EFail;

        if (pSelection is null || ulCount is 0 || (ulIndex is not 0 && ulIndex is not uint.MaxValue))
        {
            *pcFetched = 0;
            return SOk;
        }

        pSelection[0].acpStart = _selectionStart;
        pSelection[0].acpEnd = _selectionEnd;
        pSelection[0].style.ase = TsActiveSelEnd.TS_AE_END;
        pSelection[0].style.fInterimChar = false;
        *pcFetched = 1;
        return SOk;
    }

    /// <inheritdoc />
    public HRESULT SetSelection(uint ulCount, TS_SELECTION_ACP* pSelection)
    {
        if (pSelection is null || ulCount is 0)
            return SOk;

        int len = _text.Length;
        _selectionStart = Math.Clamp(pSelection[0].acpStart, 0, len);
        _selectionEnd = Math.Clamp(pSelection[0].acpEnd, _selectionStart, len);
        return SOk;
    }

    /// <inheritdoc />
    public HRESULT GetText(
        int acpStart,
        int acpEnd,
        PWSTR pchPlain,
        uint cchPlainReq,
        uint* pcchPlainRet,
        TS_RUNINFO* prgRunInfo,
        uint cRunInfoReq,
        uint* pcRunInfoRet,
        int* pacpNext)
    {
        int len = _text.Length;
        int start = Math.Clamp(acpStart, 0, len);
        int end = acpEnd < 0 ? len : Math.Clamp(acpEnd, start, len);
        int count = Math.Min(end - start, (int)cchPlainReq);

        if (pchPlain.Value is not null && count > 0)
        {
            for (int i = 0; i < count; i++)
                pchPlain.Value[i] = _text[start + i];
        }

        if (pcchPlainRet is not null)
            *pcchPlainRet = (uint)count;

        if (pcRunInfoRet is not null)
        {
            if (prgRunInfo is not null && cRunInfoReq > 0)
            {
                prgRunInfo[0].uCount = (uint)count;
                prgRunInfo[0].type = TsRunType.TS_RT_PLAIN;
                *pcRunInfoRet = 1;
            }
            else
            {
                *pcRunInfoRet = 0;
            }
        }

        if (pacpNext is not null)
            *pacpNext = start + count;

        return SOk;
    }

    /// <inheritdoc />
    public HRESULT SetText(uint dwFlags, int acpStart, int acpEnd, PCWSTR pchText, uint cch, TS_TEXTCHANGE* pChange)
    {
        int len = _text.Length;
        int start = Math.Clamp(acpStart, 0, len);
        int end = Math.Clamp(acpEnd, start, len);

        _text.Remove(start, end - start);
        if (pchText.Value is not null && cch > 0)
            _text.Insert(start, new ReadOnlySpan<char>(pchText.Value, (int)cch));

        _selectionStart = start + (int)cch;
        _selectionEnd = _selectionStart;

        if (pChange is not null)
        {
            pChange->acpStart = start;
            pChange->acpOldEnd = end;
            pChange->acpNewEnd = _selectionEnd;
        }

        if (IsComposing)
            onCompositionUpdate(_text.ToString(), _selectionEnd);

        return SOk;
    }

    /// <inheritdoc />
    public HRESULT GetFormattedText(int acpStart, int acpEnd, IDataObject** ppDataObject)
    {
        if (ppDataObject is not null)
            *ppDataObject = null;

        return ENotImpl;
    }

    /// <inheritdoc />
    public HRESULT GetEmbedded(int acpPos, Guid* rguidService, Guid* riid, IUnknown** ppunk)
    {
        if (ppunk is not null)
            *ppunk = null;

        return ENotImpl;
    }

    /// <inheritdoc />
    public HRESULT QueryInsertEmbedded(Guid* pguidService, FORMATETC* pFormatEtc, BOOL* pfInsertable)
    {
        if (pfInsertable is not null)
            *pfInsertable = false;

        return SOk;
    }

    /// <inheritdoc />
    public HRESULT InsertEmbedded(uint dwFlags, int acpStart, int acpEnd, IDataObject* pDataObject, TS_TEXTCHANGE* pChange)
        => ENotImpl;

    /// <inheritdoc />
    public HRESULT InsertTextAtSelection(
        uint dwFlags,
        PCWSTR pchText,
        uint cch,
        int* pacpStart,
        int* pacpEnd,
        TS_TEXTCHANGE* pChange)
    {
        int start = _selectionStart;
        int end = _selectionEnd;
        _text.Remove(start, end - start);
        if (pchText.Value is not null && cch > 0)
            _text.Insert(start, new ReadOnlySpan<char>(pchText.Value, (int)cch));

        _selectionStart = start + (int)cch;
        _selectionEnd = _selectionStart;

        if (pacpStart is not null)
            *pacpStart = start;
        if (pacpEnd is not null)
            *pacpEnd = _selectionEnd;
        if (pChange is not null)
        {
            pChange->acpStart = start;
            pChange->acpOldEnd = end;
            pChange->acpNewEnd = _selectionEnd;
        }

        if (IsComposing)
            onCompositionUpdate(_text.ToString(), _selectionEnd);

        return SOk;
    }

    /// <inheritdoc />
    public HRESULT InsertEmbeddedAtSelection(uint dwFlags, IDataObject* pDataObject, int* pacpStart, int* pacpEnd, TS_TEXTCHANGE* pChange)
        => ENotImpl;

    /// <inheritdoc />
    public HRESULT RequestSupportedAttrs(uint dwFlags, uint cFilterAttrs, Guid* paFilterAttrs)
        => SOk;

    /// <inheritdoc />
    public HRESULT RequestAttrsAtPosition(int acpPos, uint cFilterAttrs, Guid* paFilterAttrs, uint dwFlags)
        => SOk;

    /// <inheritdoc />
    public HRESULT RequestAttrsTransitioningAtPosition(int acpPos, uint cFilterAttrs, Guid* paFilterAttrs, uint dwFlags)
        => SOk;

    /// <inheritdoc />
    public HRESULT FindNextAttrTransition(
        int acpStart,
        int acpHalt,
        uint cFilterAttrs,
        Guid* paFilterAttrs,
        uint dwFlags,
        int* pacpNext,
        BOOL* pfFound,
        int* plFoundOffset)
    {
        if (pacpNext is not null)
            *pacpNext = 0;
        if (pfFound is not null)
            *pfFound = false;
        if (plFoundOffset is not null)
            *plFoundOffset = 0;
        return SOk;
    }

    /// <inheritdoc />
    public HRESULT RetrieveRequestedAttrs(uint ulCount, TS_ATTRVAL* paAttrVals, uint* pcFetched)
    {
        if (pcFetched is not null)
            *pcFetched = 0;
        return SOk;
    }

    /// <inheritdoc />
    public HRESULT GetEndACP(int* pacp)
    {
        if (pacp is not null)
            *pacp = _text.Length;
        return SOk;
    }

    /// <inheritdoc />
    public HRESULT GetActiveView(uint* pvcView)
    {
        if (pvcView is not null)
            *pvcView = 0;
        return SOk;
    }

    /// <inheritdoc />
    public HRESULT GetACPFromPoint(uint vcView, Point* ptScreen, uint dwFlags, int* pacp)
    {
        if (pacp is not null)
            *pacp = _selectionEnd;
        return TsENoLayout;
    }

    /// <inheritdoc />
    public HRESULT GetTextExt(uint vcView, int acpStart, int acpEnd, RECT* prc, BOOL* pfClipped)
    {
        if (prc is null || pfClipped is null)
            return EFail;

        uint dpi = !hwnd.IsNull && OperatingSystem.IsWindowsVersionAtLeast(10, 0, 14393)
            ? PInvoke.GetDpiForWindow(hwnd)
            : 96u;
        float scale = dpi is 0 ? 1.0f : dpi / 96.0f;
        Point pt = new((int)Math.Round(_imePosition.X * scale), (int)Math.Round(_imePosition.Y * scale));
        PInvoke.ClientToScreen(hwnd, ref pt);

        prc->left = pt.X;
        prc->top = pt.Y;
        prc->right = pt.X + 1;
        prc->bottom = pt.Y + (int)Math.Round(20 * scale);
        *pfClipped = false;
        return SOk;
    }

    /// <inheritdoc />
    public HRESULT GetScreenExt(uint vcView, RECT* prc)
    {
        if (prc is not null)
            PInvoke.GetWindowRect(hwnd, prc);
        return SOk;
    }

    /// <inheritdoc />
    public HRESULT GetWnd(uint vcView, HWND* phwnd)
    {
        if (phwnd is not null)
            *phwnd = hwnd;
        return SOk;
    }

    /// <inheritdoc />
    public HRESULT OnStartComposition(ITfCompositionView* pComposition, BOOL* pfOk)
    {
        if (pfOk is not null)
            *pfOk = true;

        IsComposing = true;
        _text.Clear();
        _selectionStart = 0;
        _selectionEnd = 0;
        onCompositionStart();
        return SOk;
    }

    /// <inheritdoc />
    public HRESULT OnUpdateComposition(ITfCompositionView* pComposition, ITfRange* pRangeNew)
    {
        if (IsComposing)
            onCompositionUpdate(_text.ToString(), _selectionEnd);
        return SOk;
    }

    /// <inheritdoc />
    public HRESULT OnEndComposition(ITfCompositionView* pComposition)
    {
        IsComposing = false;
        string committed = _text.ToString();
        _text.Clear();
        _selectionStart = 0;
        _selectionEnd = 0;

        onCompositionEnd();
        if (!string.IsNullOrEmpty(committed))
            onTextCommitted(committed);
        return SOk;
    }

    internal sealed class TsfComWrappers : ComWrappers
    {
        public static readonly TsfComWrappers Instance = new();

        private static readonly ComInterfaceEntry* Entries = CreateEntries();

        private static ComInterfaceEntry* CreateEntries()
        {
            GetIUnknownImpl(out nint fpQueryInterface, out nint fpAddRef, out nint fpRelease);

            var textStoreVtbl = (ITextStoreACP.Vtbl*)RuntimeHelpers.AllocateTypeAssociatedMemory(typeof(TsfComWrappers), sizeof(ITextStoreACP.Vtbl));
            ITextStoreACP.PopulateVTable(textStoreVtbl);
            ((nint*)textStoreVtbl)[0] = fpQueryInterface;
            ((nint*)textStoreVtbl)[1] = fpAddRef;
            ((nint*)textStoreVtbl)[2] = fpRelease;

            var sinkVtbl = (ITfContextOwnerCompositionSink.Vtbl*)RuntimeHelpers.AllocateTypeAssociatedMemory(typeof(TsfComWrappers), sizeof(ITfContextOwnerCompositionSink.Vtbl));
            ITfContextOwnerCompositionSink.PopulateVTable(sinkVtbl);
            ((nint*)sinkVtbl)[0] = fpQueryInterface;
            ((nint*)sinkVtbl)[1] = fpAddRef;
            ((nint*)sinkVtbl)[2] = fpRelease;

            var entries = (ComInterfaceEntry*)RuntimeHelpers.AllocateTypeAssociatedMemory(typeof(TsfComWrappers), 2 * sizeof(ComInterfaceEntry));
            entries[0] = new() { IID = ITextStoreACP.IID_Guid, Vtable = (nint)textStoreVtbl };
            entries[1] = new() { IID = ITfContextOwnerCompositionSink.IID_Guid, Vtable = (nint)sinkVtbl };
            return entries;
        }

        protected override ComInterfaceEntry* ComputeVtables(object obj, CreateComInterfaceFlags flags, out int count)
        {
            if (obj is Win32TsfTextStore)
            {
                count = 2;
                return Entries;
            }

            count = 0;
            return null;
        }

        protected override object? CreateObject(nint externalComObject, CreateObjectFlags flags) => null;

        protected override void ReleaseObjects(IEnumerable objects)
        {
        }
    }
}