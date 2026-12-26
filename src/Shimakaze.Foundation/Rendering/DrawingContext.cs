using System;

using Shimakaze.Foundation.Media;

using SkiaSharp;

namespace Shimakaze.Foundation.Rendering;

/// <summary>
/// 表示用于向保留模式场景录制 2D 绘图指令的上下文。
/// </summary>
/// <remarks>
/// 控件在 UI 线程的 <c>OnRender</c> 阶段向本上下文提交绘图指令，底层录制为不可变的
/// <see cref="SKPicture"/>，再由独立渲染线程按需回放至 <c>IGraphicsSurface</c>。
/// </remarks>
public sealed class DrawingContext : IDisposable
{
    private readonly SKCanvas _canvas;
    private readonly SKPaint _fillPaint = new() { IsAntialias = true, Style = SKPaintStyle.Fill };
    private readonly SKPaint _strokePaint = new() { IsAntialias = true, Style = SKPaintStyle.Stroke };
    private readonly SKPaint _imagePaint = new() { IsAntialias = true };
    private bool _disposed;

    internal DrawingContext(SKCanvas canvas) => _canvas = canvas;

    /// <summary>
    /// 推入平移变换状态，释放返回的作用域时自动恢复。
    /// </summary>
    public StateScope PushTranslate(double dx, double dy)
    {
        int saveCount = _canvas.Save();
        if (dx is not 0 || dy is not 0)
            _canvas.Translate((float)dx, (float)dy);

        return new(_canvas, saveCount);
    }

    /// <summary>
    /// 推入先平移后缩放的二维变换状态，释放返回的作用域时自动恢复。
    /// </summary>
    public StateScope PushTransform(double translateX, double translateY, double scaleX, double scaleY)
    {
        int saveCount = _canvas.Save();
        if (translateX is not 0 || translateY is not 0)
            _canvas.Translate((float)translateX, (float)translateY);

        if (!scaleX.Equals(1.0) || !scaleY.Equals(1.0))
            _canvas.Scale((float)scaleX, (float)scaleY);

        return new(_canvas, saveCount);
    }

    /// <summary>
    /// 推入绕指定中心点缩放的二维变换状态，释放返回的作用域时自动恢复。
    /// </summary>
    public StateScope PushScale(double scaleX, double scaleY, double centerX, double centerY)
    {
        if (scaleX.Equals(1.0) && scaleY.Equals(1.0))
            return default;

        int saveCount = _canvas.Save();
        if (centerX is not 0 || centerY is not 0)
            _canvas.Translate((float)centerX, (float)centerY);

        _canvas.Scale((float)scaleX, (float)scaleY);

        if (centerX is not 0 || centerY is not 0)
            _canvas.Translate((float)-centerX, (float)-centerY);

        return new(_canvas, saveCount);
    }

    /// <summary>
    /// 推入不透明度合成图层（用于淡入淡出等动效），释放返回的作用域时自动合成并恢复画布状态。
    /// </summary>
    public StateScope PushOpacity(double opacity)
    {
        double clamped = Math.Clamp(opacity, 0.0, 1.0);
        if (clamped >= 1.0)
            return default;

        int saveCount = _canvas.Save();
        byte alpha = (byte)Math.Round(clamped * 255.0);
        using SKPaint layerPaint = new()
        {
            Color = new(255, 255, 255, alpha),
        };
        _canvas.SaveLayer(layerPaint);
        return new(_canvas, saveCount);
    }

    /// <summary>
    /// 推入矩形裁剪区域，释放返回的作用域时自动恢复。
    /// </summary>
    public StateScope PushClip(Rect rect)
    {
        int saveCount = _canvas.Save();
        _canvas.ClipRect(ToSKRect(rect), antialias: true);
        return new(_canvas, saveCount);
    }

