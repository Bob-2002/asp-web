using Microsoft.AspNetCore.Mvc.Rendering;
using QuanLySinhVien.Models;
using QuanLySinhVien.ViewModels;

namespace QuanLySinhVien.Services;

public record LopOptionDto(int Id, string TenLop);

public interface ISinhVienService
{
    Task<SinhVienIndexViewModel> GetIndexViewModelAsync(
        string? searchTerm,
        int? khoaId,
        int? lopId,
        int pageNumber,
        string? hocLuc,
        string? sortBy,
        int pageSize = 10);

    Task<List<SinhVien>> GetFilteredStudentsAsync(
        string? searchTerm,
        int? khoaId,
        int? lopId,
        string? hocLuc,
        string? sortBy);

    Task<List<LopOptionDto>> GetLopsByKhoaAsync(int? khoaId);
    Task<SelectList> GetLopSelectListAsync(object? selectedLopId = null);
    Task<SinhVien?> GetDetailsAsync(int id);
    Task<SinhVien?> GetByIdAsync(int id);
    Task<bool> MaSVExistsAsync(string maSV, int? excludeId = null);
    Task<bool> EmailExistsAsync(string email, int? excludeId = null);
    Task<bool> LopExistsAsync(int lopId);
    Task<bool> ExistsAsync(int id);
    Task<SinhVien> CreateAsync(SinhVienFormViewModel model, string? resolvedAvatarPath);
    Task<(bool Found, string? OldAvatarPath)> UpdateAsync(int id, SinhVienFormViewModel model, string? resolvedAvatarPath);
    Task<(bool Deleted, string? OldAvatarPath)> DeleteAsync(int id);
}
