using System;

using Shimakaze.Foundation.Windowing.Input;
using Shimakaze.Foundation.Windowing.Wayland.Native;

namespace Shimakaze.Foundation.Windowing.Wayland;

public sealed unsafe partial class WaylandWindow
{
    private void DrawWindowContent(int width, int height, int offset = 0)
    {
        Span<uint> pixels = new((byte*)_shmMap + offset, width * height);
        pixels.Fill(0xFFF0F0F0u);

        if (!UseClientDecorations)
            return;

        // Windows 10 浅色窗口样式：白色标题栏、中性灰 1px 边框、黑/灰符号与左对齐标题。
        uint borderColor = _isFocused ? 0xFF707070u : 0xFFAAAAAAu;
        const uint titleBackground = 0xFFFFFFFFu;
        const uint titleSeparator = 0xFFE5E5E5u;
        uint symbolColor = _isFocused ? 0xFF000000u : 0xFF999999u;

        int titleHeight = Math.Min(ClientDecorationTitleBarHeight, height);
        pixels[..(titleHeight * width)].Fill(titleBackground);
        pixels[..width].Fill(borderColor);
        pixels[((height - 1) * width)..].Fill(borderColor);
        for (int y = 0; y < height; y++)
        {
            pixels[y * width] = borderColor;
            pixels[(y * width) + width - 1] = borderColor;
        }

        if (titleHeight < height)
            pixels[((titleHeight - 1) * width)..(titleHeight * width)].Fill(titleSeparator);

        if (titleHeight < 15 || width < (ClientDecorationButtonWidth * 3) + 2)
            return;

        int closeX = width - 1 - ClientDecorationButtonWidth;
        int maximizeX = closeX - ClientDecorationButtonWidth;
        int minimizeX = maximizeX - ClientDecorationButtonWidth;
        int centerY = titleHeight / 2;

        if (_hoveredButton is 3)
            FillRect(pixels, width, closeX, 1, ClientDecorationButtonWidth, titleHeight - 2, 0xFFE81123u);
        else if (_hoveredButton is 2)
            FillRect(pixels, width, maximizeX, 1, ClientDecorationButtonWidth, titleHeight - 2, 0xFFE5E5E5u);
        else if (_hoveredButton is 1)
            FillRect(pixels, width, minimizeX, 1, ClientDecorationButtonWidth, titleHeight - 2, 0xFFE5E5E5u);

        uint closeColor = _hoveredButton is 3 ? 0xFFFFFFFFu : symbolColor;
        DrawCloseIcon(pixels, width, closeX + (ClientDecorationButtonWidth / 2), centerY, closeColor);
        if (_state is WindowState.Maximized)
            DrawRestoreIcon(pixels, width, maximizeX + (ClientDecorationButtonWidth / 2), centerY, symbolColor);
        else
            DrawMaximizeIcon(pixels, width, maximizeX + (ClientDecorationButtonWidth / 2), centerY, symbolColor);
        DrawMinimizeIcon(pixels, width, minimizeX + (ClientDecorationButtonWidth / 2), centerY, symbolColor);

        _titleText ??= new WaylandTitleText();
        _titleText.Draw(pixels, width, titleHeight, minimizeX - 4, _title, symbolColor);
    }

    internal void UpdateClientSideHover(LogicalPoint position)
    {
        if (!UseClientDecorations || !_isVisible)
        {
            ClearClientSideHover();
            return;
        }

        int width = Math.Max(1, (int)Math.Round(_size.Width));
        int x = (int)Math.Floor(position.X);
        int y = (int)Math.Floor(position.Y);

        int button = 0;
        if (y >= 0 && y < ClientDecorationTitleBarHeight && x >= 0 && x < width)
        {
            if (x >= width - ClientDecorationButtonWidth)
                button = 3;
            else if (x >= width - (ClientDecorationButtonWidth * 2))
                button = 2;
            else if (x >= width - (ClientDecorationButtonWidth * 3))
                button = 1;
        }

        if (_hoveredButton != button)
        {
            _hoveredButton = button;
            Invalidate();
        }
    }

    internal void ClearClientSideHover()
    {
        if (_hoveredButton is not 0)
        {
            _hoveredButton = 0;
            Invalidate();
        }
    }

