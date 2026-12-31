using Avalonia;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using MarkMello.Presentation.Views.ImageZoom;
using MarkMello.Presentation.Views.Markdown;

namespace MarkMello.Presentation.Views;

public sealed partial class MarkdownDocumentView
{
    /// <summary>Всплывает до окна: и просмотр, и предпросмотр редактора показывают картинку в нём.</summary>
    internal static readonly RoutedEvent<ImageZoomRequestedEventArgs> ImageZoomRequestedEvent =
        RoutedEvent.Register<MarkdownDocumentView, ImageZoomRequestedEventArgs>(
            "ImageZoomRequested",
            RoutingStrategies.Bubble);

    private string? _pressedImageUrl;

    /// <summary>
    /// Картинка точно под курсором. Ссылка на картинке важнее увеличения.
    /// Обычный поиск фрагмента не подходит: он берёт ближайший, даже если клик мимо него.
    /// </summary>
    private string? ResolveZoomableImageUrl(PointerEventArgs e)
    {
        var position = e.GetPosition(this);
        foreach (var visual in this.GetVisualsAt(position))
        {
            if (visual.FindAncestorOfType<MarkdownImageView>(includeSelf: true) is { } imageView)
            {
                return imageView.IsImageAt(e.GetPosition(imageView)) ? imageView.Url : null;
            }

            if (visual is MarkdownDocumentSelectionFragmentBase fragment)
            {
                var localPoint = e.GetPosition(fragment);
                return fragment.TryGetLinkAt(localPoint, out _) ? null : fragment.GetImageUrlAt(localPoint);
            }
        }

        return null;
    }

    private void RequestImageZoom(PointerReleasedEventArgs e, string? pressedUrl)
    {
        if (pressedUrl is null
            || ImageSourceResolver is not { } resolver
            || Point.Distance(e.GetPosition(this), _pointerPressOrigin) >= DragSelectionThreshold)
        {
            return;
        }

        RaiseEvent(new ImageZoomRequestedEventArgs(
            ImageZoomRequestedEvent,
            resolver,
            pressedUrl,
            Document?.BaseDirectory));
    }
}
