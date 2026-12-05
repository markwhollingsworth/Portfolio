using MetadataExtractor;
using MetadataExtractor.Formats.Exif;
using MetadataExtractor.Formats.Jpeg;
using Portfolio.UI.Services.Photos;
using Portfolio.UI.Tests.TestHelpers;
using SkiaSharp;

namespace Portfolio.UI.Tests.Services;

public class PhotoImageProcessorTests
{
    private static Task<ProcessedPhoto> Process(byte[] bytes) => PhotoImageProcessor.ProcessAsync(new MemoryStream(bytes));

    private static (int Width, int Height) SizeOf(byte[] image)
    {
        using var codec = SKCodec.Create(new SKMemoryStream(image));
        return (codec.Info.Width, codec.Info.Height);
    }

    private static SKColor PixelAt(byte[] image, float xFraction, float yFraction)
    {
        using var bitmap = SKBitmap.Decode(image);
        return bitmap.GetPixel((int)(bitmap.Width * xFraction), (int)(bitmap.Height * yFraction));
    }

    private static bool IsRed(SKColor c) => c.Red > 180 && c.Green < 80 && c.Blue < 80;

    [Fact]
    public void TestImages_CarryPhoneStyleExif()
    {
        // Checks the generated fixture itself, so the tests below really start from a photo with metadata.
        var directories = ImageMetadataReader.ReadMetadata(new MemoryStream(TestImages.Jpeg(orientation: 6)));

        Assert.Equal("2026:08:22 21:14:51", directories.OfType<ExifSubIfdDirectory>().Single().GetString(ExifDirectoryBase.TagDateTimeOriginal));
        Assert.Equal(6, directories.OfType<ExifIfd0Directory>().Single().GetInt32(ExifDirectoryBase.TagOrientation));
        Assert.NotNull(directories.OfType<GpsDirectory>().Single().GetGeoLocation());
    }

    [Fact]
    public async Task ShrinksLargePhotos_KeepingTheirShape()
    {
        var result = await Process(TestImages.Jpeg(4032, 3024));

        Assert.Equal((2400, 1800), SizeOf(result.Full));
        Assert.Equal((800, 600), SizeOf(result.Thumbnail));
        Assert.Equal((2400, 1800), (result.Width, result.Height));
    }

    [Fact]
    public async Task ShrinksPortraitPhotos_ByTheirHeight()
    {
        var result = await Process(TestImages.Jpeg(1500, 3000));

        Assert.Equal((1200, 2400), SizeOf(result.Full));
        Assert.Equal((400, 800), SizeOf(result.Thumbnail));
    }

    [Fact]
    public async Task NeverEnlargesSmallPhotos()
    {
        var result = await Process(TestImages.Jpeg(640, 480));

        Assert.Equal((640, 480), SizeOf(result.Full));
        Assert.Equal((640, 480), SizeOf(result.Thumbnail));
    }

    [Fact]
    public async Task OutputsJpeg_EvenFromPng()
    {
        var result = await Process(TestImages.Png());

        foreach (var image in new[] { result.Full, result.Thumbnail })
        {
            using var codec = SKCodec.Create(new SKMemoryStream(image));
            Assert.Equal(SKEncodedImageFormat.Jpeg, codec.EncodedFormat);
        }
    }

    [Fact]
    public async Task RemovesTheGpsPosition_AndAllOtherExif()
    {
        var result = await Process(TestImages.Jpeg(withGps: true));

        foreach (var image in new[] { result.Full, result.Thumbnail })
        {
            var directories = ImageMetadataReader.ReadMetadata(new MemoryStream(image));
            Assert.Empty(directories.OfType<GpsDirectory>());
            Assert.Empty(directories.OfType<ExifIfd0Directory>());
            Assert.Empty(directories.OfType<ExifSubIfdDirectory>());
            Assert.NotEmpty(directories.OfType<JpegDirectory>());
        }
    }

    [Theory]
    [InlineData(1, 400, 300, 0.1f, 0.1f)] // already upright: marker stays top-left
    [InlineData(3, 400, 300, 0.9f, 0.9f)] // upside down: marker ends bottom-right
    [InlineData(6, 300, 400, 0.9f, 0.1f)] // turned a quarter clockwise: marker ends top-right
    [InlineData(8, 300, 400, 0.1f, 0.9f)] // turned a quarter anticlockwise: marker ends bottom-left
    [InlineData(2, 400, 300, 0.9f, 0.1f)] // mirrored: marker ends top-right
    public async Task TurnsPhotosUpright_FromTheirOrientationTag(ushort orientation, int width, int height, float markerX, float markerY)
    {
        var result = await Process(TestImages.Jpeg(400, 300, orientation: orientation));

        Assert.Equal((width, height), SizeOf(result.Full));
        Assert.True(IsRed(PixelAt(result.Full, markerX, markerY)), $"The corner marker should be at ({markerX}, {markerY}).");
        Assert.False(IsRed(PixelAt(result.Full, 0.5f, 0.5f)));
    }

    [Fact]
    public async Task ReadsTheDateTaken()
    {
        var result = await Process(TestImages.Jpeg(dateTaken: "2026:10:28 17:44:44"));

        Assert.Equal(new DateOnly(2026, 10, 28), result.DateTaken);
    }

    [Fact]
    public async Task DateTaken_IsNull_WithoutOne()
    {
        Assert.Null((await Process(TestImages.Png())).DateTaken);
        Assert.Null((await Process(TestImages.Jpeg(dateTaken: null))).DateTaken);
    }

    [Theory]
    [InlineData("2026:08:22 21:14:51", "2026-08-22")]
    [InlineData("2026:08:22", "2026-08-22")]
    [InlineData("0000:00:00 00:00:00", null)]
    [InlineData("August 22", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void ParseExifDate_ReadsTheCameraFormat(string? raw, string? expected)
    {
        Assert.Equal(expected == null ? null : DateOnly.Parse(expected), PhotoImageProcessor.ParseExifDate(raw));
    }

    [Fact]
    public void ReadDateTaken_IgnoresUnreadableFiles()
    {
        Assert.Null(PhotoImageProcessor.ReadDateTaken(TestImages.BrokenJpeg()));
        Assert.Null(PhotoImageProcessor.ReadDateTaken([]));
    }

    [Fact]
    public async Task RefusesFilesThatArentImages()
    {
        var error = await Assert.ThrowsAsync<PhotoProcessingException>(() => Process(TestImages.BrokenJpeg()));

        Assert.Equal("The file isn't a photo that can be read.", error.Message);
    }

    [Fact]
    public async Task RefusesImagesWithTooManyPixels_BeforeDecodingThem()
    {
        var error = await Assert.ThrowsAsync<PhotoProcessingException>(() =>
            PhotoImageProcessor.ProcessAsync(new MemoryStream(TestImages.Jpeg(400, 300)), maxPixels: 100_000, CancellationToken.None));

        Assert.Equal("The photo is too large (400×300).", error.Message);
    }
}
