namespace ListingsApi.Services;

public class StorageOptions
{
    // Относительный путь — от папки приложения; абсолютный — как есть
    public string UploadsPath { get; init; } = "wwwroot/uploads";

    public string GetFullPath(IHostEnvironment env) =>
        Path.GetFullPath(Path.Combine(env.ContentRootPath, UploadsPath));
}
