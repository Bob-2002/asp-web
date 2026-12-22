using QuanLySinhVien.ViewModels;

namespace QuanLySinhVien.Services;

public interface IDashboardService
{
    Task<DashboardViewModel> GetDashboardAsync();
}
