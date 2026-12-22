using QuanLySinhVien.ViewModels;

namespace QuanLySinhVien.Services;

public interface ICsvImportService
{
    Task<CsvImportResultViewModel> ImportStudentsAsync(IFormFile csvFile);
    byte[] GetImportTemplateCsv();
}
