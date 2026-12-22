using QuanLySinhVien.Models;

namespace QuanLySinhVien.Services;

public interface IAuthService
{
    Task<User?> AuthenticateAsync(string username, string password);
}
