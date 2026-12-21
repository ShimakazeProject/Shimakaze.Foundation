using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;

using Shimakaze.Foundation.Graphics;
using Shimakaze.Foundation.Graphics.Windowing;
using Shimakaze.Foundation.Windowing;
using Shimakaze.Foundation.Windowing.Cocoa;
using Shimakaze.Foundation.Windowing.Input;
using Shimakaze.Foundation.Windowing.Wayland;
using Shimakaze.Foundation.Windowing.Win32;
using Shimakaze.Foundation.Windowing.X;

using SkiaSharp;
using SkiaSharp.HarfBuzz;

string? preferred = args is { Length: > 0 } ? args[0].Trim().ToLowerInvariant() : null;

if (preferred is "win32")
{
    if (OperatingSystem.IsWindowsVersionAtLeast(5, 1, 2600))
        Win32Application.Initialize();
}
else if (preferred is "cocoa")
{
    if (OperatingSystem.IsMacOS())
        CocoaApplication.Initialize();
}
else if (preferred is "x" or "x11")
{
    if (OperatingSystem.IsLinux())
        XApplication.Initialize();
}
else if (preferred is "wayland")
{
    if (OperatingSystem.IsLinux())
        WaylandApplication.Initialize();
}
else
{
    if (OperatingSystem.IsWindowsVersionAtLeast(5, 1, 2600))
    {
        Win32Application.Initialize();
    }
    else if (OperatingSystem.IsMacOS())
    {
        CocoaApplication.Initialize();
    }
    else if (OperatingSystem.IsLinux())
    {
        WaylandApplication.Initialize();
        XApplication.Initialize();
    }
}

using var app = Application.Create();
using var window = app.CreateWindow();
window.Title = "Shimakaze.Foundation.Graphics - Dawn + SkiaSharp MVP";
window.Size = new(960, 640);
window.MinSize = new(320, 240);
window.Show();

using var surface = window.CreateDawnSurface(new()
{
    PresentMode = GraphicsPresentMode.Fifo,
});

Lock stateLock = new();
float pointerX = 480f;
float pointerY = 320f;
bool pointerInside = false;
float scaleFactor = window.ScaleFactor;
bool resetFpsRequested = false;
List<(float X, float Y, double StartTime)> ripples = [];

var stopwatch = Stopwatch.StartNew();

window.DpiChanged += (_, e) =>
{
    using (stateLock.EnterScope())
        scaleFactor = e.ScaleFactor;
};
window.MouseMove += (_, e) =>
{
    using (stateLock.EnterScope())
    {
        pointerX = (float)e.Position.X;
        pointerY = (float)e.Position.Y;
        pointerInside = true;
    }
};
window.MouseLeave += (_, _) =>
{
    using (stateLock.EnterScope())
        pointerInside = false;
};
window.MouseDown += (_, e) =>
{
    using (stateLock.EnterScope())
        ripples.Add(((float)e.Position.X, (float)e.Position.Y, stopwatch.Elapsed.TotalSeconds));
};
window.KeyDown += (_, e) =>
{
    if (e.Key is Key.Escape)
    {
        window.Close();
    }
    else if (e.Key is Key.V)
    {
        surface.PresentMode = surface.PresentMode switch
        {
            GraphicsPresentMode.Fifo => GraphicsPresentMode.Mailbox,
            GraphicsPresentMode.Mailbox => GraphicsPresentMode.Immediate,
            _ => GraphicsPresentMode.Fifo,
        };
        using (stateLock.EnterScope())
            resetFpsRequested = true;
    }
};

