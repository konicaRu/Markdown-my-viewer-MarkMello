using MarkMello.Infrastructure.Images;

namespace MarkMello.Presentation.Tests;

public sealed class DefaultImageSourceResolverTests
{
    [Fact]
    public async Task TryOpenAsyncDecodesBase64DataImageUri()
    {
        var resolver = new DefaultImageSourceResolver();

        await using var stream = await resolver.TryOpenAsync(
            "data:image/png;base64,AQIDBA==",
            baseDirectory: null,
            CancellationToken.None);

        Assert.NotNull(stream);
        using var copy = new MemoryStream();
        await stream!.CopyToAsync(copy);
        Assert.Equal([1, 2, 3, 4], copy.ToArray());
    }

    [Fact]
    public async Task TryOpenAsyncDecodesPercentEscapedBase64DataImageUri()
    {
        var resolver = new DefaultImageSourceResolver();

        await using var stream = await resolver.TryOpenAsync(
            "data:image/png;base64,%2Bw==",
            baseDirectory: null,
            CancellationToken.None);

        Assert.NotNull(stream);
        using var copy = new MemoryStream();
        await stream!.CopyToAsync(copy);
        Assert.Equal([251], copy.ToArray());
    }

    [Fact]
    public async Task TryOpenAsyncDecodesPercentEncodedRelativePath()
    {
        var root = Directory.CreateTempSubdirectory("markmello-img-");
        try
        {
            var folder = root.CreateSubdirectory("2 Сервис");
            await File.WriteAllBytesAsync(Path.Combine(folder.FullName, "a.png"), [1]);

            await using var stream = await new DefaultImageSourceResolver().TryOpenAsync(
                "2%20%D0%A1%D0%B5%D1%80%D0%B2%D0%B8%D1%81/a.png",
                root.FullName,
                CancellationToken.None);

            Assert.NotNull(stream);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task TryOpenAsyncRefusesPercentEncodedEscapeFromBaseDirectory()
    {
        var root = Directory.CreateTempSubdirectory("markmello-img-");
        try
        {
            var baseDirectory = root.CreateSubdirectory("docs");
            await File.WriteAllBytesAsync(Path.Combine(root.FullName, "outside.png"), [1]);

            await using var stream = await new DefaultImageSourceResolver().TryOpenAsync(
                "%2E%2E/outside.png",
                baseDirectory.FullName,
                CancellationToken.None);

            Assert.Null(stream);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }
}
