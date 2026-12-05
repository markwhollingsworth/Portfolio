using System.Globalization;
using MetadataExtractor;
using MetadataExtractor.Formats.Exif;
using SkiaSharp;

namespace Portfolio.UI.Services.Photos;

/// <summary>A photo made ready for the web: a full-size JPEG, a thumbnail JPEG, and the date it was taken.</summary>
public sealed record ProcessedPhoto(byte[] Full, byte[] Thumbnail, int Width, int Height, DateOnly? DateTaken);

/// <summary>Why a photo could not be processed, worded for the person uploading it.</summary>
public sealed class PhotoProcessingException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>
/// Turns an uploaded photo into what the gallery serves. The photo is decoded, turned upright and re-encoded
/// from its pixels alone, so none of the original's metadata (EXIF, XMP and IPTC, which hold GPS coordinates,
/// camera serials and so on) carries over. It is resized too, so a phone's 4 MB original becomes a few hundred
/// KB, with an 800px thumbnail for the grid. The date taken is read from the original's EXIF beforehand.
/// </summary>
public static class PhotoImageProcessor
{
    public const int FullMaxSize = 2400;
    public const int ThumbnailMaxSize = 800;
    public const int FullQuality = 82;
    public const int ThumbnailQuality = 78;

    /// <summary>Larger images are refused before decoding, so a small file can't expand into gigabytes of pixels.</summary>
    public const long MaxPixels = 60_000_000;

    private static readonly SKSamplingOptions Sampling = new(SKCubicResampler.Mitchell);

    public static Task<ProcessedPhoto> ProcessAsync(Stream input, CancellationToken cancellationToken = default) =>
        ProcessAsync(input, MaxPixels, cancellationToken);

    internal static async Task<ProcessedPhoto> ProcessAsync(Stream input, long maxPixels, CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        await input.CopyToAsync(buffer, cancellationToken);
        var data = buffer.ToArray();

        using var codec = SKCodec.Create(new SKMemoryStream(data))
            ?? throw new PhotoProcessingException("The file isn't a photo that can be read.");

        if ((long)codec.Info.Width * codec.Info.Height > maxPixels)
            throw new PhotoProcessingException($"The photo is too large ({codec.Info.Width}×{codec.Info.Height}).");

        var dateTaken = ReadDateTaken(data);

        using var decoded = SKBitmap.Decode(codec)
            ?? throw new PhotoProcessingException("The file isn't a photo that can be read.");
        using var upright = Orient(decoded, codec.EncodedOrigin);

        using var full = Shrink(upright, FullMaxSize);
        using var thumbnail = Shrink(full, ThumbnailMaxSize);

        return new ProcessedPhoto(Encode(full, FullQuality), Encode(thumbnail, ThumbnailQuality), full.Width, full.Height, dateTaken);
    }

    /// <summary>The date from EXIF DateTimeOriginal, or failing that the EXIF DateTime, if the photo has either.</summary>
    internal static DateOnly? ReadDateTaken(byte[] data)
    {
        try
        {
            var directories = ImageMetadataReader.ReadMetadata(new MemoryStream(data));
            var raw = directories.OfType<ExifSubIfdDirectory>().Select(d => d.GetString(ExifDirectoryBase.TagDateTimeOriginal)).FirstOrDefault(s => s != null)
                ?? directories.OfType<ExifIfd0Directory>().Select(d => d.GetString(ExifDirectoryBase.TagDateTime)).FirstOrDefault(s => s != null);

            return ParseExifDate(raw);
        }
        catch (Exception ex) when (ex is ImageProcessingException or IOException)
        {
            return null;
        }
    }

    /// <summary>Cameras write dates as "yyyy:MM:dd HH:mm:ss"; unset ones as zeros.</summary>
    internal static DateOnly? ParseExifDate(string? raw) =>
        raw != null && raw.Length >= 10 &&
        DateOnly.TryParseExact(raw[..10], "yyyy:MM:dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : null;

    /// <summary>Applies the EXIF orientation, so the pixels are stored the way the photo is meant to be seen.</summary>
    internal static SKBitmap Orient(SKBitmap source, SKEncodedOrigin origin)
    {
        if (origin is SKEncodedOrigin.TopLeft)
            return source.Copy();

        var swap = origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
        var width = swap ? source.Height : source.Width;
        var height = swap ? source.Width : source.Height;

        // Maps each source pixel (x, y) to where it belongs in the upright picture.
        var matrix = origin switch
        {
            SKEncodedOrigin.TopRight => new SKMatrix(-1, 0, width, 0, 1, 0, 0, 0, 1),
            SKEncodedOrigin.BottomRight => new SKMatrix(-1, 0, width, 0, -1, height, 0, 0, 1),
            SKEncodedOrigin.BottomLeft => new SKMatrix(1, 0, 0, 0, -1, height, 0, 0, 1),
            SKEncodedOrigin.LeftTop => new SKMatrix(0, 1, 0, 1, 0, 0, 0, 0, 1),
            SKEncodedOrigin.RightTop => new SKMatrix(0, -1, width, 1, 0, 0, 0, 0, 1),
            SKEncodedOrigin.RightBottom => new SKMatrix(0, -1, width, -1, 0, height, 0, 0, 1),
            SKEncodedOrigin.LeftBottom => new SKMatrix(0, 1, 0, -1, 0, height, 0, 0, 1),
            _ => SKMatrix.Identity,
        };

        var upright = new SKBitmap(new SKImageInfo(width, height, source.ColorType, source.AlphaType, source.ColorSpace));
        using var canvas = new SKCanvas(upright);
        canvas.SetMatrix(matrix);
        canvas.DrawBitmap(source, 0, 0);
        return upright;
    }

    private static SKBitmap Shrink(SKBitmap source, int maxSize)
    {
        if (source.Width <= maxSize && source.Height <= maxSize)
            return source.Copy();

        var scale = (double)maxSize / Math.Max(source.Width, source.Height);
        var width = Math.Max(1, (int)Math.Round(source.Width * scale));
        var height = Math.Max(1, (int)Math.Round(source.Height * scale));

        return source.Resize(new SKImageInfo(width, height, source.ColorType, source.AlphaType, source.ColorSpace), Sampling)
            ?? throw new PhotoProcessingException("The photo couldn't be resized.");
    }

    private static byte[] Encode(SKBitmap bitmap, int quality)
    {
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Jpeg, quality)
            ?? throw new PhotoProcessingException("The photo couldn't be converted to JPEG.");
        return data.ToArray();
    }
}
