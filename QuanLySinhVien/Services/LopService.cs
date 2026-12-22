using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using QuanLySinhVien.Data;
using QuanLySinhVien.Models;
using QuanLySinhVien.ViewModels;

namespace QuanLySinhVien.Services;

public class LopService : ILopService
{
    private readonly QuanLySinhVienDbContext _context;

    public LopService(QuanLySinhVienDbContext context)
    {
        _context = context;
    }

    public async Task<List<LopListItemViewModel>> GetAllSummariesAsync()
    {
        // SQL projection: COUNT and AVG computed directly in SQLite without loading SinhVien rows into RAM
        var items = await _context.Lops
            .AsNoTracking()
            .OrderBy(l => l.MaLop)
            .Select(l => new LopListItemViewModel
            {
                Id = l.Id,
                MaLop = l.MaLop,
                TenLop = l.TenLop,
                KhoaId = l.KhoaId,
                TenKhoa = l.Khoa != null ? l.Khoa.TenKhoa : null,
                NienKhoa = l.NienKhoa,
                CoVanHocTap = l.CoVanHocTap,
                SoLuongSinhVien = l.SinhViens.Count(),
                DiemTrungBinhLop = l.SinhViens.Select(s => (double?)s.DiemTrungBinh).Average()
            })
            .ToListAsync();

        foreach (var item in items)
        {
            if (item.DiemTrungBinhLop.HasValue)
            {
                item.DiemTrungBinhLop = Math.Round(item.DiemTrungBinhLop.Value, 2);
            }
        }

        return items;
    }

    public async Task<Lop?> GetDetailsAsync(int id)
    {
        return await _context.Lops
            .Include(l => l.Khoa)
            .Include(l => l.SinhViens)
            .FirstOrDefaultAsync(m => m.Id == id);
    }

    public async Task<Lop?> GetByIdAsync(int id)
    {
        return await _context.Lops.FindAsync(id);
    }

    public async Task<SelectList> GetKhoaSelectListAsync(object? selectedKhoaId = null)
    {
        var khoas = await _context.Khoas
            .AsNoTracking()
            .OrderBy(k => k.TenKhoa)
            .ToListAsync();

        return new SelectList(khoas, "Id", "TenKhoa", selectedKhoaId);
    }

    public async Task<bool> MaLopExistsAsync(string maLop, int? excludeId = null)
    {
        var normalized = maLop.Trim().ToUpper();
        return await _context.Lops.AnyAsync(l =>
            l.MaLop.ToUpper() == normalized && (!excludeId.HasValue || l.Id != excludeId.Value));
    }

    public async Task<bool> HasStudentsAsync(int id)
    {
        return await _context.SinhViens.AnyAsync(s => s.LopId == id);
    }

    public async Task<bool> ExistsAsync(int id)
    {
        return await _context.Lops.AnyAsync(l => l.Id == id);
    }

    public async Task<Lop> CreateAsync(LopFormViewModel model)
    {
        var entity = new Lop
        {
            MaLop = model.MaLop.Trim(),
            TenLop = model.TenLop.Trim(),
            KhoaId = model.KhoaId,
            NienKhoa = model.NienKhoa,
            CoVanHocTap = model.CoVanHocTap
        };

        _context.Lops.Add(entity);
        await _context.SaveChangesAsync();
        return entity;
    }

    public async Task<bool> UpdateAsync(int id, LopFormViewModel model)
    {
        var existing = await _context.Lops.FirstOrDefaultAsync(l => l.Id == id);
        if (existing == null)
        {
            return false;
        }

        existing.MaLop = model.MaLop.Trim();
        existing.TenLop = model.TenLop.Trim();
        existing.KhoaId = model.KhoaId;
        existing.NienKhoa = model.NienKhoa;
        existing.CoVanHocTap = model.CoVanHocTap;

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var existing = await _context.Lops.FindAsync(id);
        if (existing == null)
        {
            return false;
        }

        _context.Lops.Remove(existing);
        await _context.SaveChangesAsync();
        return true;
    }
}
