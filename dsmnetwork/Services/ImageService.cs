namespace Dsmnetwork.Services;

public sealed class ImageUploadException(string message) : Exception(message);

public record LibraryImage(string Url, string FileName, bool IsUpload);

/// <summary>
/// Stores featured images in wwwroot/uploads with safe, unique file names and validates
/// extension, size, MIME type and file signature so that only real images are accepted.
/// </summary>
public class ImageService(IWebHostEnvironment environment)
{
    public const long MaxBytes = 5 * 1024 * 1024;
    public const string AcceptAttribute = ".jpg,.jpeg,.png,.gif,.webp";
    public const string UploadFolder = "uploads";

    public const string FallbackProgram = "/images/fallback-program.svg";
    public const string FallbackTopic = "/images/fallback-topic.svg";
    public const string FallbackRegion = "/images/fallback-region.svg";
    public const string FallbackEvent = "/images/fallback-event.svg";

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".gif", ".webp"
    };

    private static readonly HashSet<string> LibraryExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".gif", ".webp", ".svg"
    };

    public async Task<string> SaveAsync(IFormFile file, CancellationToken cancellationToken = default)
    {
        if (file.Length == 0)
            throw new ImageUploadException("The selected file is empty.");
        if (file.Length > MaxBytes)
            throw new ImageUploadException("Images must be 5 MB or smaller.");

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
            throw new ImageUploadException("Upload a JPG, PNG, GIF or WebP image.");
        if (!file.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
            throw new ImageUploadException("The selected file is not an image.");

        await using (var header = file.OpenReadStream())
        {
            var buffer = new byte[12];
            var read = await header.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken);
            if (!HasValidSignature(extension, buffer.AsSpan(0, read)))
                throw new ImageUploadException("The file content does not match its image type.");
        }

        var folder = Path.Combine(environment.WebRootPath, UploadFolder);
        Directory.CreateDirectory(folder);

        var fileName = $"{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid():N}{extension}";
        var fullPath = Path.Combine(folder, fileName);
        await using (var output = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write))
        {
            await file.CopyToAsync(output, cancellationToken);
        }

        return $"/{UploadFolder}/{fileName}";
    }

    /// <summary>Images an editor can pick: uploaded files (newest first) followed by the built-in artwork.</summary>
    public IReadOnlyList<LibraryImage> GetLibrary()
    {
        var images = new List<LibraryImage>();

        var uploads = new DirectoryInfo(Path.Combine(environment.WebRootPath, UploadFolder));
        if (uploads.Exists)
        {
            images.AddRange(uploads.EnumerateFiles()
                .Where(f => AllowedExtensions.Contains(f.Extension))
                .OrderByDescending(f => f.CreationTimeUtc)
                .Select(f => new LibraryImage($"/{UploadFolder}/{f.Name}", f.Name, true)));
        }

        var builtIn = new DirectoryInfo(Path.Combine(environment.WebRootPath, "images"));
        if (builtIn.Exists)
        {
            images.AddRange(builtIn.EnumerateFiles()
                .Where(f => LibraryExtensions.Contains(f.Extension)
                    && !f.Name.StartsWith("fallback-", StringComparison.OrdinalIgnoreCase)
                    && !f.Name.StartsWith("hero-", StringComparison.OrdinalIgnoreCase))
                .OrderBy(f => f.Name)
                .Select(f => new LibraryImage($"/images/{f.Name}", f.Name, false)));
        }

        return images;
    }

    /// <summary>Only images that live in the site's own image folders may be referenced by content.</summary>
    public bool IsLibraryImage(string? url)
    {
        if (string.IsNullOrWhiteSpace(url) || url.Contains("..", StringComparison.Ordinal)) return false;
        if (!url.StartsWith($"/{UploadFolder}/", StringComparison.OrdinalIgnoreCase) &&
            !url.StartsWith("/images/", StringComparison.OrdinalIgnoreCase)) return false;
        if (!LibraryExtensions.Contains(Path.GetExtension(url))) return false;

        var relative = url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
        return File.Exists(Path.Combine(environment.WebRootPath, relative));
    }

    private static bool HasValidSignature(string extension, ReadOnlySpan<byte> header) => extension switch
    {
        ".jpg" or ".jpeg" => header.Length >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
        ".png" => header.Length >= 8 && header[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
        ".gif" => header.Length >= 6 && (header[..6].SequenceEqual("GIF87a"u8) || header[..6].SequenceEqual("GIF89a"u8)),
        ".webp" => header.Length >= 12 && header[..4].SequenceEqual("RIFF"u8) && header[8..12].SequenceEqual("WEBP"u8),
        _ => false
    };
}