bool running = true;
Thread renderThread = new(() =>
{
    int frameCounter = 0;
    double fpsWindowStart = stopwatch.Elapsed.TotalSeconds;
    double currentFps = 0;

    using var typeface = SKFontManager.Default.MatchCharacter('中') ?? SKTypeface.Default;
    using SKShaper textShaper = new(typeface);
    using SKFont titleFont = new(typeface, 18f);
    using SKFont bodyFont = new(typeface, 14f);
    using SKPaint fillPaint = new() { IsAntialias = true, Style = SKPaintStyle.Fill };
    using SKPaint strokePaint = new() { IsAntialias = true, Style = SKPaintStyle.Stroke };
    List<(float X, float Y, double StartTime)> activeRipples = [];

    while (Volatile.Read(ref running))
    {
        double elapsed = stopwatch.Elapsed.TotalSeconds;
        float currentPointerX;
        float currentPointerY;
        bool currentPointerInside;
        float currentScale;

        using (stateLock.EnterScope())
        {
            currentPointerX = pointerX;
            currentPointerY = pointerY;
            currentPointerInside = pointerInside;
            currentScale = scaleFactor;

            if (resetFpsRequested)
            {
                resetFpsRequested = false;
                frameCounter = 0;
                fpsWindowStart = elapsed;
            }

            if (ripples.Count > 0)
            {
                activeRipples.AddRange(ripples);
                ripples.Clear();
            }
        }

        using var frame = surface.BeginFrame();
        if (frame is null)
        {
            Thread.Sleep(16);
            continue;
        }

        frameCounter++;
        if (elapsed - fpsWindowStart >= 0.5)
        {
            currentFps = frameCounter / (elapsed - fpsWindowStart);
            frameCounter = 0;
            fpsWindowStart = elapsed;
        }

        var canvas = frame.Canvas;
        int pixelWidth = frame.Width;
        int pixelHeight = frame.Height;
        float logicalWidth = pixelWidth / currentScale;
        float logicalHeight = pixelHeight / currentScale;

        canvas.Save();
        canvas.Scale(currentScale);

        // 1. 背景渐变
        using (var bgShader = SKShader.CreateLinearGradient(
            new(0, 0),
            new(logicalWidth, logicalHeight),
            [new(0xFF0F172A), new(0xFF1E1B4B), new(0xFF0B132B)],
            [0f, 0.55f, 1f],
            SKShaderTileMode.Clamp))
        {
            fillPaint.Shader = bgShader;
            canvas.DrawRect(0, 0, logicalWidth, logicalHeight, fillPaint);
            fillPaint.Shader = null;
        }

        float cx = logicalWidth * 0.5f;
        float cy = logicalHeight * 0.5f;
        float baseRadius = MathF.Min(logicalWidth, logicalHeight) * 0.28f;

        // 2. 动态正弦波纹
        using (SKPathBuilder waveBuilder = new())
        {
            const int segments = 96;
            for (int i = 0; i <= segments; i++)
            {
                float t = (float)i / segments;
                float x = t * logicalWidth;
                float y = cy
                    + (MathF.Sin((t * MathF.PI * 4f) + (float)(elapsed * 2.2)) * 28f)
                    + (MathF.Cos((t * MathF.PI * 7f) - (float)(elapsed * 1.4)) * 12f);
                if (i is 0)
                    waveBuilder.MoveTo(x, y);
                else
                    waveBuilder.LineTo(x, y);
            }

            using var wavePath = waveBuilder.Detach();
            strokePaint.Color = new(0x5538BDF8);
            strokePaint.StrokeWidth = 2.5f;
            canvas.DrawPath(wavePath, strokePaint);
        }

        // 3. 旋转几何花瓣与轨道
        canvas.Save();
        canvas.Translate(cx, cy);
        canvas.RotateDegrees((float)(elapsed * 28.0));

        const int petalCount = 8;
        for (int i = 0; i < petalCount; i++)
        {
            float angle = i * (360f / petalCount);
            canvas.Save();
            canvas.RotateDegrees(angle);

            SKColor color = SKColor.FromHsl((float)(((i * 45.0) + (elapsed * 40.0)) % 360.0), 82f, 62f, 175);
            fillPaint.Color = color;
            SKRect rect = new(baseRadius * 0.22f, -baseRadius * 0.16f, baseRadius * 0.96f, baseRadius * 0.16f);
            canvas.DrawRoundRect(rect, 18f, 18f, fillPaint);

            strokePaint.Color = new(0x88FFFFFF);
            strokePaint.StrokeWidth = 1.5f;
            canvas.DrawRoundRect(rect, 18f, 18f, strokePaint);
            canvas.Restore();
        }

        canvas.Restore();

        // 4. 中心发光球
        using (var coreShader = SKShader.CreateRadialGradient(
            new(cx, cy),
            baseRadius * 0.45f,
            [new(0xFFFFFFFF), new(0xFF38BDF8), new(0x000EA5E9)],
            [0f, 0.45f, 1f],
            SKShaderTileMode.Clamp))
        {
            fillPaint.Shader = coreShader;
            canvas.DrawCircle(cx, cy, baseRadius * 0.45f, fillPaint);
            fillPaint.Shader = null;
        }

        // 5. 鼠标交互光晕与点击涟漪
        if (currentPointerInside)
        {
            using var pointerShader = SKShader.CreateRadialGradient(
                new(currentPointerX, currentPointerY),
                72f,
                [new(0x66F472B6), new(0x00F472B6)],
                [0f, 1f],
                SKShaderTileMode.Clamp);
            fillPaint.Shader = pointerShader;
            canvas.DrawCircle(currentPointerX, currentPointerY, 72f, fillPaint);
            fillPaint.Shader = null;
        }

        for (int i = activeRipples.Count - 1; i >= 0; i--)
        {
            var (rx, ry, startTime) = activeRipples[i];
            float age = (float)(elapsed - startTime);
            if (age > 1.2f)
            {
                activeRipples.RemoveAt(i);
                continue;
            }

            float progress = age / 1.2f;
            byte alpha = (byte)((1f - progress) * 220f);
            strokePaint.Color = new(0xF4, 0x72, 0xB6, alpha);
            strokePaint.StrokeWidth = 3f * (1f - (progress * 0.5f));
            canvas.DrawCircle(rx, ry, 16f + (progress * 140f), strokePaint);
        }

        // 6. 左上角状态卡片
        SKRect hudRect = new(16f, 16f, 510f, 162f);
        fillPaint.Color = new(0xAA0F172A);
        canvas.DrawRoundRect(hudRect, 12f, 12f, fillPaint);
        strokePaint.Color = new(0x6694A3B8);
        strokePaint.StrokeWidth = 1f;
        canvas.DrawRoundRect(hudRect, 12f, 12f, strokePaint);

        fillPaint.Color = SKColors.White;
        canvas.DrawShapedText(textShaper, "Shimakaze.Foundation.Graphics MVP", 30f, 44f, SKTextAlign.Left, titleFont, fillPaint);

        fillPaint.Color = new(0xFFCBD5E1);
        string pipelineMode = surface.IsGraphiteDawnActive ? "Dawn + Skia Graphite" : "Dawn SwapChain + Skia Raster";
        var requestedMode = surface.PresentMode;
        var actualMode = surface.ActualPresentMode;
        string presentInfo = requestedMode == actualMode
            ? $"{requestedMode}"
            : $"{requestedMode} (实际: {actualMode})";
        canvas.DrawShapedText(textShaper, $"Backend: {surface.BackendKind} ({pipelineMode})", 30f, 68f, SKTextAlign.Left, bodyFont, fillPaint);
        canvas.DrawShapedText(textShaper, $"Surface: {pixelWidth}x{pixelHeight} px  Scale: {currentScale:0.##}x  FPS: {currentFps:0.0}", 30f, 92f, SKTextAlign.Left, bodyFont, fillPaint);
        canvas.DrawShapedText(textShaper, $"PresentMode: {presentInfo}", 30f, 116f, SKTextAlign.Left, bodyFont, fillPaint);
        canvas.DrawShapedText(textShaper, "移动/点击鼠标交互 · 按 V 切换 Fifo/Mailbox/Immediate · 按 Esc 退出", 30f, 142f, SKTextAlign.Left, bodyFont, fillPaint);

        canvas.Restore();
        frame.Present();
    }
})
{
    Name = "Graphics.RenderLoop",
    IsBackground = true,
};

void StopRenderThreadAndDisposeSurface()
{
    Volatile.Write(ref running, false);
    if (renderThread.IsAlive)
        renderThread.Join();

    surface.Dispose();
}

window.Closing += (_, e) =>
{
    if (e.Cancel)
        return;

    StopRenderThreadAndDisposeSurface();
};

window.Closed += (_, _) =>
{
    StopRenderThreadAndDisposeSurface();
    app.Shutdown();
};

renderThread.Start();
app.MainWindow = window;
app.Run();
StopRenderThreadAndDisposeSurface();