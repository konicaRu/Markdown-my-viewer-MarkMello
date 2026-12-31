using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using Avalonia.VisualTree;
using MarkMello.Application.Abstractions;
using MarkMello.Domain;
using MarkMello.Presentation.Views;
using MarkMello.Presentation.Views.ImageZoom;
using MarkMello.Presentation.Views.Markdown;

namespace MarkMello.Presentation.Tests;

/// <summary>Клик по картинке документа открывает просмотр во всех трёх способах её вывода.</summary>
[Collection(AvaloniaHeadlessTestGroup.Name)]
public sealed class ImageZoomInteractionTests(AvaloniaHeadlessFixture fixture)
{
    private const string ImageUrl = "picture.svg";
    private static readonly MarkdownImageInline Image = new(ImageUrl, "alt", null);

    public static TheoryData<string> Layouts => ["block", "flow", "inline"];

    [Theory]
    [MemberData(nameof(Layouts))]
    public Task ClickOnAnImageRequestsZoom(string layout)
        => RunWithDocumentAsync(CreateBlock(layout), (window, view, requests) =>
        {
            Click(window, FindImagePoint(window, view));
            Assert.Equal([ImageUrl], requests);
        });

    [Fact]
    public Task DraggingOverAnImageDoesNotRequestZoom()
        => RunWithDocumentAsync(CreateBlock("flow"), (window, view, requests) =>
        {
            var point = FindImagePoint(window, view);
            window.MouseDown(point, MouseButton.Left);
            window.MouseMove(point + new Vector(30, 0), RawInputModifiers.LeftMouseButton);
            window.MouseUp(point + new Vector(30, 0), MouseButton.Left);
            Assert.Empty(requests);
        });

    [Fact]
    public Task ClickBesideAnImageOrOnALinkedImageDoesNotRequestZoom()
        => RunWithDocumentAsync(
            new MarkdownParagraphBlock([new MarkdownLinkInline([Image], "#missing", null)]),
            (window, view, requests) =>
            {
                var fragment = view.GetVisualDescendants().OfType<MarkdownImageFlowFragment>().Single();
                Click(window, FindImagePoint(window, view));
                Click(window, fragment.TranslatePoint(new Point(2, 2), window)!.Value);
                Assert.Empty(requests);
            });

    [Fact]
    public Task ViewerClosesByEscapeBackgroundAndDocumentChange()
        => fixture.RunAsync(async () =>
        {
            var shell = await ShellViewModelTests.CreateOutlineTestShellAsync(withHeadings: true, outlineVisible: false);
            var window = new MainWindow(
                shell, StartupSmokeTestOptions.Disabled, new InMemorySettingsStore(), new RecordingStartupMetrics());
            window.Show();
            try
            {
                Dispatcher.UIThread.RunJobs();

                var overlay = await OpenAsync(window);
                Assert.True(overlay.IsFocused);
                window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
                Assert.False(overlay.IsVisible);

                await OpenAsync(window);
                var fitScale = overlay.Transform.Scale;
                var centre = overlay.TranslatePoint(new Rect(overlay.Bounds.Size).Center, window)!.Value;
                window.MouseWheel(centre, new Vector(0, 1));
                Assert.True(overlay.Transform.Scale > fitScale);
                Click(window, centre);
                Assert.True(overlay.IsVisible);
                Click(window, overlay.TranslatePoint(new Point(5, 5), window)!.Value);
                Assert.False(overlay.IsVisible);

                await OpenAsync(window);
                shell.RenderedDocument = new RenderedMarkdownDocument([]);
                Assert.False(overlay.IsVisible);
                Assert.Null(overlay.Image);
            }
            finally
            {
                window.Close();
            }
        });

    private static async Task<ImageZoomOverlay> OpenAsync(MainWindow window)
    {
        window.RaiseEvent(new ImageZoomRequestedEventArgs(
            MarkdownDocumentView.ImageZoomRequestedEvent, new SvgResolver(), ImageUrl, null));
        var overlay = window.GetVisualDescendants().OfType<ImageZoomOverlay>().Single();
        await WaitAsync(window, () => overlay.Image is not null);
        return overlay;
    }

    private Task RunWithDocumentAsync(
        MarkdownBlock block,
        Action<Window, MarkdownDocumentView, List<string>> body)
        => fixture.RunAsync(async () =>
        {
            var theme = new FluentTheme();
            Avalonia.Application.Current!.Styles.Add(theme);
            var view = new MarkdownDocumentView
            {
                ImageSourceResolver = new SvgResolver(),
                Document = new RenderedMarkdownDocument([block]),
                ReadingPreferences = ReadingPreferences.Default
            };
            var requests = new List<string>();
            view.AddHandler(MarkdownDocumentView.ImageZoomRequestedEvent, (_, e) => requests.Add(e.Url));
            var window = new Window { Width = 600, Height = 400, Content = view };
            window.Show();
            try
            {
                await WaitAsync(window, () => TryFindImagePoint(window, view) is not null);
                body(window, view, requests);
            }
            finally
            {
                window.Close();
                Avalonia.Application.Current!.Styles.Remove(theme);
            }
        });

    private static MarkdownBlock CreateBlock(string layout) => layout switch
    {
        "block" => new MarkdownImageBlock(ImageUrl, "alt", null),
        "flow" => new MarkdownParagraphBlock([Image]),
        _ => new MarkdownParagraphBlock([new MarkdownTextInline("Text "), Image, new MarkdownTextInline(" more")])
    };

    private static Point FindImagePoint(Window window, MarkdownDocumentView view)
        => TryFindImagePoint(window, view) ?? throw new InvalidOperationException("The image is not on screen.");

    private static Point? TryFindImagePoint(Window window, MarkdownDocumentView view)
    {
        foreach (var control in view.GetVisualDescendants().OfType<Control>())
        {
            Func<Point, bool>? isImage = control switch
            {
                MarkdownImageView image => image.IsImageAt,
                MarkdownDocumentSelectionFragmentBase fragment => point => fragment.GetImageUrlAt(point) is not null,
                _ => null
            };
            for (var x = 4d; isImage is not null && x < control.Bounds.Width; x += 4)
            {
                var point = new Point(x, control.Bounds.Height / 3);
                if (isImage(point))
                {
                    return control.TranslatePoint(point + new Vector(6, 0), window);
                }
            }
        }

        return null;
    }

    private static void Click(Window window, Point point)
    {
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
    }

    private static async Task WaitAsync(Window window, Func<bool> condition)
    {
        for (var attempt = 0; attempt < 200 && !condition(); attempt++)
        {
            await Task.Delay(10);
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
        }

        Assert.True(condition());
    }

    private sealed class SvgResolver : IImageSourceResolver
    {
        private const string Svg =
            "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"200\" height=\"100\" viewBox=\"0 0 200 100\">"
            + "<rect width=\"200\" height=\"100\" fill=\"#336699\"/></svg>";

        public Task<Stream?> TryOpenAsync(string url, string? baseDirectory, CancellationToken cancellationToken)
            => Task.FromResult<Stream?>(new MemoryStream(Encoding.UTF8.GetBytes(Svg)));
    }
}
