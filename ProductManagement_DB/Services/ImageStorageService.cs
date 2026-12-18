using Microsoft.AspNetCore.Http;

namespace ProductManagement_DB.Services;

/// <summary>
/// Enregistre les images produits dans <c>wwwroot/images</c> avec un nom généré (GUID),
/// après validation de l'extension, de la taille et de la signature binaire du fichier.
/// </summary>
public sealed class ImageStorageService : IImageStorageService
{
    private const long MaxBytes = 2 * 1024 * 1024; // 2 Mo

    private static readonly HashSet<string> Allowed = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".gif", ".webp"
    };

    private readonly IWebHostEnvironment environment;
    private readonly ILogger<ImageStorageService> logger;

    public ImageStorageService(IWebHostEnvironment environment, ILogger<ImageStorageService> logger)
    {
        this.environment = environment;
        this.logger = logger;
    }

    public long MaxFileSizeBytes => MaxBytes;

    public IReadOnlyCollection<string> AllowedExtensions => Allowed;

    public async Task<ImageSaveResult> SaveAsync(IFormFile? file, CancellationToken cancellationToken = default)
    {
        if (file is null || file.Length == 0)
        {
            return ImageSaveResult.Fail("Aucun fichier n'a été fourni.");
        }

        if (file.Length > MaxBytes)
        {
            return ImageSaveResult.Fail("L'image ne doit pas dépasser 2 Mo.");
        }

        var extension = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(extension) || !Allowed.Contains(extension))
        {
            return ImageSaveResult.Fail("Format d'image non pris en charge. Utilisez JPG, PNG, GIF ou WEBP.");
        }

        if (!await HasValidSignatureAsync(file, cancellationToken))
        {
            return ImageSaveResult.Fail("Le fichier ne semble pas être une image valide.");
        }

        var folder = GetUploadsFolder();
        Directory.CreateDirectory(folder);

        var safeName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var target = Path.Combine(folder, safeName);

        await using (var stream = new FileStream(target, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            await file.CopyToAsync(stream, cancellationToken);
        }

        logger.LogInformation("Image {FileName} enregistrée ({Size} octets).", safeName, file.Length);
        return ImageSaveResult.Ok(safeName);
    }

    public void Delete(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return;
        }

        // On n'accepte qu'un nom de fichier simple (pas de chemin) pour éviter toute traversée.
        var simpleName = Path.GetFileName(fileName);
        if (!string.Equals(simpleName, fileName, StringComparison.Ordinal))
        {
            return;
        }

        var path = Path.Combine(GetUploadsFolder(), simpleName);
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (IOException ex)
        {
            logger.LogWarning(ex, "Impossible de supprimer l'image {FileName}.", simpleName);
        }
        catch (UnauthorizedAccessException ex)
        {
            logger.LogWarning(ex, "Suppression non autorisée de l'image {FileName}.", simpleName);
        }
    }

    public bool Exists(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return false;
        }

        return File.Exists(Path.Combine(GetUploadsFolder(), Path.GetFileName(fileName)));
    }

    private string GetUploadsFolder() =>
        Path.Combine(environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot"), "images");

    private static async Task<bool> HasValidSignatureAsync(IFormFile file, CancellationToken cancellationToken)
    {
        var header = new byte[12];
        await using var stream = file.OpenReadStream();
        var read = await stream.ReadAsync(header.AsMemory(0, 12), cancellationToken);
        if (read < 4)
        {
            return false;
        }

        // JPEG : FF D8 FF
        if (header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
        {
            return true;
        }

        // PNG : 89 50 4E 47
        if (header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47)
        {
            return true;
        }

        // GIF : 47 49 46 38
        if (header[0] == 0x47 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x38)
        {
            return true;
        }

        // WEBP : 52 49 46 46 .... 57 45 42 50
        return read >= 12
               && header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46
               && header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50;
    }
}
