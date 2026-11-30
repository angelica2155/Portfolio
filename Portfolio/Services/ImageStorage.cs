namespace portfolio.Services;

// Saves uploaded images to wwwroot/uploads and returns site-relative URLs
// such as /uploads/3f2a....jpg
public class ImageStorage
{
    public const long MaxBytes = 10 * 1024 * 1024; // 10 MB per photo
    public const int MaxFiles = 10;                // per save
    private const string UrlPrefix = "/uploads/";

    private static readonly string[] AllowedExtensions =
        { ".jpg", ".jpeg", ".png", ".gif", ".webp" };

    private readonly string _dir;

    public ImageStorage(IWebHostEnvironment env)
    {
        var webRoot = env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot");
        _dir = Path.Combine(webRoot, "uploads");
        Directory.CreateDirectory(_dir);
    }

    public async Task<List<string>> SaveAsync(IEnumerable<IFormFile>? files)
    {
        var saved = new List<string>();
        var list = (files ?? Enumerable.Empty<IFormFile>()).Where(f => f.Length > 0).ToList();

        if (list.Count > MaxFiles)
            throw new ArgumentException($"You can upload up to {MaxFiles} photos at a time.");

        try
        {
            foreach (var file in list)
            {
                if (file.Length > MaxBytes)
                    throw new ArgumentException($"\"{file.FileName}\" is larger than 10 MB.");

                var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                if (!AllowedExtensions.Contains(ext))
                    throw new ArgumentException($"\"{file.FileName}\" is not a JPG, PNG, GIF or WebP image.");

                // Check the real file header, not just the extension.
                var header = new byte[12];
                await using (var probe = file.OpenReadStream())
                {
                    await probe.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false);
                }
                if (!LooksLikeImage(header))
                    throw new ArgumentException($"\"{file.FileName}\" is not a valid image file.");

                var name = Guid.NewGuid().ToString("N") + ext;
                var path = Path.Combine(_dir, name);

                await using (var fs = File.Create(path))
                {
                    await file.CopyToAsync(fs);
                }

                saved.Add(UrlPrefix + name);
            }
        }
        catch
        {
            Delete(saved); // don't leave orphan files behind
            throw;
        }

        return saved;
    }

    public void Delete(IEnumerable<string> urls)
    {
        foreach (var url in urls) Delete(url);
    }

    public void Delete(string? url)
    {
        if (string.IsNullOrWhiteSpace(url) ||
            !url.StartsWith(UrlPrefix, StringComparison.Ordinal)) return;

        try
        {
            // GetFileName strips any path segments (no ../ tricks)
            var path = Path.Combine(_dir, Path.GetFileName(url));
            if (File.Exists(path)) File.Delete(path);
        }
        catch (IOException) { /* best effort */ }
        catch (UnauthorizedAccessException) { /* best effort */ }
    }

    private static bool LooksLikeImage(byte[] h)
    {
        bool jpg = h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF;
        bool png = h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47;
        bool gif = h[0] == 0x47 && h[1] == 0x49 && h[2] == 0x46 && h[3] == 0x38;
        bool webp = h[0] == 0x52 && h[1] == 0x49 && h[2] == 0x46 && h[3] == 0x46 &&
                    h[8] == 0x57 && h[9] == 0x45 && h[10] == 0x42 && h[11] == 0x50;
        return jpg || png || gif || webp;
    }
}
 