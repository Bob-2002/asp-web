using Microsoft.EntityFrameworkCore;
using QuanLySinhVien.Data;
using QuanLySinhVien.Models;
using QuanLySinhVien.ViewModels;

namespace QuanLySinhVien.Services;

public class KhoaService : IKhoaService
{
    private readonly QuanLySinhVienDbContext _context;

    public KhoaService(QuanLySinhVienDbContext context)
    {
        _context = context;
    }

    public async Task<List<KhoaListItemViewModel>> GetAllSummariesAsync()
    {
        // SQL projection: COUNT computed directly in SQLite without loading Lop/SinhVien entities into RAM
        return await _context.Khoas
            .AsNoTracking()
            .OrderBy(k => k.MaKhoa)
            .Select(k => new KhoaListItemViewModel
            {
                Id = k.Id,
                MaKhoa = k.MaKhoa,
                TenKhoa = k.TenKhoa,
                MoTa = k.MoTa,
                NgayThanhLap = k.NgayThanhLap,
                Email = k.Email,
                SoDienThoai = k.SoDienThoai,
                SoLuongLop = k.Lops.Count(),
                SoLuongSinhVien = k.Lops.SelectMany(l => l.SinhViens).Count()
            })
            .ToListAsync();
    }

    public async Task<Khoa?> GetDetailsAsync(int id)
    {
        return await _context.Khoas
            .Include(k => k.Lops)
                .ThenInclude(l => l.SinhViens)
            .FirstOrDefaultAsync(m => m.Id == id);
    }

    public async Task<Khoa?> GetByIdAsync(int id)
    {
        return await _context.Khoas.FindAsync(id);
    }

    public async Task<bool> MaKhoaExistsAsync(string maKhoa, int? excludeId = null)
    {
        var normalized = maKhoa.Trim().ToUpper();
        return await _context.Khoas.AnyAsync(k =>
            k.MaKhoa.ToUpper() == normalized && (!excludeId.HasValue || k.Id != excludeId.Value));
    }

    public async Task<bool> HasClassesAsync(int id)
    {
        return await _context.Lops.AnyAsync(l => l.KhoaId == id);
    }

    public async Task<bool> ExistsAsync(int id)
    {
        return await _context.Khoas.AnyAsync(k => k.Id == id);
    }

    public async Task<Khoa> CreateAsync(KhoaFormViewModel model)
    {
        var entity = new Khoa
        {
            MaKhoa = model.MaKhoa.Trim(),
            TenKhoa = model.TenKhoa.Trim(),
            MoTa = model.MoTa,
            NgayThanhLap = model.NgayThanhLap,
            Email = model.Email,
            SoDienThoai = model.SoDienThoai
        };

        _context.Khoas.Add(entity);
        await _context.SaveChangesAsync();
        return entity;
    }

    public async Task<bool> UpdateAsync(int id, KhoaFormViewModel model)
    {
        var existing = await _context.Khoas.FirstOrDefaultAsync(k => k.Id == id);
        if (existing == null)
        {
            return false;
        }

        existing.MaKhoa = model.MaKhoa.Trim();
        existing.TenKhoa = model.TenKhoa.Trim();
        existing.MoTa = model.MoTa;
        existing.NgayThanhLap = model.NgayThanhLap;
        existing.Email = model.Email;
        existing.SoDienThoai = model.SoDienThoai;

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var existing = await _context.Khoas.FindAsync(id);
        if (existing == null)
        {
            return false;
        }

        _context.Khoas.Remove(existing);
        await _context.SaveChangesAsync();
        return true;
    }
}