    /// <summary>
    /// 推入圆角矩形裁剪区域，释放返回的作用域时自动恢复。
    /// </summary>
    public StateScope PushRoundedClip(Rect rect, CornerRadius cornerRadius)
    {
        int saveCount = _canvas.Save();
        if (cornerRadius.HasRadius)
        {
            using var roundRect = CreateRoundRect(rect, cornerRadius);
            _canvas.ClipRoundRect(roundRect, antialias: true);
        }
        else
        {
            _canvas.ClipRect(ToSKRect(rect), antialias: true);
        }

        return new(_canvas, saveCount);
    }

    /// <summary>
    /// 推入扣除边框线宽后的内层圆角裁剪区域，避免子内容覆盖边框或溢出圆角外侧。
    /// </summary>
    internal StateScope PushInsetRoundedClip(Size size, CornerRadius cornerRadius, double inset)
    {
        if (inset <= 0)
            return default;

        var innerRect = new Rect(size).Deflate(new(inset));
        if (!cornerRadius.HasRadius)
            return PushClip(innerRect);

        CornerRadius innerRadius = new(
            Math.Max(0, cornerRadius.TopLeft - inset),
            Math.Max(0, cornerRadius.TopRight - inset),
            Math.Max(0, cornerRadius.BottomRight - inset),
            Math.Max(0, cornerRadius.BottomLeft - inset));
        return PushRoundedClip(innerRect, innerRadius);
    }

    /// <summary>
    /// 在指定圆角矩形外侧绘制柔和投影。
    /// </summary>
    public void DrawShadow(Rect rect, CornerRadius cornerRadius, BoxShadow shadow)
    {
        if (!shadow.IsVisible || rect.Width <= 0 || rect.Height <= 0)
            return;

        var shadowRect = shadow.Spread is 0
            ? rect
            : new(
                rect.X - shadow.Spread,
                rect.Y - shadow.Spread,
                Math.Max(0, rect.Width + (shadow.Spread * 2)),
                Math.Max(0, rect.Height + (shadow.Spread * 2)));

        if (shadowRect.Width <= 0 || shadowRect.Height <= 0)
            return;

        float sigma = (float)Math.Max(0, shadow.BlurRadius);
        using var filter = SKImageFilter.CreateDropShadowOnly(
            (float)shadow.OffsetX,
            (float)shadow.OffsetY,
            sigma,
            sigma,
            shadow.Color.ToSKColor());
        using SKPaint shadowPaint = new()
        {
            IsAntialias = true,
            Style = SKPaintStyle.Fill,
            Color = shadow.Color.ToSKColor(),
            ImageFilter = filter,
        };

        if (cornerRadius.HasRadius)
        {
            using var roundRect = CreateRoundRect(shadowRect, cornerRadius);
            _canvas.DrawRoundRect(roundRect, shadowPaint);
        }
        else
        {
            _canvas.DrawRect(ToSKRect(shadowRect), shadowPaint);
        }
    }

    /// <summary>
    /// 对指定圆角矩形区域下方的既有画布内容执行背景高斯模糊（应用内亚克力 In-App Acrylic），
    /// 释放返回的作用域时自动提交模糊层并恢复画布裁剪状态。
    /// </summary>
    public StateScope PushBackdropBlur(Rect rect, CornerRadius cornerRadius, double sigma)
    {
        if (sigma <= 0 || rect.Width <= 0 || rect.Height <= 0)
            return default;

        int saveCount = _canvas.Save();
        if (cornerRadius.HasRadius)
        {
            using var roundRect = CreateRoundRect(rect, cornerRadius);
            _canvas.ClipRoundRect(roundRect, antialias: true);
        }
        else
        {
            _canvas.ClipRect(ToSKRect(rect), antialias: true);
        }

        float blur = (float)sigma;
        using var blurFilter = SKImageFilter.CreateBlur(blur, blur, SKShaderTileMode.Clamp);
        SKCanvasSaveLayerRec layerRec = new()
        {
            Backdrop = blurFilter,
        };
        _canvas.SaveLayer(layerRec);
        return new(_canvas, saveCount);
    }

