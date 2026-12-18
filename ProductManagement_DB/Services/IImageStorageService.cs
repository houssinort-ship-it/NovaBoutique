using Microsoft.AspNetCore.Http;

namespace ProductManagement_DB.Services;

/// <summary>Résultat d'un enregistrement d'image.</summary>
public readonly record struct ImageSaveResult(bool Success, string? FileName, string? Error)
{
    public static ImageSaveResult Ok(string fileName) => new(true, fileName, null);

    public static ImageSaveResult Fail(string error) => new(false, null, error);
}

/// <summary>Stockage sécurisé des images produits.</summary>
public interface IImageStorageService
{
    long MaxFileSizeBytes { get; }

    IReadOnlyCollection<string> AllowedExtensions { get; }

    Task<ImageSaveResult> SaveAsync(IFormFile? file, CancellationToken cancellationToken = default);

    void Delete(string? fileName);

    bool Exists(string? fileName);
}
