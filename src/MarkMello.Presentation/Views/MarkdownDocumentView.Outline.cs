using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;

namespace MarkMello.Presentation.Views;

public sealed partial class MarkdownDocumentView
{
    internal bool TryScrollToHeadingSourceLine(int sourceLine)
    {
        foreach (var (block, control) in _headingAnchorRegistrations)
        {
            if (block.SourceSpan?.StartLine == sourceLine)
            {
                return TryScrollTargetIntoView(control);
            }
        }

        return false;
    }

    internal int? GetCurrentHeadingSourceLine()
    {
        var scrollViewer = this.FindAncestorOfType<ScrollViewer>();
        if (scrollViewer is null)
        {
            return null;
        }

        int? current = null;
        foreach (var (block, control) in _headingAnchorRegistrations)
        {
            if (block.SourceSpan is not { } span
                || control.TranslatePoint(new Point(0, 0), scrollViewer) is not { } point)
            {
                continue;
            }

            // Видимый заголовок в зоне чтения важнее уже ушедшего за экран.
            // Нижняя часть окна не переключает длинный раздел преждевременно.
            if (point.Y > scrollViewer.Viewport.Height / 3)
            {
                break;
            }

            if (point.Y + control.Bounds.Height > 0)
            {
                return span.StartLine;
            }

            current = span.StartLine;
        }

        return current;
    }
}