    /// <summary>
    /// 使用纯色填充矩形区域。
    /// </summary>
    public void FillRectangle(Rect rect, Color color)
    {
        if (color.A is 0 || rect.Width <= 0 || rect.Height <= 0)
            return;

        _fillPaint.Shader = null;
        _fillPaint.Color = color.ToSKColor();
        _canvas.DrawRect(ToSKRect(rect), _fillPaint);
    }

    /// <summary>
    /// 使用画刷填充矩形区域。
    /// </summary>
    public void FillRectangle(Rect rect, Brush brush)
    {
        if (rect.Width <= 0 || rect.Height <= 0 || brush.Opacity <= 0)
            return;

        using var shader = brush.ApplyToPaint(_fillPaint, rect);
        _canvas.DrawRect(ToSKRect(rect), _fillPaint);
        _fillPaint.Shader = null;
    }

    /// <summary>
    /// 使用纯色填充圆角矩形区域。
    /// </summary>
    public void FillRoundedRectangle(Rect rect, CornerRadius cornerRadius, Color color)
    {
        if (color.A is 0 || rect.Width <= 0 || rect.Height <= 0)
            return;

        if (!cornerRadius.HasRadius)
        {
            FillRectangle(rect, color);
            return;
        }

        _fillPaint.Shader = null;
        _fillPaint.Color = color.ToSKColor();
        using var roundRect = CreateRoundRect(rect, cornerRadius);
        _canvas.DrawRoundRect(roundRect, _fillPaint);
    }

    /// <summary>
    /// 使用画刷填充圆角矩形区域。
    /// </summary>
    public void FillRoundedRectangle(Rect rect, CornerRadius cornerRadius, Brush brush)
    {
        if (rect.Width <= 0 || rect.Height <= 0 || brush.Opacity <= 0)
            return;

        if (!cornerRadius.HasRadius)
        {
            FillRectangle(rect, brush);
            return;
        }

        using var shader = brush.ApplyToPaint(_fillPaint, rect);
        using var roundRect = CreateRoundRect(rect, cornerRadius);
        _canvas.DrawRoundRect(roundRect, _fillPaint);
        _fillPaint.Shader = null;
    }

    /// <summary>
    /// 使用纯色绘制圆角矩形描边。
    /// </summary>
    public void DrawRoundedRectangle(Rect rect, CornerRadius cornerRadius, Color color, double strokeWidth)
    {
        if (color.A is 0 || strokeWidth <= 0 || rect.Width <= 0 || rect.Height <= 0)
            return;

        _strokePaint.Shader = null;
        _strokePaint.Color = color.ToSKColor();
        _strokePaint.StrokeWidth = (float)strokeWidth;
        DrawRoundedRectangleCore(rect, cornerRadius, strokeWidth);
    }

    /// <summary>
    /// 使用画刷绘制圆角矩形描边。
    /// </summary>
    public void DrawRoundedRectangle(Rect rect, CornerRadius cornerRadius, Brush brush, double strokeWidth)
    {
        if (strokeWidth <= 0 || rect.Width <= 0 || rect.Height <= 0 || brush.Opacity <= 0)
            return;

        using var shader = brush.ApplyToPaint(_strokePaint, rect);
        _strokePaint.StrokeWidth = (float)strokeWidth;
        DrawRoundedRectangleCore(rect, cornerRadius, strokeWidth);
        _strokePaint.Shader = null;
    }

    /// <summary>
    /// 使用画刷填充椭圆区域。
    /// </summary>
    public void FillEllipse(Rect rect, Brush brush)
    {
        if (rect.Width <= 0 || rect.Height <= 0 || brush.Opacity <= 0)
            return;

        using var shader = brush.ApplyToPaint(_fillPaint, rect);
        _canvas.DrawOval(ToSKRect(rect), _fillPaint);
        _fillPaint.Shader = null;
    }

