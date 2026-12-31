using Avalonia;
using Avalonia.Input;

namespace MarkMello.Presentation.Views.ImageZoom;

internal sealed partial class ImageZoomOverlay
{
    private const double WheelZoomFactor = 1.2;
    private const double DragThreshold = 4;

    private static readonly Cursor PanCursor = new(StandardCursorType.SizeAll);

    private Point? _pressOrigin;
    private Point _lastPosition;
    private bool _isDragging;
    private bool _sawFirstClick;

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        // Tab не должен уводить фокус в документ под затемнением.
        e.Handled |= e.Key == Key.Tab;
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        e.Handled = true;
        if (_image is not null)
        {
            SetTransform(_transform.ZoomTo(
                _transform.Scale * Math.Pow(WheelZoomFactor, e.Delta.Y),
                e.GetPosition(this),
                _image.Size,
                Bounds.Size));
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        e.Handled = true;
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            return;
        }

        if (e.ClickCount == 1)
        {
            _sawFirstClick = true;
        }
        else if (!_sawFirstClick)
        {
            // Второй клик двойного щелчка, первым из которых картинку открыли.
            return;
        }

        var position = e.GetPosition(this);
        if (e.ClickCount == 2 && _image is not null && IsOverImage(position))
        {
            SetTransform(_transform.ToggleActualSize(position, _image.Size, Bounds.Size));
            return;
        }

        _pressOrigin = position;
        _lastPosition = position;
        _isDragging = false;
        e.Pointer.Capture(this);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        var position = e.GetPosition(this);
        if (_pressOrigin is not { } origin)
        {
            UpdateCursor(position);
            return;
        }

        _isDragging |= Point.Distance(position, origin) >= DragThreshold;
        if (_isDragging && _image is not null)
        {
            SetTransform(_transform.Pan(position - _lastPosition, _image.Size, Bounds.Size));
            _lastPosition = position;
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        e.Handled = true;
        if (_pressOrigin is not { } origin)
        {
            return;
        }

        var closes = !_isDragging && !IsOverImage(origin);
        ResetPointer();
        e.Pointer.Capture(null);
        if (closes)
        {
            Close();
        }
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        ResetPointer();
    }

    private bool IsOverImage(Point position)
        => _image is not null && _transform.GetImageRect(_image.Size).Contains(position);

    private void UpdateCursor(Point position)
        => Cursor = _image is not null && _transform.CanPan(_image.Size, Bounds.Size) && IsOverImage(position)
            ? PanCursor
            : null;

    private void ResetPointer()
    {
        _pressOrigin = null;
        _isDragging = false;
    }
}
