using System.Buffers.Binary;
using System.Text;
using SkiaSharp;

namespace Portfolio.UI.Tests.TestHelpers;

/// <summary>
/// Small generated photos, shaped like a phone's: a JPEG with an EXIF block holding the date taken, the
/// orientation, the camera make and a GPS position. SkiaSharp can't write EXIF, so the block is built here,
/// byte by byte, in the standard little-endian TIFF layout.
/// </summary>
public static class TestImages
{
    public static byte[] Jpeg(int width = 400, int height = 300, string? dateTaken = "2026:08:22 21:14:51", ushort? orientation = null, bool withGps = true)
    {
        var jpeg = Encode(width, height, SKEncodedImageFormat.Jpeg);
        var exif = Exif(dateTaken, orientation, withGps);

        // Insert an APP1 segment straight after the start-of-image marker.
        var segment = new byte[4 + exif.Length];
        segment[0] = 0xFF;
        segment[1] = 0xE1;
        BinaryPrimitives.WriteUInt16BigEndian(segment.AsSpan(2), (ushort)(exif.Length + 2));
        exif.CopyTo(segment, 4);

        return [.. jpeg[..2], .. segment, .. jpeg[2..]];
    }

    public static byte[] Png(int width = 200, int height = 100) => Encode(width, height, SKEncodedImageFormat.Png);

    /// <summary>Bytes that start like a JPEG but aren't one.</summary>
    public static byte[] BrokenJpeg() => [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12];

    private static byte[] Encode(int width, int height, SKEncodedImageFormat format)
    {
        using var bitmap = new SKBitmap(width, height);
        using (var canvas = new SKCanvas(bitmap))
        {
            canvas.Clear(new SKColor(40, 90, 160));
            // A marker in the top-left corner, so tests can tell which way up a picture is.
            using var paint = new SKPaint { Color = SKColors.Red };
            canvas.DrawRect(0, 0, width / 4f, height / 4f, paint);
        }

        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(format, 95);
        return data.ToArray();
    }

    private const ushort Ascii = 2, Short = 3, Long = 4, Rational = 5;

    private sealed record Entry(ushort Tag, ushort Type, uint Count, byte[] Value);

    private static byte[] Exif(string? dateTaken, ushort? orientation, bool withGps)
    {
        var ifd0 = new List<Entry> { Text(0x010F, "Apple") };
        if (orientation != null)
            ifd0.Add(new(0x0112, Short, 1, BitConverter.GetBytes(orientation.Value)));

        var exifIfd = new List<Entry>();
        if (dateTaken != null)
            exifIfd.Add(Text(0x9003, dateTaken));

        var gpsIfd = new List<Entry>();
        if (withGps)
        {
            gpsIfd.Add(Text(0x0001, "N"));
            gpsIfd.Add(Rationals(0x0002, (32, 1), (43, 1), (12, 1)));
            gpsIfd.Add(Text(0x0003, "W"));
            gpsIfd.Add(Rationals(0x0004, (117, 1), (9, 1), (36, 1)));
        }

        // Pointer entries to the sub-directories; their offsets are filled in once the layout is known.
        if (exifIfd.Count > 0)
            ifd0.Add(new(0x8769, Long, 1, new byte[4]));
        if (gpsIfd.Count > 0)
            ifd0.Add(new(0x8825, Long, 1, new byte[4]));

        var exifStart = 8 + Size(ifd0);
        var gpsStart = exifStart + (exifIfd.Count > 0 ? Size(exifIfd) : 0);
        if (exifIfd.Count > 0)
            BitConverter.GetBytes((uint)exifStart).CopyTo(ifd0.Single(e => e.Tag == 0x8769).Value, 0);
        if (gpsIfd.Count > 0)
            BitConverter.GetBytes((uint)gpsStart).CopyTo(ifd0.Single(e => e.Tag == 0x8825).Value, 0);

        using var tiff = new MemoryStream();
        using var writer = new BinaryWriter(tiff);
        writer.Write("II"u8);
        writer.Write((ushort)42);
        writer.Write(8u);
        WriteIfd(writer, ifd0, 8);
        if (exifIfd.Count > 0)
            WriteIfd(writer, exifIfd, exifStart);
        if (gpsIfd.Count > 0)
            WriteIfd(writer, gpsIfd, gpsStart);
        writer.Flush();

        return [.. "Exif\0\0"u8, .. tiff.ToArray()];
    }

    private static Entry Text(ushort tag, string value)
    {
        var bytes = Encoding.ASCII.GetBytes(value + "\0");
        return new(tag, Ascii, (uint)bytes.Length, bytes);
    }

    private static Entry Rationals(ushort tag, params (uint Numerator, uint Denominator)[] values) =>
        new(tag, Rational, (uint)values.Length, values.SelectMany(v => BitConverter.GetBytes(v.Numerator).Concat(BitConverter.GetBytes(v.Denominator))).ToArray());

    /// <summary>A directory's size: count, entries, next-directory offset, then values too long to fit in an entry.</summary>
    private static int Size(List<Entry> entries) =>
        2 + 12 * entries.Count + 4 + entries.Where(e => e.Value.Length > 4).Sum(e => Even(e.Value.Length));

    private static void WriteIfd(BinaryWriter writer, List<Entry> entries, int start)
    {
        var dataOffset = start + 2 + 12 * entries.Count + 4;
        writer.Write((ushort)entries.Count);
        foreach (var entry in entries)
        {
            writer.Write(entry.Tag);
            writer.Write(entry.Type);
            writer.Write(entry.Count);
            if (entry.Value.Length <= 4)
            {
                writer.Write(entry.Value);
                writer.Write(new byte[4 - entry.Value.Length]);
            }
            else
            {
                writer.Write((uint)dataOffset);
                dataOffset += Even(entry.Value.Length);
            }
        }

        writer.Write(0u);
        foreach (var entry in entries.Where(e => e.Value.Length > 4))
        {
            writer.Write(entry.Value);
            if (entry.Value.Length % 2 == 1)
                writer.Write((byte)0);
        }
    }

    private static int Even(int length) => length + (length % 2);
}
