using System.Collections.Concurrent;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;

using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Graphics.Gdi;
using Windows.Win32.UI.WindowsAndMessaging;

namespace Shimakaze.Foundation.Windowing.Win32;

public sealed unsafe partial class Win32Window
{
    private const string WindowClassName = "Shimakaze.Foundation.Windowing.Win32.Window";
    private static readonly Lock ClassLock = new();
    private static readonly ConcurrentDictionary<nint, Win32Window> Windows = new();
    private static ushort s_windowClassAtom;

    private static void EnsureWindowClassRegistered()
    {
        if (Volatile.Read(ref s_windowClassAtom) is not 0)
            return;

        using (ClassLock.EnterScope())
        {
            if (s_windowClassAtom is not 0)
                return;

            var hInstance = PInvoke.GetModuleHandle((PCWSTR)null);
            fixed (char* pClassName = WindowClassName)
            {
                WNDCLASSEXW wc = new()
                {
                    cbSize = (uint)Unsafe.SizeOf<WNDCLASSEXW>(),
                    style = WNDCLASS_STYLES.CS_HREDRAW | WNDCLASS_STYLES.CS_VREDRAW,
                    lpfnWndProc = &WndProc,
                    hInstance = hInstance,
                    hCursor = PInvoke.LoadCursor(HINSTANCE.Null, PInvoke.IDC_ARROW),
                    hbrBackground = new HBRUSH(6),
                    lpszClassName = pClassName,
                };

                ushort atom = PInvoke.RegisterClassEx(wc);
                if (atom is 0)
                    throw new Win32Exception(Marshal.GetLastWin32Error());

                Volatile.Write(ref s_windowClassAtom, atom);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static LRESULT WndProc(HWND hWnd, uint msg, WPARAM wParam, LPARAM lParam)
        => Windows.TryGetValue((nint)hWnd.Value, out var window)
            ? window.WndProc(msg, wParam, lParam)
            : PInvoke.DefWindowProc(hWnd, msg, wParam, lParam);
}