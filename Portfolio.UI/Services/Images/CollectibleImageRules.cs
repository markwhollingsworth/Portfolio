namespace Portfolio.UI.Services.Images
{
    /// <summary>
    /// What a collectible photo may be: a JPEG, PNG or WebP of at most <see cref="MaxBytes"/>,
    /// whose first bytes match its declared type. The browser's file type alone is not trusted.
    /// </summary>
    public static class CollectibleImageRules
    {
        public const long MaxBytes = 10 * 1024 * 1024;
        public const int MaxFilesPerUpload = 8;

        /// <summary>The accept attribute for file inputs. Phones offer the camera as well as the photo library for it.</summary>
        public const string Accept = "image/jpeg,image/png,image/webp";

        private static readonly Dictionary<string, string> Extensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ["image/jpeg"] = ".jpg",
            ["image/png"] = ".png",
            ["image/webp"] = ".webp",
        };

        /// <summary>Checks what the browser reports about a file. Returns an error message, or null when it may be uploaded.</summary>
        public static string? CheckFile(string contentType, long size)
        {
            if (!Extensions.ContainsKey(contentType ?? string.Empty))
                return "Only JPEG, PNG and WebP photos can be uploaded.";
            if (size <= 0)
                return "The file is empty.";
            if (size > MaxBytes)
                return $"The photo is larger than {MaxBytes / (1024 * 1024)} MB.";

            return null;
        }

        public static string ExtensionFor(string contentType) => Extensions[contentType];

        /// <summary>Whether the file's first bytes are those of the declared image type.</summary>
        public static bool ContentMatches(ReadOnlySpan<byte> header, string contentType) => contentType.ToLowerInvariant() switch
        {
            "image/jpeg" => header.Length >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            "image/png" => header.Length >= 8 && header[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
            "image/webp" => header.Length >= 12 && header[..4].SequenceEqual("RIFF"u8) && header[8..12].SequenceEqual("WEBP"u8),
            _ => false,
        };
    }
}
