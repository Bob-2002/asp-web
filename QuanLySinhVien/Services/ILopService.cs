using Microsoft.AspNetCore.Mvc.Rendering;
using QuanLySinhVien.Models;
using QuanLySinhVien.ViewModels;

namespace QuanLySinhVien.Services;

public interface ILopService
{
    Task<List<LopListItemViewModel>> GetAllSummariesAsync();
    Task<Lop?> GetDetailsAsync(int id);
    Task<Lop?> GetByIdAsync(int id);
    Task<SelectList> GetKhoaSelectListAsync(object? selectedKhoaId = null);
    Task<bool> MaLopExistsAsync(string maLop, int? excludeId = null);
    Task<bool> HasStudentsAsync(int id);
    Task<bool> ExistsAsync(int id);
    Task<Lop> CreateAsync(LopFormViewModel model);
    Task<bool> UpdateAsync(int id, LopFormViewModel model);
    Task<bool> DeleteAsync(int id);
}
