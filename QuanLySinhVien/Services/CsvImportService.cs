using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using QuanLySinhVien.Data;
using QuanLySinhVien.Models;
using QuanLySinhVien.ViewModels;

namespace QuanLySinhVien.Services;

public class CsvImportService : ICsvImportService
{
    private const long MaxCsvSizeBytes = 5 * 1024 * 1024;
    private static readonly string[] DateFormats = ["dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd", "yyyy/MM/dd"];

    private readonly QuanLySinhVienDbContext _context;

    public CsvImportService(QuanLySinhVienDbContext context)
    {
        _context = context;
    }

    public byte[] GetImportTemplateCsv()
    {
        var sb = new StringBuilder();
        sb.AppendLine("MaSV,HoTen,NgaySinh,GioiTinh,Email,SoDienThoai,DiaChi,DiemTrungBinh,MaLop");
        sb.AppendLine("SV101,Nguyễn Minh Anh,15/05/2004,Nữ,minhanh.sv101@student.edu.vn,0912345670,\"12 Nguyễn Trãi, Hà Nội\",8.50,CNTT-K20A");

        var preamble = Encoding.UTF8.GetPreamble();
        var bodyBytes = Encoding.UTF8.GetBytes(sb.ToString());
        var result = new byte[preamble.Length + bodyBytes.Length];
        Buffer.BlockCopy(preamble, 0, result, 0, preamble.Length);
        Buffer.BlockCopy(bodyBytes, 0, result, preamble.Length, bodyBytes.Length);
        return result;
    }

