namespace QuanLySinhVien.Services;

public interface IAvatarStorageService
{
    string? ValidateAvatarFile(IFormFile avatarFile);
    string? ValidateAvatarUrl(string? avatarUrl);
    Task<string> SaveAvatarFileAsync(IFormFile avatarFile);
    void DeleteAvatarFileIfLocal(string? avatarPath);
}
