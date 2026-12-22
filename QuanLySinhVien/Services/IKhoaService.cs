using QuanLySinhVien.Models;
using QuanLySinhVien.ViewModels;

namespace QuanLySinhVien.Services;

public interface IKhoaService
{
    Task<List<KhoaListItemViewModel>> GetAllSummariesAsync();
    Task<Khoa?> GetDetailsAsync(int id);
    Task<Khoa?> GetByIdAsync(int id);
    Task<bool> MaKhoaExistsAsync(string maKhoa, int? excludeId = null);
    Task<bool> HasClassesAsync(int id);
    Task<bool> ExistsAsync(int id);
    Task<Khoa> CreateAsync(KhoaFormViewModel model);
    Task<bool> UpdateAsync(int id, KhoaFormViewModel model);
    Task<bool> DeleteAsync(int id);
}
