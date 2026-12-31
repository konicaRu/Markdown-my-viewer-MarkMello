using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using MarkMello.Presentation.ViewModels;
using MarkMello.Presentation.Views.ImageZoom;

namespace MarkMello.Presentation.Views;

public partial class MainWindow
{
    private ImageZoomOverlay? _imageZoom;
    private InputElement? _imageZoomSource;

    // Создаётся при первом увеличении, чтобы не удлинять запуск.
    private async void OnImageZoomRequested(object? sender, ImageZoomRequestedEventArgs e)
    {
        e.Handled = true;
        _imageZoomSource = e.Source as InputElement;
        await EnsureImageZoomOverlay().OpenAsync(e).ConfigureAwait(true);
    }

    private ImageZoomOverlay EnsureImageZoomOverlay()
    {
        if (_imageZoom is not null)
        {
            return _imageZoom;
        }

        var layout = this.FindControl<Grid>("SidebarLayout")
            ?? throw new InvalidOperationException("SidebarLayout is missing from MainWindow.");

        // Заголовок окна остаётся снаружи: окно по-прежнему можно двигать и закрыть.
        _imageZoom = new ImageZoomOverlay { ZIndex = 5 };
        Grid.SetColumnSpan(_imageZoom, layout.ColumnDefinitions.Count);
        _imageZoom.Closed += (_, _) => _imageZoomSource?.Focus(NavigationMethod.Pointer);
        layout.Children.Add(_imageZoom);
        return _imageZoom;
    }

    // Кнопки заголовка открывают меню и панели под затемнением.
    private void CloseImageZoomOnOutsidePress(Visual source)
    {
        if (_imageZoom is { IsVisible: true } && source.FindAncestorOfType<Button>(includeSelf: true) is not null)
        {
            _imageZoom.Close();
        }
    }

    // Сменился документ либо появился диалог или меню: они не должны оказаться под картинкой.
    private void CloseImageZoomOnShellChange(string? propertyName)
    {
        if (propertyName is nameof(ShellViewModel.State)
            or nameof(ShellViewModel.ActiveDocumentContent)
            or nameof(ShellViewModel.RenderedDocument)
            or nameof(ShellViewModel.IsEditMode)
            or nameof(ShellViewModel.IsFindBarOpen)
            or nameof(ShellViewModel.IsDirtyPromptOpen)
            or nameof(ShellViewModel.IsCloseConfirmOpen)
            or nameof(ShellViewModel.DeletePromptContent)
            or nameof(ShellViewModel.HasOpenOverlay))
        {
            _imageZoom?.Close();
        }
    }
}
