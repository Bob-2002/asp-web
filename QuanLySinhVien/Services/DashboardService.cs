using Microsoft.EntityFrameworkCore;
using QuanLySinhVien.Data;
using QuanLySinhVien.ViewModels;

namespace QuanLySinhVien.Services;

public class DashboardService : IDashboardService
{
    private readonly QuanLySinhVienDbContext _context;

    public DashboardService(QuanLySinhVienDbContext context)
    {
        _context = context;
    }

    public async Task<DashboardViewModel> GetDashboardAsync()
    {
        // 1. Faculty Statistics breakdown via SQL projection
        var facultyStats = await _context.Khoas
            .AsNoTracking()
            .OrderBy(k => k.TenKhoa)
            .Select(k => new FacultyStatItem
            {
                TenKhoa = k.TenKhoa,
                MaKhoa = k.MaKhoa,
                ClassCount = k.Lops.Count(),
                StudentCount = k.Lops.SelectMany(l => l.SinhViens).Count()
            })
            .ToListAsync();

        var totalFaculties = facultyStats.Count;
        var totalClasses = facultyStats.Sum(f => f.ClassCount);

        // 2. Consolidated student aggregates in a single SQL query
        var studentSummary = await _context.SinhViens
            .AsNoTracking()
            .GroupBy(_ => 1)
            .Select(g => new
            {
                TotalStudents = g.Count(),
                AverageGpa = g.Average(s => s.DiemTrungBinh),
                XuatSacCount = g.Count(s => s.DiemTrungBinh >= 9.0),
                GioiCount = g.Count(s => s.DiemTrungBinh >= 8.0 && s.DiemTrungBinh < 9.0),
                KhaCount = g.Count(s => s.DiemTrungBinh >= 6.5 && s.DiemTrungBinh < 8.0),
                TrungBinhCount = g.Count(s => s.DiemTrungBinh >= 5.0 && s.DiemTrungBinh < 6.5),
                YeuCount = g.Count(s => s.DiemTrungBinh < 5.0),
                ScholarshipCount = g.Count(s => s.DiemTrungBinh >= 8.5),
                MaleCount = g.Count(s => s.GioiTinh == "Nam"),
                FemaleCount = g.Count(s => s.GioiTinh == "Nữ")
            })
            .FirstOrDefaultAsync();

        var totalStudents = studentSummary?.TotalStudents ?? 0;
        var averageGpa = studentSummary != null ? Math.Round(studentSummary.AverageGpa, 2) : 0.0;
        var xuatSacCount = studentSummary?.XuatSacCount ?? 0;
        var gioiCount = studentSummary?.GioiCount ?? 0;
        var khaCount = studentSummary?.KhaCount ?? 0;
        var trungBinhCount = studentSummary?.TrungBinhCount ?? 0;
        var yeuCount = studentSummary?.YeuCount ?? 0;
        var scholarshipCount = studentSummary?.ScholarshipCount ?? 0;
        var warningCount = yeuCount;
        var maleCount = studentSummary?.MaleCount ?? 0;
        var femaleCount = studentSummary?.FemaleCount ?? 0;

        var gradeDistribution = new List<GradeDistributionItem>
        {
            new GradeDistributionItem
            {
                Classification = "Xuất sắc",
                GpaRange = "9.0 - 10.0",
                Count = xuatSacCount,
                Percentage = totalStudents > 0 ? Math.Round((xuatSacCount * 100.0) / totalStudents, 2) : 0.0,
                ColorHex = "#198754",
                BadgeClass = "bg-success"
            },
            new GradeDistributionItem
            {
                Classification = "Giỏi",
                GpaRange = "8.0 - 8.9",
                Count = gioiCount,
                Percentage = totalStudents > 0 ? Math.Round((gioiCount * 100.0) / totalStudents, 2) : 0.0,
                ColorHex = "#0d6efd",
                BadgeClass = "bg-primary"
            },
            new GradeDistributionItem
            {
                Classification = "Khá",
                GpaRange = "6.5 - 7.9",
                Count = khaCount,
                Percentage = totalStudents > 0 ? Math.Round((khaCount * 100.0) / totalStudents, 2) : 0.0,
                ColorHex = "#0dcaf0",
                BadgeClass = "bg-info text-dark"
            },
            new GradeDistributionItem
            {
                Classification = "Trung bình",
                GpaRange = "5.0 - 6.4",
                Count = trungBinhCount,
                Percentage = totalStudents > 0 ? Math.Round((trungBinhCount * 100.0) / totalStudents, 2) : 0.0,
                ColorHex = "#ffc107",
                BadgeClass = "bg-warning text-dark"
            },
            new GradeDistributionItem
            {
                Classification = "Yếu",
                GpaRange = "< 5.0",
                Count = yeuCount,
                Percentage = totalStudents > 0 ? Math.Round((yeuCount * 100.0) / totalStudents, 2) : 0.0,
                ColorHex = "#dc3545",
                BadgeClass = "bg-danger"
            }
        };

        // 3. Top 5 outstanding students
        var topStudents = await _context.SinhViens
            .Include(s => s.Lop)
            .ThenInclude(l => l!.Khoa)
            .AsNoTracking()
            .OrderByDescending(s => s.DiemTrungBinh)
            .ThenBy(s => s.HoTen)
            .Take(5)
            .ToListAsync();

        return new DashboardViewModel
        {
            TotalStudents = totalStudents,
            TotalFaculties = totalFaculties,
            TotalClasses = totalClasses,
            AverageGpa = averageGpa,
            ScholarshipCount = scholarshipCount,
            WarningCount = warningCount,
            MaleCount = maleCount,
            FemaleCount = femaleCount,
            GradeDistribution = gradeDistribution,
            FacultyStats = facultyStats,
            TopStudents = topStudents
        };
    }
}
