using Microsoft.AspNetCore.Http;

namespace ListingsApi.Services;

public interface IPhotoStorage
{
    // Сохраняет файл и возвращает адрес вида /uploads/3f2a....jpg
    Task<string> SaveAsync(IFormFile file, CancellationToken ct = default);

    // Удаляет файл по относительному URL (/uploads/...)
    void Delete(string? url);
}
