using System.Text;
using Portfolio.UI.Services.Images;

namespace Portfolio.UI.Tests.Services;

public class CollectibleImageRulesTests
{
    public static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46];
    public static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00];
    public static readonly byte[] WebP = [.. "RIFF"u8, 0x24, 0x00, 0x00, 0x00, .. "WEBPVP8 "u8];

    [Theory]
    [InlineData("image/jpeg")]
    [InlineData("image/png")]
    [InlineData("image/webp")]
    [InlineData("IMAGE/JPEG")]
    public void AcceptsPhotos_UpToTheSizeLimit(string contentType)
    {
        Assert.Null(CollectibleImageRules.CheckFile(contentType, CollectibleImageRules.MaxBytes));
    }

    [Theory]
    [InlineData("image/gif")]
    [InlineData("image/heic")]
    [InlineData("image/svg+xml")]
    [InlineData("text/html")]
    [InlineData("")]
    public void RejectsOtherTypes(string contentType)
    {
        Assert.Equal("Only JPEG, PNG and WebP photos can be uploaded.", CollectibleImageRules.CheckFile(contentType, 100));
    }

    [Fact]
    public void RejectsEmptyFiles()
    {
        Assert.Equal("The file is empty.", CollectibleImageRules.CheckFile("image/jpeg", 0));
    }

    [Fact]
    public void RejectsFilesOverTheLimit()
    {
        Assert.Equal("The photo is larger than 10 MB.", CollectibleImageRules.CheckFile("image/jpeg", CollectibleImageRules.MaxBytes + 1));
    }

    [Theory]
    [InlineData("image/jpeg", ".jpg")]
    [InlineData("image/png", ".png")]
    [InlineData("image/webp", ".webp")]
    public void ExtensionFor_MatchesTheType(string contentType, string extension)
    {
        Assert.Equal(extension, CollectibleImageRules.ExtensionFor(contentType));
    }

    [Fact]
    public void ContentMatches_RecognisesEachType()
    {
        Assert.True(CollectibleImageRules.ContentMatches(Jpeg, "image/jpeg"));
        Assert.True(CollectibleImageRules.ContentMatches(Png, "image/png"));
        Assert.True(CollectibleImageRules.ContentMatches(WebP, "image/webp"));
    }

    [Fact]
    public void ContentMatches_RejectsMislabelledOrTruncatedFiles()
    {
        Assert.False(CollectibleImageRules.ContentMatches(Png, "image/jpeg"));
        Assert.False(CollectibleImageRules.ContentMatches(Jpeg, "image/png"));
        Assert.False(CollectibleImageRules.ContentMatches(Encoding.ASCII.GetBytes("<html><script>"), "image/jpeg"));
        Assert.False(CollectibleImageRules.ContentMatches(Jpeg[..2], "image/jpeg"));
        Assert.False(CollectibleImageRules.ContentMatches(WebP[..8], "image/webp"));
        Assert.False(CollectibleImageRules.ContentMatches(Jpeg, "image/gif"));
    }
}
