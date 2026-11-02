using Avalonia.Controls.Primitives;
using Avalonia;
using Avalonia.Styling;
using Avalonia.Headless;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using MarkMello.Domain;
using MarkMello.Presentation.Views;

namespace MarkMello.Presentation.Tests;

[Collection(AvaloniaHeadlessTestGroup.Name)]
public sealed class OutlineScrollingTests(AvaloniaHeadlessFixture fixture)
{
    [Theory]
    [InlineData(15, false)]
    [InlineData(180, false)]
    [InlineData(15, true)]
    [InlineData(180, true)]
    public Task ExpandedOutlineCanScrollToTheLastHeadingWithoutJumpingBack(int sectionSize, bool useWheel)
        => fixture.RunAsync(async () =>
        {
            var shell = await ShellViewModelTests.CreateOutlineTestShellAsync(withHeadings: true, outlineVisible: true);
            shell.RenderedDocument = new RenderedMarkdownDocument(
                Enumerable.Range(0, 180).Select(index => (MarkdownBlock)new MarkdownHeadingBlock(
                    index % sectionSize == 0 ? 1 : 2, [new MarkdownTextInline($"Heading {index}")])
                {
                    SourceSpan = new MarkdownSourceSpan(index)
                }).ToArray());
            var panel = new OutlinePanelView();
            var window = new Window { Width = 340, Height = 400, DataContext = shell, Content = panel };
            var theme = new Avalonia.Themes.Fluent.FluentTheme();
            Avalonia.Application.Current!.Styles.Add(theme);
            Assert.True(theme.TryGetResource(typeof(TreeViewItem), null, out var itemTheme));
            window.Styles.Add(new Avalonia.Styling.Style(selector => selector.OfType<TreeViewItem>())
            {
                Setters = { new Avalonia.Styling.Setter(StyledElement.ThemeProperty, itemTheme) }
            });
            window.Resources["MmUiFontSize12"] = 12d;
            window.Resources["MmUiFontSize12_5"] = 12.5d;
            window.Show();
            try
            {
                window.Measure(new Size(340, 400));
                window.Arrange(new Rect(0, 0, 340, 400));
                window.UpdateLayout();
                var tree = panel.GetVisualDescendants().OfType<TreeView>().Single();
                Assert.True(theme.TryGetResource(typeof(TreeView), null, out var treeTheme));
                tree.Theme = (Avalonia.Styling.ControlTheme)treeTheme!;
                tree.ApplyTemplate();
                window.UpdateLayout();
                var scroll = panel.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault();
                Assert.True(scroll is not null, string.Join(", ", panel.GetVisualDescendants().Select(v => v.GetType().Name)));
                Assert.True(scroll.Extent.Height > scroll.Viewport.Height);
                for (var step = 0; step < 150; step++)
                {
                    var previous = scroll.Offset.Y;
                    if (useWheel)
                    {
                        window.MouseWheel(new Point(150, 200), new Vector(0, -3));
                    }
                    else
                    {
                        scroll.Offset = new Vector(0, previous + 80);
                    }
                    window.UpdateLayout();
                    Dispatcher.UIThread.RunJobs();
                    window.UpdateLayout();
                    Assert.True(scroll.Offset.Y >= previous - 1,
                        $"Outline jumped from {previous} to {scroll.Offset.Y} at step {step}");
                }

                Assert.InRange(scroll.Extent.Height - scroll.Viewport.Height - scroll.Offset.Y, -1, 1);
                var last = panel.GetVisualDescendants().OfType<TextBlock>().Single(text => text.Text == "Heading 179");
                var position = last.TranslatePoint(default, scroll);
                Assert.NotNull(position);
                Assert.InRange(position.Value.Y, 0, scroll.Bounds.Height);
            }
            finally
            {
                window.Close();
                Avalonia.Application.Current!.Styles.Remove(theme);
            }
        });
}