    /// <summary>
    /// 使用画刷绘制椭圆描边。
    /// </summary>
    public void DrawEllipse(Rect rect, Brush brush, double strokeWidth)
    {
        if (strokeWidth <= 0 || rect.Width <= 0 || rect.Height <= 0 || brush.Opacity <= 0)
            return;

        double inset = strokeWidth * 0.5;
        Rect strokeRect = new(
            rect.X + inset,
            rect.Y + inset,
            Math.Max(0, rect.Width - strokeWidth),
            Math.Max(0, rect.Height - strokeWidth));

        using var shader = brush.ApplyToPaint(_strokePaint, rect);
        _strokePaint.StrokeWidth = (float)strokeWidth;
        _canvas.DrawOval(ToSKRect(strokeRect), _strokePaint);
        _strokePaint.Shader = null;
    }

    /// <summary>
    /// 使用画刷绘制两点之间的线段。
    /// </summary>
    public void DrawLine(Point start, Point end, Brush brush, double strokeWidth)
    {
        if (strokeWidth <= 0 || brush.Opacity <= 0)
            return;

        double minX = Math.Min(start.X, end.X);
        double minY = Math.Min(start.Y, end.Y);
        Rect bounds = new(
            minX,
            minY,
            Math.Max(1, Math.Abs(end.X - start.X)),
            Math.Max(1, Math.Abs(end.Y - start.Y)));

        using var shader = brush.ApplyToPaint(_strokePaint, bounds);
        _strokePaint.StrokeWidth = (float)strokeWidth;
        _canvas.DrawLine((float)start.X, (float)start.Y, (float)end.X, (float)end.Y, _strokePaint);
        _strokePaint.Shader = null;
    }

    /// <summary>
    /// 绘制弹出层指向目标的三角尖角（填充主体并仅沿两侧斜边描边，使底边无缝衔接浮层主体）。
    /// </summary>
    public void DrawCalloutArrow(
        Point tip,
        Point baseStart,
        Point baseEnd,
        Color fill,
        Color? borderBrush,
        double borderThickness)
    {
        if (fill.A > 0)
        {
            using SKPathBuilder fillBuilder = new();
            fillBuilder.MoveTo((float)baseStart.X, (float)baseStart.Y);
            fillBuilder.LineTo((float)tip.X, (float)tip.Y);
            fillBuilder.LineTo((float)baseEnd.X, (float)baseEnd.Y);
            fillBuilder.Close();
            using var fillPath = fillBuilder.Detach();

            _fillPaint.Shader = null;
            _fillPaint.Color = fill.ToSKColor();
            _canvas.DrawPath(fillPath, _fillPaint);
        }

        if (borderBrush is { A: > 0 } strokeColor && borderThickness > 0)
        {
            using SKPathBuilder strokeBuilder = new();
            strokeBuilder.MoveTo((float)baseStart.X, (float)baseStart.Y);
            strokeBuilder.LineTo((float)tip.X, (float)tip.Y);
            strokeBuilder.LineTo((float)baseEnd.X, (float)baseEnd.Y);
            using var strokePath = strokeBuilder.Detach();

            _strokePaint.Shader = null;
            _strokePaint.Color = strokeColor.ToSKColor();
            _strokePaint.StrokeWidth = (float)borderThickness;
            _strokePaint.StrokeJoin = SKStrokeJoin.Round;
            _canvas.DrawPath(strokePath, _strokePaint);
        }
    }

    /// <summary>
    /// 绘制矢量路径几何图形（可选填充与描边）。
    /// </summary>
    public void DrawGeometry(
        PathGeometry geometry,
        Brush? fill,
        Brush? stroke,
        double strokeWidth,
        Rect paintBounds)
    {
        var path = geometry.GetSkiaPath();
        if (path is null)
            return;

        if (fill is not null && fill.Opacity > 0)
        {
            using var fillShader = fill.ApplyToPaint(_fillPaint, paintBounds);
            _canvas.DrawPath(path, _fillPaint);
            _fillPaint.Shader = null;
        }

        if (stroke is not null && strokeWidth > 0 && stroke.Opacity > 0)
        {
            using var strokeShader = stroke.ApplyToPaint(_strokePaint, paintBounds);
            _strokePaint.StrokeWidth = (float)strokeWidth;
            _canvas.DrawPath(path, _strokePaint);
            _strokePaint.Shader = null;
        }
    }

