using TechXpress.Services.Common;

namespace TechXpress.Web.Infrastructure;

// Saves product pictures in wwwroot/images/products and returns the URL to store in the database.
public class ProductImageStorage
{
    private const long MaxBytes = 2 * 1024 * 1024;   // 2 MB
    private const string UrlPrefix = "/images/products/";
    private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".webp" };

    private readonly IWebHostEnvironment _env;

    public ProductImageStorage(IWebHostEnvironment env) => _env = env;

    public async Task<ServiceResult<string>> SaveAsync(IFormFile file)
    {
        if (file.Length == 0)
            return ServiceResult<string>.Fail("The image file is empty.");

        if (file.Length > MaxBytes)
            return ServiceResult<string>.Fail("The image must be 2 MB or smaller.");

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
            return ServiceResult<string>.Fail("Only JPG, PNG, GIF and WEBP images are allowed.");

        // Look at the first bytes: the file name alone can be faked.
        var header = new byte[12];
        int read;
        await using (var probe = file.OpenReadStream())
            read = await probe.ReadAsync(header, 0, header.Length);

        if (!LooksLikeImage(header, read, extension))
            return ServiceResult<string>.Fail("The file is not a valid image.");

        var folder = Path.Combine(_env.WebRootPath, "images", "products");
        Directory.CreateDirectory(folder);

        var fileName = $"{Guid.NewGuid():N}{extension}";
        await using (var source = file.OpenReadStream())
        await using (var target = File.Create(Path.Combine(folder, fileName)))
            await source.CopyToAsync(target);

        return ServiceResult<string>.Ok(UrlPrefix + fileName);
    }

    // Only files we saved ourselves (under /images/products/) are ever deleted.
    public void Delete(string? url)
    {
        if (string.IsNullOrWhiteSpace(url) || !url.StartsWith(UrlPrefix, StringComparison.Ordinal))
            return;

        var path = Path.Combine(_env.WebRootPath, "images", "products", Path.GetFileName(url));
        if (File.Exists(path))
            File.Delete(path);
    }

    private static bool LooksLikeImage(byte[] h, int length, string extension)
    {
        if (length < 12) return false;

        return extension switch
        {
            ".jpg" or ".jpeg" => h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF,
            ".png" => h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47,
            ".gif" => h[0] == 0x47 && h[1] == 0x49 && h[2] == 0x46 && h[3] == 0x38,
            ".webp" => h[0] == 0x52 && h[1] == 0x49 && h[2] == 0x46 && h[3] == 0x46 &&
                       h[8] == 0x57 && h[9] == 0x45 && h[10] == 0x42 && h[11] == 0x50,
            _ => false
        };
    }
}
