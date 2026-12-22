namespace QuanLySinhVien.Services;

public class AvatarStorageService : IAvatarStorageService
{
    private const long MaxFileSizeBytes = 2 * 1024 * 1024;
    private const string LocalAvatarPrefix = "/uploads/avatars/";
    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];

    private readonly IWebHostEnvironment? _webHostEnvironment;
    private readonly ILogger<AvatarStorageService>? _logger;

    public AvatarStorageService(
        IWebHostEnvironment? webHostEnvironment = null,
        ILogger<AvatarStorageService>? logger = null)
    {
        _webHostEnvironment = webHostEnvironment;
        _logger = logger;
    }

    public string? ValidateAvatarFile(IFormFile avatarFile)
    {
        var ext = Path.GetExtension(avatarFile.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext))
        {
            return "Chỉ hỗ trợ định dạng ảnh .jpg, .jpeg, .png hoặc .webp.";
        }

        if (avatarFile.Length > MaxFileSizeBytes)
        {
            return "Kích thước ảnh đại diện tối đa là 2MB.";
        }

        if (!HasValidImageSignature(avatarFile, ext))
        {
            return "Nội dung tệp ảnh không hợp lệ hoặc không khớp định dạng.";
        }

        return null;
    }

    public string? ValidateAvatarUrl(string? avatarUrl)
    {
        if (string.IsNullOrWhiteSpace(avatarUrl))
        {
            return null;
        }

        var trimmed = avatarUrl.Trim();
        if (trimmed.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase))
        {
            if (trimmed.Contains("..") || trimmed.Contains('\\'))
            {
                return "Đường dẫn ảnh đại diện không hợp lệ.";
            }
            return null;
        }

        if (Uri.TryCreate(trimmed, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
        {
            return null;
        }

        return "URL ảnh đại diện phải bắt đầu bằng /uploads/ hoặc là đường dẫn http/https hợp lệ.";
    }

    public async Task<string> SaveAvatarFileAsync(IFormFile avatarFile)
    {
        var ext = Path.GetExtension(avatarFile.FileName).ToLowerInvariant();
        var webRoot = _webHostEnvironment?.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
        var uploadDir = Path.Combine(webRoot, "uploads", "avatars");
        Directory.CreateDirectory(uploadDir);

        var fileName = $"{Guid.NewGuid():N}{ext}";
        var filePath = Path.Combine(uploadDir, fileName);

        await using var stream = new FileStream(filePath, FileMode.Create);
        await avatarFile.CopyToAsync(stream);

        return $"{LocalAvatarPrefix}{fileName}";
    }

    public void DeleteAvatarFileIfLocal(string? avatarPath)
    {
        if (string.IsNullOrWhiteSpace(avatarPath))
        {
            return;
        }

        if (!avatarPath.StartsWith(LocalAvatarPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var fileName = avatarPath.Substring(LocalAvatarPrefix.Length);
        if (string.IsNullOrWhiteSpace(fileName)
            || fileName.Contains('/')
            || fileName.Contains('\\')
            || fileName.Contains("..")
            || !string.Equals(fileName, Path.GetFileName(fileName), StringComparison.Ordinal))
        {
            return;
        }

        var webRoot = _webHostEnvironment?.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
        var avatarsDir = Path.GetFullPath(Path.Combine(webRoot, "uploads", "avatars"));
        var fullPath = Path.GetFullPath(Path.Combine(avatarsDir, fileName));

        if (!fullPath.StartsWith(avatarsDir + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        try
        {
            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
        }
        catch (IOException ex)
        {
            _logger?.LogWarning(ex, "Không thể xóa tệp ảnh đại diện cũ: {FilePath}", fullPath);
        }
    }

    private static bool HasValidImageSignature(IFormFile file, string ext)
    {
        Span<byte> header = stackalloc byte[12];
        using var stream = file.OpenReadStream();
        int totalRead = 0;
        while (totalRead < header.Length)
        {
            int read = stream.Read(header.Slice(totalRead));
            if (read == 0)
            {
                break;
            }
            totalRead += read;
        }

        return ext switch
        {
            ".jpg" or ".jpeg" => totalRead >= 3
                && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".png" => totalRead >= 8
                && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47
                && header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A,
            ".webp" => totalRead >= 12
                && header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46
                && header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50,
            _ => false
        };
    }
}
