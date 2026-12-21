using System;
using System.Collections.Concurrent;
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

long pointerPacked = PackPoint(480f, 320f);
int pointerInside = 0;
float scaleFactor = window.ScaleFactor;
int fpsCapEnabled = 1;
int resetFpsRequested = 0;
ConcurrentQueue<(float X, float Y, double StartTime)> ripples = new();

var stopwatch = Stopwatch.StartNew();

window.DpiChanged += (_, e) => Volatile.Write(ref scaleFactor, e.ScaleFactor);
window.MouseMove += (_, e) =>
{
    Volatile.Write(ref pointerPacked, PackPoint((float)e.Position.X, (float)e.Position.Y));
    Volatile.Write(ref pointerInside, 1);
};
window.MouseLeave += (_, _) => Volatile.Write(ref pointerInside, 0);
window.MouseDown += (_, e) => ripples.Enqueue(((float)e.Position.X, (float)e.Position.Y, stopwatch.Elapsed.TotalSeconds));
window.KeyDown += (_, e) =>
{
    if (e.Key is Key.Escape)
    {
        window.Close();
    }
    else if (e.Key is Key.F1)
    {
        Volatile.Write(ref fpsCapEnabled, Volatile.Read(ref fpsCapEnabled) is 0 ? 1 : 0);
        Volatile.Write(ref resetFpsRequested, 1);
    }
    else if (e.Key is Key.F2)
    {
        surface.PresentMode = surface.PresentMode switch
        {
            GraphicsPresentMode.Fifo => GraphicsPresentMode.Mailbox,
            GraphicsPresentMode.Mailbox => GraphicsPresentMode.Immediate,
            _ => GraphicsPresentMode.Fifo,
        };
        Volatile.Write(ref resetFpsRequested, 1);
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
    using SKPaint imagePaint = new() { IsAntialias = false };

    string pipelineMode = surface.IsGraphiteDawnActive ? "Dawn + Skia Graphite" : "Dawn SwapChain + Skia Raster";
    using var titleBlob = ShapeToBlob(textShaper, "Shimakaze.Foundation.Graphics MVP", titleFont);
    using var backendBlob = ShapeToBlob(textShaper, $"Backend: {surface.BackendKind} ({pipelineMode})", bodyFont);
    using var hintBlob = ShapeToBlob(textShaper, "移动/点击鼠标交互 · F1 切换60帧锁 · F2 切换呈现模式 · Esc 退出", bodyFont);

    SKTextBlob? metricsBlob = null;
    string lastMetricsText = string.Empty;
    SKTextBlob? presentBlob = null;
    string lastPresentText = string.Empty;

    SKImage? cachedBgImage = null;
    SKImage? cachedCoreImage = null;
    SKImage? cachedPointerImage = null;
    int cachedWidth = 0;
    int cachedHeight = 0;
    float cachedCoreRadius = 0;
    float cachedPointerScale = 0;

    const int waveSegments = 64;
    var wavePoints = new SKPoint[waveSegments + 1];
    List<(float X, float Y, double StartTime)> activeRipples = [];
    const double targetFrameSeconds = 1.0 / 60.0;
    double nextFrameDeadline = stopwatch.Elapsed.TotalSeconds;

    try
    {
        while (Volatile.Read(ref running))
        {
            double elapsed = stopwatch.Elapsed.TotalSeconds;
            var (currentPointerX, currentPointerY) = UnpackPoint(Volatile.Read(ref pointerPacked));
            bool currentPointerInside = Volatile.Read(ref pointerInside) is not 0;
            float currentScale = Volatile.Read(ref scaleFactor);
            bool currentFpsCap = Volatile.Read(ref fpsCapEnabled) is not 0;

            if (Interlocked.Exchange(ref resetFpsRequested, 0) is not 0)
            {
                frameCounter = 0;
                fpsWindowStart = elapsed;
                nextFrameDeadline = elapsed;
            }

            while (ripples.TryDequeue(out var ripple))
                activeRipples.Add(ripple);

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
            float baseRadius = MathF.Min(logicalWidth, logicalHeight) * 0.28f;
            float coreRadius = baseRadius * 0.45f;

            // 预烘焙静态渐变背景与中心发光球，避免每帧在 CPU 上逐像素重算全屏渐变
            if (cachedBgImage is null
                || cachedWidth != pixelWidth
                || cachedHeight != pixelHeight)
            {
                cachedBgImage?.Dispose();
                cachedBgImage = BakeBackground(pixelWidth, pixelHeight);
                cachedWidth = pixelWidth;
                cachedHeight = pixelHeight;
            }

            if (cachedCoreImage is null
                || MathF.Abs(cachedCoreRadius - coreRadius) > 0.5f)
            {
                cachedCoreImage?.Dispose();
                cachedCoreImage = BakeRadialGlow(coreRadius, currentScale, [new(0xFFFFFFFF), new(0xFF38BDF8), new(0x000EA5E9)], [0f, 0.45f, 1f]);
                cachedCoreRadius = coreRadius;
            }

            if (cachedPointerImage is null
                || MathF.Abs(cachedPointerScale - currentScale) > 0.01f)
            {
                cachedPointerImage?.Dispose();
                cachedPointerImage = BakeRadialGlow(72f, currentScale, [new(0x66F472B6), new(0x00F472B6)], [0f, 1f]);
                cachedPointerScale = currentScale;
            }

            // 1. 背景渐变（直接像素拷贝）
            canvas.DrawImage(cachedBgImage, 0, 0, SKSamplingOptions.Default, imagePaint);

            canvas.Save();
            canvas.Scale(currentScale);

            float cx = logicalWidth * 0.5f;
            float cy = logicalHeight * 0.5f;

            // 2. 动态正弦波纹（复用点数组，避免每帧分配 SKPath）
            float phaseA = (float)(elapsed * 2.2);
            float phaseB = (float)(elapsed * 1.4);
            for (int i = 0; i <= waveSegments; i++)
            {
                float t = (float)i / waveSegments;
                float x = t * logicalWidth;
                float y = cy
                    + (MathF.Sin((t * MathF.PI * 4f) + phaseA) * 28f)
                    + (MathF.Cos((t * MathF.PI * 7f) - phaseB) * 12f);
                wavePoints[i] = new(x, y);
            }

            strokePaint.Color = new(0x5538BDF8);
            strokePaint.StrokeWidth = 2.5f;
            canvas.DrawPoints(SKPointMode.Polygon, wavePoints, strokePaint);

            // 3. 旋转几何花瓣与轨道
            canvas.Save();
            canvas.Translate(cx, cy);
            canvas.RotateDegrees((float)(elapsed * 28.0));

            const int petalCount = 8;
            SKRect petalRect = new(baseRadius * 0.22f, -baseRadius * 0.16f, baseRadius * 0.96f, baseRadius * 0.16f);
            strokePaint.Color = new(0x88FFFFFF);
            strokePaint.StrokeWidth = 1.5f;
            for (int i = 0; i < petalCount; i++)
            {
                canvas.Save();
                canvas.RotateDegrees(i * (360f / petalCount));

                fillPaint.Color = SKColor.FromHsl((float)(((i * 45.0) + (elapsed * 40.0)) % 360.0), 82f, 62f, 175);
                canvas.DrawRoundRect(petalRect, 18f, 18f, fillPaint);
                canvas.DrawRoundRect(petalRect, 18f, 18f, strokePaint);
                canvas.Restore();
            }

            canvas.Restore();

            // 4. 中心发光球（使用预烘焙纹理）
            SKRect coreDest = new(cx - coreRadius, cy - coreRadius, cx + coreRadius, cy + coreRadius);
            canvas.DrawImage(cachedCoreImage, coreDest, SKSamplingOptions.Default, imagePaint);

            // 5. 鼠标交互光晕（使用预烘焙纹理）与点击涟漪
            if (currentPointerInside)
            {
                SKRect pointerDest = new(currentPointerX - 72f, currentPointerY - 72f, currentPointerX + 72f, currentPointerY + 72f);
                canvas.DrawImage(cachedPointerImage, pointerDest, SKSamplingOptions.Default, imagePaint);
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

            // 6. 左上角状态卡片（复用 HarfBuzz 塑形结果，仅在内容变化时重建）
            SKRect hudRect = new(16f, 16f, 510f, 162f);
            fillPaint.Color = new(0xAA0F172A);
            canvas.DrawRoundRect(hudRect, 12f, 12f, fillPaint);
            strokePaint.Color = new(0x6694A3B8);
            strokePaint.StrokeWidth = 1f;
            canvas.DrawRoundRect(hudRect, 12f, 12f, strokePaint);

            fillPaint.Color = SKColors.White;
            if (titleBlob is not null)
                canvas.DrawText(titleBlob, 30f, 44f, fillPaint);

            fillPaint.Color = new(0xFFCBD5E1);
            if (backendBlob is not null)
                canvas.DrawText(backendBlob, 30f, 68f, fillPaint);

            string metricsText = $"Surface: {pixelWidth}x{pixelHeight} px  Scale: {currentScale:0.##}x  FPS: {currentFps:0.0}";
            if (!string.Equals(metricsText, lastMetricsText, StringComparison.Ordinal))
            {
                metricsBlob?.Dispose();
                metricsBlob = ShapeToBlob(textShaper, metricsText, bodyFont);
                lastMetricsText = metricsText;
            }

            if (metricsBlob is not null)
                canvas.DrawText(metricsBlob, 30f, 92f, fillPaint);

            var requestedMode = surface.PresentMode;
            var actualMode = surface.ActualPresentMode;
            string modeLabel = requestedMode == actualMode
                ? $"{requestedMode}"
                : $"{requestedMode} (实际: {actualMode})";
            string capLabel = currentFpsCap ? "60 FPS" : "不限";
            string presentText = $"PresentMode: {modeLabel}  ·  帧率锁: {capLabel}";
            if (!string.Equals(presentText, lastPresentText, StringComparison.Ordinal))
            {
                presentBlob?.Dispose();
                presentBlob = ShapeToBlob(textShaper, presentText, bodyFont);
                lastPresentText = presentText;
            }

            if (presentBlob is not null)
                canvas.DrawText(presentBlob, 30f, 116f, fillPaint);

            if (hintBlob is not null)
                canvas.DrawText(hintBlob, 30f, 142f, fillPaint);

            canvas.Restore();
            frame.Present();

            if (currentFpsCap)
            {
                nextFrameDeadline += targetFrameSeconds;
                double now = stopwatch.Elapsed.TotalSeconds;
                if (nextFrameDeadline < now - targetFrameSeconds)
                    nextFrameDeadline = now;

                while (Volatile.Read(ref running))
                {
                    double remaining = nextFrameDeadline - stopwatch.Elapsed.TotalSeconds;
                    if (remaining <= 0)
                        break;

                    if (remaining > 0.002)
                        Thread.Sleep(1);
                    else
                        Thread.SpinWait(64);
                }
            }
        }
    }
    finally
    {
        metricsBlob?.Dispose();
        presentBlob?.Dispose();
        cachedBgImage?.Dispose();
        cachedCoreImage?.Dispose();
        cachedPointerImage?.Dispose();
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

static long PackPoint(float x, float y)
{
    return ((long)BitConverter.SingleToUInt32Bits(x) << 32) | BitConverter.SingleToUInt32Bits(y);
}


static (float X, float Y) UnpackPoint(long packed)
{
    return (BitConverter.UInt32BitsToSingle((uint)(packed >>> 32)), BitConverter.UInt32BitsToSingle((uint)packed));
}


static SKTextBlob? ShapeToBlob(SKShaper shaper, string text, SKFont font)
{
    var result = shaper.Shape(text, font);
    if (result.Codepoints.Length is 0)
        return null;

    using SKTextBlobBuilder builder = new();
    var run = builder.AllocatePositionedRun(font, result.Codepoints.Length);
    var glyphs = run.Glyphs;
    var positions = run.Positions;
    for (int i = 0; i < result.Codepoints.Length; i++)
    {
        glyphs[i] = (ushort)result.Codepoints[i];
        positions[i] = result.Points[i];
    }

    return builder.Build();
}

static SKImage BakeBackground(int width, int height)
{
    using var surface = SKSurface.Create(new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Premul));
    using var shader = SKShader.CreateLinearGradient(
        new(0, 0),
        new(width, height),
        [new(0xFF0F172A), new(0xFF1E1B4B), new(0xFF0B132B)],
        [0f, 0.55f, 1f],
        SKShaderTileMode.Clamp);
    using SKPaint paint = new() { Shader = shader };
    surface.Canvas.DrawRect(0, 0, width, height, paint);
    return surface.Snapshot();
}

static SKImage BakeRadialGlow(float radius, float scale, SKColor[] colors, float[] colorPos)
{
    int size = Math.Max(2, (int)MathF.Ceiling(radius * 2f * scale));
    using var surface = SKSurface.Create(new SKImageInfo(size, size, SKColorType.Bgra8888, SKAlphaType.Premul));
    float half = size * 0.5f;
    using var shader = SKShader.CreateRadialGradient(
        new(half, half),
        half,
        colors,
        colorPos,
        SKShaderTileMode.Clamp);
    using SKPaint paint = new() { IsAntialias = true, Shader = shader };
    surface.Canvas.DrawCircle(half, half, half, paint);
    return surface.Snapshot();
}