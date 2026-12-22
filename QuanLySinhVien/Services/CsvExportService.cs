using System.Globalization;
using System.Text;
using QuanLySinhVien.Models;

namespace QuanLySinhVien.Services;

public class CsvExportService : ICsvExportService
{
    public byte[] ExportStudentsToCsv(IEnumerable<SinhVien> students)
    {
        var sb = new StringBuilder();
        sb.AppendLine("STT,Mã Sinh Viên,Họ và Tên,Ngày Sinh,Giới Tính,Email,Số Điện Thoại,Lớp,Khoa,Điểm TB (Hệ 10),Điểm Hệ 4,Điểm Chữ,Xếp Loại Học Lực");

        int stt = 1;
        foreach (var s in students)
        {
            sb.AppendLine(string.Join(",",
                stt++,
                EscapeCsv(s.MaSV),
                EscapeCsv(s.HoTen),
                EscapeCsv(s.NgaySinh.ToString("dd/MM/yyyy")),
                EscapeCsv(s.GioiTinh),
                EscapeCsv(s.Email),
                EscapeCsv(s.SoDienThoai ?? ""),
                EscapeCsv(s.Lop?.TenLop ?? ""),
                EscapeCsv(s.Lop?.Khoa?.TenKhoa ?? ""),
                s.DiemTrungBinh.ToString("0.00", CultureInfo.InvariantCulture),
                s.DiemHe4.ToString("0.0", CultureInfo.InvariantCulture),
                EscapeCsv(s.DiemChu),
                EscapeCsv(s.HocLuc)
            ));
        }

        // UTF-8 with BOM so Microsoft Excel opens Vietnamese characters cleanly
        var preamble = Encoding.UTF8.GetPreamble();
        var bodyBytes = Encoding.UTF8.GetBytes(sb.ToString());
        var result = new byte[preamble.Length + bodyBytes.Length];
        Buffer.BlockCopy(preamble, 0, result, 0, preamble.Length);
        Buffer.BlockCopy(bodyBytes, 0, result, preamble.Length, bodyBytes.Length);
        return result;
    }

    public static string EscapeCsv(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        if (value[0] is '=' or '+' or '-' or '@' or '\t' or '\r')
        {
            value = "'" + value;
        }

        if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
        {
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }

        return value;
    }
}