    internal bool HandleClientSidePointerButton(MouseButton button, LogicalPoint position, uint serial)
    {
        if (button is not MouseButton.Left || !UseClientDecorations || !_isVisible)
            return false;

        int width = Math.Max(1, (int)Math.Round(_size.Width));
        int height = Math.Max(1, (int)Math.Round(_size.Height));
        int x = (int)Math.Floor(position.X);
        int y = (int)Math.Floor(position.Y);
        if (x < 0 || y < 0 || x >= width || y >= height)
            return false;

        uint edges = 0;
        if (x < ClientDecorationEdgeSize)
            edges |= 4; // left
        if (x >= width - ClientDecorationEdgeSize)
            edges |= 8; // right
        if (y < ClientDecorationEdgeSize)
            edges |= 1; // top
        if (y >= height - ClientDecorationEdgeSize)
            edges |= 2; // bottom
        if (edges is not 0)
        {
            if (_app.Seat is not 0)
            {
                WaylandClient.wl_proxy_marshal_flags(
                    _xdgToplevel,
                    6,
                    null,
                    WaylandClient.wl_proxy_get_version(_xdgToplevel),
                    0,
                    _app.Seat,
                    serial,
                    edges);
                _ = WaylandClient.wl_display_flush(_app.Display);
            }

            return true;
        }

        if (y >= ClientDecorationTitleBarHeight)
            return false;

        if (x >= width - ClientDecorationButtonWidth)
        {
            Close();
            return true;
        }

        if (x >= width - (ClientDecorationButtonWidth * 2))
        {
            if (_state is WindowState.Maximized)
                Restore();
            else
                Maximize();
            return true;
        }

        if (x >= width - (ClientDecorationButtonWidth * 3))
        {
            Minimize();
            return true;
        }

        long now = Environment.TickCount64;
        if (now - _lastTitleBarClickTicks <= 500)
        {
            _lastTitleBarClickTicks = 0;
            if (_state is WindowState.Maximized)
                Restore();
            else
                Maximize();
            return true;
        }

        _lastTitleBarClickTicks = now;

        if (_app.Seat is not 0)
        {
            WaylandClient.wl_proxy_marshal_flags(
                _xdgToplevel,
                5,
                null,
                WaylandClient.wl_proxy_get_version(_xdgToplevel),
                0,
                _app.Seat,
                serial);
            _ = WaylandClient.wl_display_flush(_app.Display);
        }

        return true;
    }

    private static void DrawCloseIcon(Span<uint> pixels, int width, int centerX, int centerY, uint color)
    {
        for (int i = -5; i <= 5; i++)
        {
            SetPixel(pixels, width, centerX + i, centerY + i, color);
            SetPixel(pixels, width, centerX + i, centerY - i, color);
        }
    }

    private static void DrawMaximizeIcon(Span<uint> pixels, int width, int centerX, int centerY, uint color)
    {
        for (int i = -5; i <= 5; i++)
        {
            SetPixel(pixels, width, centerX + i, centerY - 5, color);
            SetPixel(pixels, width, centerX + i, centerY + 5, color);
            SetPixel(pixels, width, centerX - 5, centerY + i, color);
            SetPixel(pixels, width, centerX + 5, centerY + i, color);
        }
    }

    private static void DrawRestoreIcon(Span<uint> pixels, int width, int centerX, int centerY, uint color)
    {
        // 前景小方框（左下）
        for (int i = -5; i <= 3; i++)
        {
            SetPixel(pixels, width, centerX + i, centerY - 3, color);
            SetPixel(pixels, width, centerX + i, centerY + 5, color);
            SetPixel(pixels, width, centerX - 5, centerY + i + 2, color);
            SetPixel(pixels, width, centerX + 3, centerY + i + 2, color);
        }

        // 背景小方框（右上露出的顶边与右边）
        for (int i = -3; i <= 5; i++)
            SetPixel(pixels, width, centerX + i, centerY - 5, color);
        for (int i = -5; i <= 3; i++)
            SetPixel(pixels, width, centerX + 5, centerY + i, color);
    }

    private static void DrawMinimizeIcon(Span<uint> pixels, int width, int centerX, int centerY, uint color)
    {
        for (int i = -5; i <= 5; i++)
            SetPixel(pixels, width, centerX + i, centerY, color);
    }

    private static void FillRect(Span<uint> pixels, int stride, int x, int y, int rectWidth, int rectHeight, uint color)
    {
        int maxY = y + rectHeight;
        for (int row = Math.Max(0, y); row < maxY; row++)
        {
            int rowStart = (row * stride) + x;
            if (rowStart < 0 || rowStart + rectWidth > pixels.Length)
                continue;
            pixels.Slice(rowStart, rectWidth).Fill(color);
        }
    }

    private static void SetPixel(Span<uint> pixels, int width, int x, int y, uint color)
    {
        if (x < 0 || x >= width || y < 0)
            return;

        int index = (y * width) + x;
        if ((uint)index < (uint)pixels.Length)
            pixels[index] = color;
    }
}
