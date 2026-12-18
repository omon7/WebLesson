using ListingsApi.Services;
using Microsoft.AspNetCore.Http;

namespace ListingsApi.Tests;

public class PhotoRulesTests
{
    private static readonly byte[] JpegHeader = [0xFF, 0xD8, 0xFF, 0xE0];

    static IFormFile FileWithBytes(string name, byte[] content, long? overrideLength = null)
    {
        var stream = new MemoryStream(content);
        return new FormFile(stream, 0, overrideLength ?? content.Length, "file", name);
    }

    [Fact]
    public void Jpg_до_5_МБ_проходит()
    {
        var error = PhotoRules.Check(FileWithBytes("photo.jpg", JpegHeader, 1024));
        Assert.Null(error);
    }

    [Fact]
    public void Расширение_в_верхнем_регистре_проходит()
        => Assert.Null(PhotoRules.Check(FileWithBytes("PHOTO.JPG", JpegHeader, 100)));

    [Fact]
    public void Пустой_файл_отклоняется()
        => Assert.Equal("Файл пустой", PhotoRules.Check(FileWithBytes("a.jpg", [], 0)));

    [Fact]
    public void Файл_больше_5_МБ_отклоняется()
        => Assert.Equal("Файл больше 5 МБ", PhotoRules.Check(FileWithBytes("a.jpg", JpegHeader, 6 * 1024 * 1024)));

    [Fact]
    public void Поддельный_jpg_с_текстом_отклоняется()
        => Assert.Equal(
            "Содержимое файла не соответствует формату изображения",
            PhotoRules.Check(FileWithBytes("fake.jpg", "hello world"u8.ToArray())));

    [Theory]
    [InlineData("notes.txt")]
    [InlineData("archive.zip")]
    [InlineData("script.exe")]
    [InlineData("photo")]
    public void Не_картинка_отклоняется(string name)
        => Assert.Equal("Только JPG, PNG или WEBP", PhotoRules.Check(FileWithBytes(name, JpegHeader, 1024)));
}
