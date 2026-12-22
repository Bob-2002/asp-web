using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using QuanLySinhVien.Data;
using QuanLySinhVien.Helpers;
using QuanLySinhVien.Models;
using QuanLySinhVien.ViewModels;

namespace QuanLySinhVien.Services;

public class SinhVienService : ISinhVienService
{
    private readonly QuanLySinhVienDbContext _context;

    public SinhVienService(QuanLySinhVienDbContext context)
    {
        _context = context;
    }

    public async Task<SinhVienIndexViewModel> GetIndexViewModelAsync(
        string? searchTerm,
        int? khoaId,
        int? lopId,
        int pageNumber,
        string? hocLuc,
        string? sortBy,
        int pageSize = 10)
    {
        if (pageNumber < 1)
        {
            pageNumber = 1;
        }

        var query = BuildFilteredStudentQuery(searchTerm, khoaId, lopId, hocLuc, sortBy);
        var paginatedStudents = await PaginatedList<SinhVien>.CreateAsync(query.AsNoTracking(), pageNumber, pageSize);

        var khoas = await _context.Khoas.AsNoTracking().OrderBy(k => k.TenKhoa).ToListAsync();

        var lopsQuery = _context.Lops.AsNoTracking().AsQueryable();
        if (khoaId.HasValue && khoaId.Value > 0)
        {
            lopsQuery = lopsQuery.Where(l => l.KhoaId == khoaId.Value);
        }
        var lops = await lopsQuery.OrderBy(l => l.TenLop).ToListAsync();

        var hocLucOptions = new[]
        {
            new { Value = "hoc-bong", Text = "Đạt học bổng (GPA >= 8.5)" },
            new { Value = "canh-bao", Text = "Cảnh báo học vụ (GPA < 5.0)" },
            new { Value = "xuat-sac", Text = "Xuất sắc (9.0 - 10.0)" },
            new { Value = "gioi", Text = "Giỏi (8.0 - 8.9)" },
            new { Value = "kha", Text = "Khá (6.5 - 7.9)" },
            new { Value = "trung-binh", Text = "Trung bình (5.0 - 6.4)" },
            new { Value = "yeu", Text = "Yếu (< 5.0)" }
        };

        var sortOptions = new[]
        {
            new { Value = "masv", Text = "Mã SV (A-Z)" },
            new { Value = "hoten", Text = "Họ tên (A-Z)" },
            new { Value = "gpa_desc", Text = "Điểm TB (Cao đến thấp)" },
            new { Value = "gpa_asc", Text = "Điểm TB (Thấp đến cao)" }
        };

        return new SinhVienIndexViewModel
        {
            Students = paginatedStudents,
            SearchTerm = searchTerm,
            KhoaId = khoaId,
            LopId = lopId,
            HocLuc = hocLuc,
            SortBy = sortBy,
            KhoaList = new SelectList(khoas, "Id", "TenKhoa", khoaId),
            LopList = new SelectList(lops, "Id", "TenLop", lopId),
            HocLucList = new SelectList(hocLucOptions, "Value", "Text", hocLuc),
            SortByList = new SelectList(sortOptions, "Value", "Text", sortBy),
            TotalCount = paginatedStudents.TotalCount
        };
    }