    public async Task<CsvImportResultViewModel> ImportStudentsAsync(IFormFile csvFile)
    {
        var result = new CsvImportResultViewModel();

        if (csvFile == null || csvFile.Length == 0)
        {
            result.Errors.Add("Vui lòng chọn tệp CSV để nhập dữ liệu.");
            return result;
        }

        var ext = Path.GetExtension(csvFile.FileName).ToLowerInvariant();
        if (ext != ".csv")
        {
            result.Errors.Add("Chỉ hỗ trợ tệp định dạng .csv.");
            return result;
        }

        if (csvFile.Length > MaxCsvSizeBytes)
        {
            result.Errors.Add("Kích thước tệp CSV tối đa là 5MB.");
            return result;
        }

        // Load lookup tables once for fast validation
        var lopByMaLop = await _context.Lops
            .AsNoTracking()
            .ToDictionaryAsync(l => l.MaLop.Trim().ToUpperInvariant(), l => l.Id);

        var existingMaSVs = new HashSet<string>(
            await _context.SinhViens.AsNoTracking().Select(s => s.MaSV.ToUpper()).ToListAsync(),
            StringComparer.OrdinalIgnoreCase);

        var existingEmails = new HashSet<string>(
            await _context.SinhViens.AsNoTracking().Select(s => s.Email.ToUpper()).ToListAsync(),
            StringComparer.OrdinalIgnoreCase);

        var studentsToInsert = new List<SinhVien>();

        using var reader = new StreamReader(csvFile.OpenReadStream(), Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        int lineNumber = 0;
        string? line;
        while ((line = await reader.ReadLineAsync()) != null)
        {
            lineNumber++;
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var fields = ParseCsvLine(line);

            // Skip header row if detected on line 1
            if (lineNumber == 1 && fields.Count > 0 &&
                (fields[0].Trim().Equals("MaSV", StringComparison.OrdinalIgnoreCase) ||
                 fields[0].Trim().Contains("Mã", StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            if (fields.Count < 9)
            {
                result.FailedCount++;
                result.Errors.Add($"Dòng {lineNumber}: Thiếu cột dữ liệu (cần đủ 9 cột: MaSV, HoTen, NgaySinh, GioiTinh, Email, SoDienThoai, DiaChi, DiemTrungBinh, MaLop).");
                continue;
            }

            var maSV = fields[0].Trim();
            var hoTen = fields[1].Trim();
            var ngaySinhRaw = fields[2].Trim();
            var gioiTinh = fields[3].Trim();
            var email = fields[4].Trim();
            var soDienThoai = string.IsNullOrWhiteSpace(fields[5]) ? null : fields[5].Trim();
            var diaChi = string.IsNullOrWhiteSpace(fields[6]) ? null : fields[6].Trim();
            var gpaRaw = fields[7].Trim().Replace(',', '.');
            var maLop = fields[8].Trim();

            var rowErrors = new List<string>();

            if (!DateTime.TryParseExact(ngaySinhRaw, DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var ngaySinh))
            {
                rowErrors.Add($"Ngày sinh '{ngaySinhRaw}' không đúng định dạng (dd/MM/yyyy hoặc yyyy-MM-dd)");
            }

            if (!double.TryParse(gpaRaw, NumberStyles.Float, CultureInfo.InvariantCulture, out var diemTrungBinh))
            {
                rowErrors.Add($"Điểm TB '{fields[7].Trim()}' không phải số hợp lệ");
            }

            if (!lopByMaLop.TryGetValue(maLop.ToUpperInvariant(), out var lopId))
            {
                rowErrors.Add($"Mã lớp '{maLop}' không tồn tại");
            }

            if (!string.IsNullOrWhiteSpace(maSV) && existingMaSVs.Contains(maSV.ToUpperInvariant()))
            {
                rowErrors.Add($"Mã SV '{maSV}' đã tồn tại");
            }

            if (!string.IsNullOrWhiteSpace(email) && existingEmails.Contains(email.ToUpperInvariant()))
            {
                rowErrors.Add($"Email '{email}' đã tồn tại");
            }

            var candidate = new SinhVien
            {
                MaSV = maSV,
                HoTen = hoTen,
                NgaySinh = ngaySinh,
                GioiTinh = gioiTinh,
                Email = email,
                SoDienThoai = soDienThoai,
                DiaChi = diaChi,
                DiemTrungBinh = diemTrungBinh,
                LopId = lopId,
                NgayTao = DateTime.UtcNow
            };

            // Run model DataAnnotations (BirthDateRange, GioiTinh regex, Email, SoDienThoai, GPA range, etc.)
            var validationResults = new List<ValidationResult>();
            if (!Validator.TryValidateObject(candidate, new ValidationContext(candidate), validationResults, validateAllProperties: true))
            {
                foreach (var vr in validationResults)
                {
                    if (!string.IsNullOrWhiteSpace(vr.ErrorMessage))
                    {
                        rowErrors.Add(vr.ErrorMessage);
                    }
                }
            }

            if (rowErrors.Count > 0)
            {
                result.FailedCount++;
                result.Errors.Add($"Dòng {lineNumber} ({maSV}): {string.Join("; ", rowErrors.Distinct())}.");
                continue;
            }

            existingMaSVs.Add(maSV.ToUpperInvariant());
            existingEmails.Add(email.ToUpperInvariant());
            studentsToInsert.Add(candidate);
        }

        if (studentsToInsert.Count > 0)
        {
            await _context.SinhViens.AddRangeAsync(studentsToInsert);
            await _context.SaveChangesAsync();
            result.ImportedCount = studentsToInsert.Count;
        }

        return result;
    }

    private static List<string> ParseCsvLine(string line)
    {
        var fields = new List<string>();
        var current = new StringBuilder();
        bool inQuotes = false;

        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < line.Length && line[i + 1] == '"')
                    {
                        current.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    current.Append(c);
                }
            }
            else
            {
                if (c == '"')
                {
                    inQuotes = true;
                }
                else if (c == ',')
                {
                    fields.Add(current.ToString());
                    current.Clear();
                }
                else
                {
                    current.Append(c);
                }
            }
        }

        fields.Add(current.ToString());
        return fields;
    }
}
