using Microsoft.AspNetCore.Http;

namespace ListingsApi.Services;

public static class PhotoRules
{
    public const long MaxBytes = 5 * 1024 * 1024;

    private static readonly string[] Allowed =
    [
        ".jpg",
        ".jpeg",
        ".png",
        ".webp"
    ];

    public static string? Check(IFormFile file)
    {
        if (file.Length == 0)
            return "Файл пустой";

        if (file.Length > MaxBytes)
            return "Файл больше 5 МБ";

        var extension = Path
            .GetExtension(file.FileName)
            .ToLowerInvariant();

        if (!Allowed.Contains(extension))
            return "Только JPG, PNG или WEBP";

        if (!HasValidMagicBytes(file, extension))
            return "Содержимое файла не соответствует формату изображения";

        return null;
    }

    private static bool HasValidMagicBytes(IFormFile file, string extension)
    {
        using var stream = file.OpenReadStream();
        Span<byte> header = stackalloc byte[12];
        var bytesRead = stream.Read(header);

        return extension switch
        {
            ".jpg" or ".jpeg" =>
                bytesRead >= 3 &&
                header[0] == 0xFF &&
                header[1] == 0xD8 &&
                header[2] == 0xFF,

            ".png" =>
                bytesRead >= 8 &&
                header[0] == 0x89 &&
                header[1] == 0x50 &&
                header[2] == 0x4E &&
                header[3] == 0x47 &&
                header[4] == 0x0D &&
                header[5] == 0x0A &&
                header[6] == 0x1A &&
                header[7] == 0x0A,

            ".webp" =>
                bytesRead >= 12 &&
                header[0] == 0x52 && // R
                header[1] == 0x49 && // I
                header[2] == 0x46 && // F
                header[3] == 0x46 && // F
                header[8] == 0x57 && // W
                header[9] == 0x45 && // E
                header[10] == 0x42 && // B
                header[11] == 0x50, // P

            _ => false
        };
    }
}
