using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;

using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.Com;
using Windows.Win32.UI.TextServices;

namespace Shimakaze.Foundation.Windowing.Win32;

/// <summary>
/// 表示基于 TSF <c>ITextStoreACP</c> 的文本存储实现，用于接收输入法组合与提交文本事件。
/// </summary>
[SupportedOSPlatform("windows5.1.2600")]
internal sealed unsafe class Win32TsfTextStore(
    HWND hwnd,
    Action onCompositionStart,
    Action<string, int> onCompositionUpdate,
    Action onCompositionEnd,
    Action<string> onTextCommitted)
    : ITextStoreACP, ITfContextOwnerCompositionSink
{
    // TODO(NativeAOT): 当前 TSF COM 互操作基于 CsWin32 传统接口，后续可迁移至 ComWrappers。
    private const uint TsLfSync = 0x00000001u;
    private const int EFail = unchecked((int)0x80004005);
    private const int ENoInterface = unchecked((int)0x80004002);
    private const int ENotImpl = unchecked((int)0x80004001);

    private readonly StringBuilder _text = new();
    private ITextStoreACPSink? _sink;
    private uint _lockType;
    private bool _hasPendingLock;
    private uint _pendingLockType;
    private int _selectionStart;
    private int _selectionEnd;
    private bool _isComposing;
    private LogicalPoint _imePosition;

    /// <summary>
    /// 设置输入法候选框的参考位置（相对于窗口客户区）。
    /// </summary>
    /// <param name="position">
    /// 相对于窗口客户区的坐标。
    /// </param>
    public void SetImePosition(LogicalPoint position) => _imePosition = position;

    /// <inheritdoc />
    public void AdviseSink(Guid* riid, object punk, uint dwMask)
    {
        if (riid is null || *riid != typeof(ITextStoreACPSink).GUID)
            Marshal.ThrowExceptionForHR(ENoInterface);

        _sink = punk as ITextStoreACPSink ?? throw new InvalidCastException();
    }

    /// <inheritdoc />
    public void UnadviseSink(object punk)
    {
        if (ReferenceEquals(_sink, punk))
            _sink = null;
    }

    /// <inheritdoc />
    public void RequestLock(uint dwLockFlags, HRESULT* phrSession)
    {
        if (phrSession is null)
            return;

        if (_sink is null)
        {
            *phrSession = (HRESULT)EFail;
            return;
        }

        if (_lockType is not 0)
        {
            if ((dwLockFlags & TsLfSync) is not 0)
            {
                *phrSession = (HRESULT)EFail;
                return;
            }

            _hasPendingLock = true;
            _pendingLockType = dwLockFlags;
            *phrSession = default;
            return;
        }

        _lockType = dwLockFlags;
        _sink.OnLockGranted((TEXT_STORE_LOCK_FLAGS)dwLockFlags);
        *phrSession = default;
        _lockType = 0;

        if (_hasPendingLock)
        {
            _hasPendingLock = false;
            uint pending = _pendingLockType;
            _lockType = pending;
            _sink.OnLockGranted((TEXT_STORE_LOCK_FLAGS)pending);
            _lockType = 0;
        }
    }

    /// <inheritdoc />
    public void GetStatus(TS_STATUS* pdcs)
    {
        if (pdcs is not null)
            *pdcs = default;
    }

    /// <inheritdoc />
    public void QueryInsert(int acpTestStart, int acpTestEnd, uint cch, out int pacpResultStart, out int pacpResultEnd)
    {
        int len = _text.Length;
        pacpResultStart = Math.Clamp(acpTestStart, 0, len);
        pacpResultEnd = Math.Clamp(acpTestEnd, pacpResultStart, len);
    }

    /// <inheritdoc />
    public void GetSelection(uint ulIndex, uint ulCount, TS_SELECTION_ACP* pSelection, out uint pcFetched)
    {
        if (pSelection is null || ulCount is 0 || (ulIndex is not 0 && ulIndex is not uint.MaxValue))
        {
            pcFetched = 0;
            return;
        }

        pSelection[0].acpStart = _selectionStart;
        pSelection[0].acpEnd = _selectionEnd;
        pSelection[0].style.ase = TsActiveSelEnd.TS_AE_END;
        pSelection[0].style.fInterimChar = false;
        pcFetched = 1;
    }

    /// <inheritdoc />
    public void SetSelection(uint ulCount, TS_SELECTION_ACP* pSelection)
    {
        if (pSelection is null || ulCount is 0)
            return;

        int len = _text.Length;
        _selectionStart = Math.Clamp(pSelection[0].acpStart, 0, len);
        _selectionEnd = Math.Clamp(pSelection[0].acpEnd, _selectionStart, len);
    }

    /// <inheritdoc />
    public void GetText(
        int acpStart,
        int acpEnd,
        PWSTR pchPlain,
        uint cchPlainReq,
        out uint pcchPlainRet,
        TS_RUNINFO* prgRunInfo,
        uint cRunInfoReq,
        out uint pcRunInfoRet,
        out int pacpNext)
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

        pcchPlainRet = (uint)count;
        if (prgRunInfo is not null && cRunInfoReq > 0)
        {
            prgRunInfo[0].uCount = (uint)count;
            prgRunInfo[0].type = TsRunType.TS_RT_PLAIN;
            pcRunInfoRet = 1;
        }
        else
        {
            pcRunInfoRet = 0;
        }

        pacpNext = start + count;
    }

    /// <inheritdoc />
    public void SetText(uint dwFlags, int acpStart, int acpEnd, PCWSTR pchText, uint cch, TS_TEXTCHANGE* pChange)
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

        if (_isComposing)
            onCompositionUpdate(_text.ToString(), _selectionEnd);
    }

    /// <inheritdoc />
    public void GetFormattedText(int acpStart, int acpEnd, out IDataObject ppDataObject)
        => throw new NotImplementedException();

    /// <inheritdoc />
    public void GetEmbedded(int acpPos, Guid* rguidService, Guid* riid, out object ppunk)
        => throw new NotImplementedException();

    /// <inheritdoc />
    public void QueryInsertEmbedded(Guid* pguidService, FORMATETC* pFormatEtc, BOOL* pfInsertable)
    {
        if (pfInsertable is not null)
            *pfInsertable = false;
    }

    /// <inheritdoc />
    public void InsertEmbedded(uint dwFlags, int acpStart, int acpEnd, IDataObject pDataObject, TS_TEXTCHANGE* pChange)
        => throw new NotImplementedException();

    /// <inheritdoc />
    public void InsertTextAtSelection(
        uint dwFlags,
        PCWSTR pchText,
        uint cch,
        out int pacpStart,
        out int pacpEnd,
        TS_TEXTCHANGE* pChange)
    {
        int start = _selectionStart;
        int end = _selectionEnd;
        _text.Remove(start, end - start);
        if (pchText.Value is not null && cch > 0)
            _text.Insert(start, new ReadOnlySpan<char>(pchText.Value, (int)cch));

        _selectionStart = start + (int)cch;
        _selectionEnd = _selectionStart;

        pacpStart = start;
        pacpEnd = _selectionEnd;
        if (pChange is not null)
        {
            pChange->acpStart = start;
            pChange->acpOldEnd = end;
            pChange->acpNewEnd = _selectionEnd;
        }

        if (_isComposing)
            onCompositionUpdate(_text.ToString(), _selectionEnd);
    }

    /// <inheritdoc />
    public void InsertEmbeddedAtSelection(uint dwFlags, IDataObject pDataObject, out int pacpStart, out int pacpEnd, TS_TEXTCHANGE* pChange)
        => throw new NotImplementedException();

    /// <inheritdoc />
    public void RequestSupportedAttrs(uint dwFlags, uint cFilterAttrs, Guid* paFilterAttrs)
    {
    }

    /// <inheritdoc />
    public void RequestAttrsAtPosition(int acpPos, uint cFilterAttrs, Guid* paFilterAttrs, uint dwFlags)
    {
    }

    /// <inheritdoc />
    public void RequestAttrsTransitioningAtPosition(int acpPos, uint cFilterAttrs, Guid* paFilterAttrs, uint dwFlags)
    {
    }

    /// <inheritdoc />
    public void FindNextAttrTransition(
        int acpStart,
        int acpHalt,
        uint cFilterAttrs,
        Guid* paFilterAttrs,
        uint dwFlags,
        out int pacpNext,
        BOOL* pfFound,
        out int plFoundOffset)
    {
        pacpNext = 0;
        if (pfFound is not null)
            *pfFound = false;
        plFoundOffset = 0;
    }

    /// <inheritdoc />
    public void RetrieveRequestedAttrs(uint ulCount, TS_ATTRVAL[] paAttrVals, out uint pcFetched)
        => pcFetched = 0;

    /// <inheritdoc />
    public void GetEndACP(out int pacp) => pacp = _text.Length;

    /// <inheritdoc />
    public void GetActiveView(out uint pvcView) => pvcView = 0;

    /// <inheritdoc />
    public void GetACPFromPoint(uint vcView, Point* ptScreen, uint dwFlags, out int pacp)
    {
        pacp = _selectionEnd;
        Marshal.ThrowExceptionForHR(unchecked((int)0x80040202)); // TS_E_NOLAYOUT
    }

    /// <inheritdoc />
    public void GetTextExt(uint vcView, int acpStart, int acpEnd, RECT* prc, BOOL* pfClipped)
    {
        if (prc is null || pfClipped is null)
            return;

        uint dpi = hwnd.IsNull ? 96u : PInvoke.GetDpiForWindow(hwnd);
        float scale = dpi is 0 ? 1.0f : dpi / 96.0f;
        Point pt = new((int)Math.Round(_imePosition.X * scale), (int)Math.Round(_imePosition.Y * scale));
        PInvoke.ClientToScreen(hwnd, ref pt);

        prc->left = pt.X;
        prc->top = pt.Y;
        prc->right = pt.X + 1;
        prc->bottom = pt.Y + (int)Math.Round(20 * scale);
        *pfClipped = false;
    }

    /// <inheritdoc />
    public void GetScreenExt(uint vcView, RECT* prc)
    {
        if (prc is not null)
            PInvoke.GetWindowRect(hwnd, prc);
    }

    /// <inheritdoc />
    public void GetWnd(uint vcView, HWND* phwnd)
    {
        if (phwnd is not null)
            *phwnd = hwnd;
    }

    /// <inheritdoc />
    public void OnStartComposition(ITfCompositionView pComposition, BOOL* pfOk)
    {
        if (pfOk is not null)
            *pfOk = true;

        _isComposing = true;
        _text.Clear();
        _selectionStart = 0;
        _selectionEnd = 0;
        onCompositionStart();
    }

    /// <inheritdoc />
    public void OnUpdateComposition(ITfCompositionView pComposition, ITfRange pRangeNew)
    {
        if (_isComposing)
            onCompositionUpdate(_text.ToString(), _selectionEnd);
    }

    /// <inheritdoc />
    public void OnEndComposition(ITfCompositionView pComposition)
    {
        _isComposing = false;
        string committed = _text.ToString();
        _text.Clear();
        _selectionStart = 0;
        _selectionEnd = 0;

        onCompositionEnd();
        if (!string.IsNullOrEmpty(committed))
            onTextCommitted(committed);
    }
}