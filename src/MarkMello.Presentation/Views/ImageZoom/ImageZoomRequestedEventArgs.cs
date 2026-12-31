using Avalonia.Interactivity;
using MarkMello.Application.Abstractions;

namespace MarkMello.Presentation.Views.ImageZoom;

/// <summary>
/// Просьба открыть картинку документа крупно. Передаётся адрес, а не загруженная картинка:
/// та принадлежит блоку документа и освобождается вместе с ним при перестроении.
/// </summary>
internal sealed class ImageZoomRequestedEventArgs(
    RoutedEvent routedEvent,
    IImageSourceResolver resolver,
    string url,
    string? baseDirectory) : RoutedEventArgs(routedEvent)
{
    public IImageSourceResolver Resolver { get; } = resolver;

    public string Url { get; } = url;

    public string? BaseDirectory { get; } = baseDirectory;
}