    public async Task<List<SinhVien>> GetFilteredStudentsAsync(
        string? searchTerm,
        int? khoaId,
        int? lopId,
        string? hocLuc,
        string? sortBy)
    {
        return await BuildFilteredStudentQuery(searchTerm, khoaId, lopId, hocLuc, sortBy)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<List<LopOptionDto>> GetLopsByKhoaAsync(int? khoaId)
    {
        var query = _context.Lops.AsNoTracking().AsQueryable();
        if (khoaId.HasValue && khoaId.Value > 0)
        {
            query = query.Where(l => l.KhoaId == khoaId.Value);
        }

        return await query
            .OrderBy(l => l.TenLop)
            .Select(l => new LopOptionDto(l.Id, l.TenLop))
            .ToListAsync();
    }

    public async Task<SelectList> GetLopSelectListAsync(object? selectedLopId = null)
    {
        var lops = await _context.Lops
            .AsNoTracking()
            .OrderBy(l => l.TenLop)
            .ToListAsync();

        return new SelectList(lops, "Id", "TenLop", selectedLopId);
    }

    public async Task<SinhVien?> GetDetailsAsync(int id)
    {
        return await _context.SinhViens
            .Include(s => s.Lop)
                .ThenInclude(l => l!.Khoa)
            .FirstOrDefaultAsync(m => m.Id == id);
    }

    public async Task<SinhVien?> GetByIdAsync(int id)
    {
        return await _context.SinhViens.FindAsync(id);
    }

    public async Task<bool> MaSVExistsAsync(string maSV, int? excludeId = null)
    {
        var normalized = maSV.Trim().ToUpper();
        return await _context.SinhViens.AnyAsync(s =>
            s.MaSV.ToUpper() == normalized && (!excludeId.HasValue || s.Id != excludeId.Value));
    }

    public async Task<bool> EmailExistsAsync(string email, int? excludeId = null)
    {
        var normalized = email.Trim().ToUpper();
        return await _context.SinhViens.AnyAsync(s =>
            s.Email.ToUpper() == normalized && (!excludeId.HasValue || s.Id != excludeId.Value));
    }

    public async Task<bool> LopExistsAsync(int lopId)
    {
        return lopId > 0 && await _context.Lops.AnyAsync(l => l.Id == lopId);
    }

    public async Task<bool> ExistsAsync(int id)
    {
        return await _context.SinhViens.AnyAsync(s => s.Id == id);
    }

    public async Task<SinhVien> CreateAsync(SinhVienFormViewModel model, string? resolvedAvatarPath)
    {
        var entity = new SinhVien
        {
            MaSV = model.MaSV.Trim(),
            HoTen = model.HoTen.Trim(),
            NgaySinh = model.NgaySinh,
            GioiTinh = model.GioiTinh,
            Email = model.Email.Trim(),
            SoDienThoai = model.SoDienThoai,
            DiaChi = model.DiaChi,
            DiemTrungBinh = model.DiemTrungBinh,
            LopId = model.LopId,
            HinhAnh = resolvedAvatarPath,
            NgayTao = DateTime.UtcNow
        };

        _context.SinhViens.Add(entity);
        await _context.SaveChangesAsync();
        return entity;
    }

    public async Task<(bool Found, string? OldAvatarPath)> UpdateAsync(
        int id,
        SinhVienFormViewModel model,
        string? resolvedAvatarPath)
    {
        var existing = await _context.SinhViens.FirstOrDefaultAsync(s => s.Id == id);
        if (existing == null)
        {
            return (false, null);
        }

        var oldAvatarPath = existing.HinhAnh;

        existing.MaSV = model.MaSV.Trim();
        existing.HoTen = model.HoTen.Trim();
        existing.NgaySinh = model.NgaySinh;
        existing.GioiTinh = model.GioiTinh;
        existing.Email = model.Email.Trim();
        existing.SoDienThoai = model.SoDienThoai;
        existing.DiaChi = model.DiaChi;
        existing.DiemTrungBinh = model.DiemTrungBinh;
        existing.LopId = model.LopId;
        existing.HinhAnh = resolvedAvatarPath;
        existing.NgayCapNhat = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return (true, oldAvatarPath);
    }

    public async Task<(bool Deleted, string? OldAvatarPath)> DeleteAsync(int id)
    {
        var existing = await _context.SinhViens.FindAsync(id);
        if (existing == null)
        {
            return (false, null);
        }

        var oldAvatarPath = existing.HinhAnh;
        _context.SinhViens.Remove(existing);
        await _context.SaveChangesAsync();
        return (true, oldAvatarPath);
    }

    private IQueryable<SinhVien> BuildFilteredStudentQuery(
        string? searchTerm,
        int? khoaId,
        int? lopId,
        string? hocLuc,
        string? sortBy)
    {
        var query = _context.SinhViens
            .Include(s => s.Lop)
                .ThenInclude(l => l!.Khoa)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            query = query.Where(s => s.MaSV.ToLower().Contains(term) || s.HoTen.ToLower().Contains(term));
        }

        if (khoaId.HasValue && khoaId.Value > 0)
        {
            query = query.Where(s => s.Lop != null && s.Lop.KhoaId == khoaId.Value);
        }

        if (lopId.HasValue && lopId.Value > 0)
        {
            query = query.Where(s => s.LopId == lopId.Value);
        }

        if (!string.IsNullOrWhiteSpace(hocLuc))
        {
            query = hocLuc.Trim().ToLowerInvariant() switch
            {
                "hoc-bong" => query.Where(s => s.DiemTrungBinh >= 8.5),
                "canh-bao" => query.Where(s => s.DiemTrungBinh < 5.0),
                "xuat-sac" => query.Where(s => s.DiemTrungBinh >= 9.0),
                "gioi" => query.Where(s => s.DiemTrungBinh >= 8.0 && s.DiemTrungBinh < 9.0),
                "kha" => query.Where(s => s.DiemTrungBinh >= 6.5 && s.DiemTrungBinh < 8.0),
                "trung-binh" => query.Where(s => s.DiemTrungBinh >= 5.0 && s.DiemTrungBinh < 6.5),
                "yeu" => query.Where(s => s.DiemTrungBinh < 5.0),
                _ => query
            };
        }

        query = (sortBy?.Trim().ToLowerInvariant()) switch
        {
            "hoten" => query.OrderBy(s => s.HoTen).ThenBy(s => s.MaSV),
            "gpa_desc" => query.OrderByDescending(s => s.DiemTrungBinh).ThenBy(s => s.MaSV),
            "gpa_asc" => query.OrderBy(s => s.DiemTrungBinh).ThenBy(s => s.MaSV),
            _ => query.OrderBy(s => s.MaSV)
        };

        return query;
    }
}
