using QuanLySinhVien.Models;

namespace QuanLySinhVien.Services;

public interface ICsvExportService
{
    byte[] ExportStudentsToCsv(IEnumerable<SinhVien> students);
}