    /// <summary>
    /// 将图像源的指定源区域绘制到目标逻辑矩形区域中。
    /// </summary>
    public void DrawImage(ImageSource source, Rect sourceRect, Rect destRect, double opacity = 1.0)
    {
        if (opacity <= 0 || destRect.Width <= 0 || destRect.Height <= 0 || sourceRect.Width <= 0 || sourceRect.Height <= 0)
            return;

        var image = source.GetSkiaImage();
        if (image is null)
            return;

        byte alpha = (byte)Math.Round(Math.Clamp(opacity, 0, 1) * 255);
        _imagePaint.Color = new(255, 255, 255, alpha);
        SKSamplingOptions sampling = new(SKFilterMode.Linear, SKMipmapMode.Linear);
        _canvas.DrawImage(image, ToSKRect(sourceRect), ToSKRect(destRect), sampling, _imagePaint);
    }

    /// <summary>
    /// 在指定位置绘制预先塑形完成的文本块。
    /// </summary>
    internal void DrawTextBlob(SKTextBlob blob, double x, double y, Color color)
    {
        if (color.A is 0)
            return;

        _fillPaint.Shader = null;
        _fillPaint.Color = color.ToSKColor();
        _canvas.DrawText(blob, (float)x, (float)y, _fillPaint);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        _fillPaint.Dispose();
        _strokePaint.Dispose();
        _imagePaint.Dispose();
    }

    private void DrawRoundedRectangleCore(Rect rect, CornerRadius cornerRadius, double strokeWidth)
    {
        double inset = strokeWidth * 0.5;
        Rect strokeRect = new(
            rect.X + inset,
            rect.Y + inset,
            Math.Max(0, rect.Width - strokeWidth),
            Math.Max(0, rect.Height - strokeWidth));

        if (!cornerRadius.HasRadius)
        {
            _canvas.DrawRect(ToSKRect(strokeRect), _strokePaint);
            return;
        }

        CornerRadius innerRadius = new(
            Math.Max(0, cornerRadius.TopLeft - inset),
            Math.Max(0, cornerRadius.TopRight - inset),
            Math.Max(0, cornerRadius.BottomRight - inset),
            Math.Max(0, cornerRadius.BottomLeft - inset));
        using var roundRect = CreateRoundRect(strokeRect, innerRadius);
        _canvas.DrawRoundRect(roundRect, _strokePaint);
    }

    private static SKRect ToSKRect(Rect rect)
        => new((float)rect.X, (float)rect.Y, (float)rect.Right, (float)rect.Bottom);

    private static SKRoundRect CreateRoundRect(Rect rect, CornerRadius cornerRadius)
    {
        SKRoundRect roundRect = new();
        roundRect.SetRectRadii(
            ToSKRect(rect),
            [
                new((float)cornerRadius.TopLeft, (float)cornerRadius.TopLeft),
                new((float)cornerRadius.TopRight, (float)cornerRadius.TopRight),
                new((float)cornerRadius.BottomRight, (float)cornerRadius.BottomRight),
                new((float)cornerRadius.BottomLeft, (float)cornerRadius.BottomLeft),
            ]);
        return roundRect;
    }

    /// <summary>
    /// 表示画布状态作用域，在释放时自动恢复到进入前的保存点。
    /// </summary>
    public readonly struct StateScope : IDisposable
    {
        private readonly SKCanvas? _canvas;
        private readonly int _saveCount;

        internal StateScope(SKCanvas canvas, int saveCount)
        {
            _canvas = canvas;
            _saveCount = saveCount;
        }

        /// <inheritdoc />
        public void Dispose() => _canvas?.RestoreToCount(_saveCount);
    }
}