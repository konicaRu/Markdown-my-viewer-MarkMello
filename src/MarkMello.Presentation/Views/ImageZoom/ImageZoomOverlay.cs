using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.Input;
using MarkMello.Presentation.Views.Markdown;

namespace MarkMello.Presentation.Views.ImageZoom;

/// <summary>
/// Просмотр картинки поверх окна: колесо меняет масштаб, перетаскивание двигает,
/// двойной клик переключает «вписать / 100%», Esc и клик по фону закрывают.
/// Владеет собственной копией картинки.
/// </summary>
internal sealed partial class ImageZoomOverlay : Control
{
    private static readonly IBrush ScrimBrush = new SolidColorBrush(Color.FromArgb(0xCC, 0, 0, 0)).ToImmutable();

    private CancellationTokenSource? _loadCts;
    private IImage? _image;
    private Stream? _backingStream;
    private ImageZoomTransform _transform;

    public ImageZoomOverlay()
    {
        Focusable = true;
        IsVisible = false;
        ClipToBounds = true;

        // Именно привязка, а не OnKeyDown: Esc занят привязкой главного окна, а она срабатывает раньше события.
        KeyBindings.Add(new KeyBinding
        {
            Gesture = new KeyGesture(Key.Escape),
            Command = new RelayCommand(Close)
        });
        RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.HighQuality);
    }

    public event EventHandler? Closed;

    internal IImage? Image => _image;

    internal ImageZoomTransform Transform => _transform;

    public async Task OpenAsync(ImageZoomRequestedEventArgs request)
    {
        ArgumentNullException.ThrowIfNull(request);

        ReleaseImage();
        ResetPointer();
        _sawFirstClick = false;
        var cts = new CancellationTokenSource();
        _loadCts = cts;
        IsVisible = true;
        Focus(NavigationMethod.Pointer);

        (IImage Image, Stream BackingStream)? loaded = null;
        try
        {
            loaded = await MarkdownImageLoader
                .TryLoadAsync(request.Resolver, request.Url, request.BaseDirectory, cts.Token)
                .ConfigureAwait(true);
        }
        catch (Exception exception) when (exception is OperationCanceledException or IOException or HttpRequestException)
        {
            // Ниже: без картинки просмотр просто закрывается.
        }

        if (!ReferenceEquals(_loadCts, cts))
        {
            // Пока картинка читалась, просмотр закрыли или открыли другую.
            MarkdownImageLoader.DisposeLoadedImage(loaded?.Image, loaded?.BackingStream);
            return;
        }

        if (loaded is not { } result)
        {
            Close();
            return;
        }

        _image = result.Image;
        _backingStream = result.BackingStream;
        SetTransform(ImageZoomTransform.Fit(_image.Size, Bounds.Size));
    }

    public void Close()
    {
        if (!IsVisible)
        {
            return;
        }

        IsVisible = false;
        ReleaseImage();
        ResetPointer();
        Closed?.Invoke(this, EventArgs.Empty);
    }

    public override void Render(DrawingContext context)
    {
        context.FillRectangle(ScrimBrush, new Rect(Bounds.Size));
        if (_image is null)
        {
            return;
        }

        var rect = _transform.GetImageRect(_image.Size);

        // Прозрачные картинки (обычно схемы с тёмным текстом) читаются на фоне документа, а не на затемнении.
        if (this.TryFindResource("MmBackgroundBrush", ActualThemeVariant, out var value) && value is IBrush background)
        {
            context.FillRectangle(background, rect);
        }

        context.DrawImage(_image, new Rect(_image.Size), rect);
    }

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        if (_image is null)
        {
            return;
        }

        SetTransform(_transform.IsFit(_image.Size, e.PreviousSize)
            ? ImageZoomTransform.Fit(_image.Size, e.NewSize)
            : _transform.Pan(default, _image.Size, e.NewSize));
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        Close();
    }

    private void SetTransform(ImageZoomTransform transform)
    {
        _transform = transform;
        InvalidateVisual();
    }

    private void ReleaseImage()
    {
        _loadCts?.Cancel();
        _loadCts?.Dispose();
        _loadCts = null;
        MarkdownImageLoader.DisposeLoadedImage(_image, _backingStream);
        _image = null;
        _backingStream = null;
        Cursor = null;
        InvalidateVisual();
    }
}
