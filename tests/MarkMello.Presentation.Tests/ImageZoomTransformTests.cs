using Avalonia;
using MarkMello.Presentation.Views.ImageZoom;

namespace MarkMello.Presentation.Tests;

public sealed class ImageZoomTransformTests
{
    private static readonly Size Viewport = new(1064, 664);

    [Theory]
    [InlineData(4000, 1000, 0.25)]
    [InlineData(1000, 600, 1)]
    [InlineData(16, 16, 2)]
    public void FitShowsTheWholeImageCentred(double width, double height, double expectedScale)
    {
        var image = new Size(width, height);
        var transform = ImageZoomTransform.Fit(image, Viewport);

        Assert.Equal(expectedScale, transform.Scale, 3);
        Assert.Equal(new Rect(Viewport).Center, transform.GetImageRect(image).Center);
    }

    [Fact]
    public void ZoomKeepsThePointUnderTheCursor()
    {
        var image = new Size(4000, 2400);
        var anchor = new Point(300, 200);
        var before = ImageZoomTransform.Fit(image, Viewport);
        var after = before.ZoomTo(1, anchor, image, Viewport);

        var expected = (anchor - before.Offset) / before.Scale;
        var actual = (anchor - after.Offset) / after.Scale;
        Assert.Equal(expected.X, actual.X, 3);
        Assert.Equal(expected.Y, actual.Y, 3);
    }

    [Fact]
    public void PanStopsAtTheImageEdge()
    {
        var image = new Size(4000, 2400);
        var transform = ImageZoomTransform.Fit(image, Viewport)
            .ZoomTo(1, default, image, Viewport)
            .Pan(new Vector(5000, -9000), image, Viewport);

        Assert.Equal(new Point(0, Viewport.Height - image.Height), transform.Offset);
    }

    [Theory]
    [InlineData(4000, 1000, 1)]
    [InlineData(1000, 600, 2)]
    public void DoubleClickTogglesBetweenFitAndActualSize(double width, double height, double expectedScale)
    {
        var image = new Size(width, height);
        var fit = ImageZoomTransform.Fit(image, Viewport);
        var enlarged = fit.ToggleActualSize(new Point(500, 300), image, Viewport);

        Assert.Equal(expectedScale, enlarged.Scale, 3);
        Assert.Equal(fit, enlarged.ToggleActualSize(new Point(10, 10), image, Viewport));
    }
}
