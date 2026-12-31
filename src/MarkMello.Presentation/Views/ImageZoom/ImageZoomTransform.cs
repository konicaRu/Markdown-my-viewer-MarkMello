using Avalonia;

namespace MarkMello.Presentation.Views.ImageZoom;

/// <summary>Масштаб и положение картинки в окне просмотра. Чистая геометрия без UI.</summary>
internal readonly record struct ImageZoomTransform(double Scale, Point Offset)
{
    private const double FitMargin = 32;

    // Картинка меньше окна тоже увеличивается, но не до заметного размытия.
    private const double MaxFitScale = 2;
    private const double MaxScale = 8;
    private const double ScaleTolerance = 0.001;

    public static ImageZoomTransform Fit(Size image, Size viewport)
    {
        var scale = GetFitScale(image, viewport);
        return new ImageZoomTransform(scale, ClampOffset(default, scale, image, viewport));
    }

    public Rect GetImageRect(Size image)
        => new(Offset, image * Scale);

    public bool IsFit(Size image, Size viewport)
        => Math.Abs(Scale - GetFitScale(image, viewport)) < ScaleTolerance;

    public bool CanPan(Size image, Size viewport)
        => image.Width * Scale > viewport.Width + 0.5 || image.Height * Scale > viewport.Height + 0.5;

    /// <summary>Меняет масштаб так, чтобы точка под курсором осталась на месте.</summary>
    public ImageZoomTransform ZoomTo(double scale, Point anchor, Size image, Size viewport)
    {
        var next = Math.Clamp(scale, Math.Min(1, GetFitScale(image, viewport)), MaxScale);
        var offset = anchor - ((anchor - Offset) * (next / Scale));
        return new ImageZoomTransform(next, ClampOffset(offset, next, image, viewport));
    }

    public ImageZoomTransform Pan(Vector delta, Size image, Size viewport)
        => this with { Offset = ClampOffset(Offset + delta, Scale, image, viewport) };

    /// <summary>Переключает «вписать / 100%»; если это одно и то же, увеличивает вдвое.</summary>
    public ImageZoomTransform ToggleActualSize(Point anchor, Size image, Size viewport)
    {
        if (!IsFit(image, viewport))
        {
            return Fit(image, viewport);
        }

        return ZoomTo(Math.Abs(Scale - 1) < ScaleTolerance ? 2 : 1, anchor, image, viewport);
    }

    private static double GetFitScale(Size image, Size viewport)
    {
        var width = Math.Max(1, viewport.Width - (FitMargin * 2));
        var height = Math.Max(1, viewport.Height - (FitMargin * 2));
        return Math.Min(
            MaxFitScale,
            Math.Min(width / Math.Max(1, image.Width), height / Math.Max(1, image.Height)));
    }

    private static Point ClampOffset(Point offset, double scale, Size image, Size viewport)
        => new(
            ClampAxis(offset.X, image.Width * scale, viewport.Width),
            ClampAxis(offset.Y, image.Height * scale, viewport.Height));

    private static double ClampAxis(double offset, double content, double viewport)
        => content <= viewport
            ? (viewport - content) / 2
            : Math.Clamp(offset, viewport - content, 0);
}
