using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace MarkMello.Presentation.Views.ImageZoom;

/// <summary>
/// Курсор «лупа». Среди стандартных курсоров Avalonia его нет, поэтому рисуется один раз
/// под масштаб экрана при первом наведении на картинку.
/// </summary>
internal static class ImageZoomCursor
{
    private const int CursorSize = 32;
    private static readonly Point LensCenter = new(12, 12);
    private static readonly Dictionary<double, Cursor?> CursorsByScaling = [];

    public static Cursor? Get(Visual visual)
    {
        var scaling = TopLevel.GetTopLevel(visual)?.RenderScaling ?? 1;
        if (!CursorsByScaling.TryGetValue(scaling, out var cursor))
        {
            cursor = TryCreate(scaling);
            CursorsByScaling[scaling] = cursor;
        }

        return cursor;
    }

    private static Cursor? TryCreate(double scaling)
    {
        try
        {
            var pixels = (int)Math.Round(CursorSize * scaling);
            using var bitmap = new RenderTargetBitmap(new PixelSize(pixels, pixels), new Vector(96, 96) * scaling);
            using (var context = bitmap.CreateDrawingContext())
            {
                Draw(context);
            }

            var hotSpot = new PixelPoint((int)(LensCenter.X * scaling), (int)(LensCenter.Y * scaling));
            return new Cursor(bitmap, hotSpot);
        }
        catch (Exception exception) when (exception is InvalidOperationException or NotSupportedException or ArgumentException)
        {
            return null;
        }
    }

    private static void Draw(DrawingContext context)
    {
        // Белая обводка под тёмным контуром: лупу видно и на светлых, и на тёмных картинках.
        DrawGlass(context, Brushes.White, 5);
        DrawGlass(context, Brushes.Black, 2);
    }

    private static void DrawGlass(DrawingContext context, IBrush brush, double thickness)
    {
        var pen = new Pen(brush, thickness, lineCap: PenLineCap.Round);
        context.DrawEllipse(null, pen, LensCenter, 8, 8);
        context.DrawLine(pen, new Point(18, 18), new Point(26, 26));
        context.DrawLine(pen, new Point(8.5, 12), new Point(15.5, 12));
        context.DrawLine(pen, new Point(12, 8.5), new Point(12, 15.5));
    }
}
