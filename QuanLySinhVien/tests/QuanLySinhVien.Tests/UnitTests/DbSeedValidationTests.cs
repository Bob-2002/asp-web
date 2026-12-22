using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using QuanLySinhVien.Data;
using QuanLySinhVien.Helpers;
using QuanLySinhVien.Models;
using Xunit;

namespace QuanLySinhVien.Tests.UnitTests;

public class DbSeedValidationTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<QuanLySinhVienDbContext> _options;

    public DbSeedValidationTests()
    {
        // Use an isolated SQLite in-memory database per test run
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        _options = new DbContextOptionsBuilder<QuanLySinhVienDbContext>()
            .UseSqlite(_connection)
            .Options;
    }

    public void Dispose()
    {
        _connection.Dispose();
    }

    [Fact]
    public async Task DbInitializer_SeedsExact18Students_WithValidGradingProperties()
    {
        // Arrange & Act
        using (var context = new QuanLySinhVienDbContext(_options))
        {
            await DbInitializer.InitializeAsync(context);
        }

        // Assert
        using (var context = new QuanLySinhVienDbContext(_options))
        {
            var students = await context.SinhViens
                .Include(s => s.Lop)
                .ThenInclude(l => l!.Khoa)
                .OrderBy(s => s.MaSV)
                .ToListAsync();

            Assert.Equal(18, students.Count);

            // Verify each student individually
            foreach (var sv in students)
            {
                Assert.True(sv.Id > 0, $"Student {sv.MaSV} must have positive ID");
                Assert.StartsWith("SV", sv.MaSV);
                Assert.False(string.IsNullOrWhiteSpace(sv.HoTen), $"Student {sv.MaSV} must have non-empty name");
                Assert.Contains("@", sv.Email);
                Assert.InRange(sv.DiemTrungBinh, 0.0, 10.0);

                // Computed grading logic
                var expectedHocLuc = AcademicGradeHelper.GetHocLuc(sv.DiemTrungBinh);
                var expectedBadge = AcademicGradeHelper.GetBadgeClass(sv.DiemTrungBinh);
                var expectedHe4 = AcademicGradeHelper.GetDiemHe4(sv.DiemTrungBinh);
                var expectedDiemChu = AcademicGradeHelper.GetDiemChu(sv.DiemTrungBinh);

                Assert.Equal(expectedHocLuc, sv.HocLuc);
                Assert.Equal(expectedBadge, sv.HocLucBadgeClass);
                Assert.Equal(expectedHe4, sv.DiemHe4);
                Assert.Equal(expectedDiemChu, sv.DiemChu);

                // Relational integrity
                Assert.NotNull(sv.Lop);
                Assert.NotNull(sv.Lop.Khoa);
                Assert.Equal(sv.LopId, sv.Lop.Id);
            }

            // Verify 5 tiers distribution
            var xuatSac = students.Where(s => s.HocLuc == "Xuất sắc").ToList();
            var gioi = students.Where(s => s.HocLuc == "Giỏi").ToList();
            var kha = students.Where(s => s.HocLuc == "Khá").ToList();
            var trungBinh = students.Where(s => s.HocLuc == "Trung bình").ToList();
            var yeu = students.Where(s => s.HocLuc == "Yếu").ToList();

            Assert.Equal(3, xuatSac.Count);
            Assert.Equal(4, gioi.Count);
            Assert.Equal(5, kha.Count);
            Assert.Equal(4, trungBinh.Count);
            Assert.Equal(2, yeu.Count);

            // Specific student sanity checks
            Assert.Contains(xuatSac, s => s.MaSV == "SV001" && s.DiemTrungBinh == 9.35 && s.HocLucBadgeClass == "badge bg-success");
            Assert.Contains(xuatSac, s => s.MaSV == "SV002" && s.DiemTrungBinh == 9.10 && s.HocLucBadgeClass == "badge bg-success");
            Assert.Contains(xuatSac, s => s.MaSV == "SV003" && s.DiemTrungBinh == 9.60 && s.HocLucBadgeClass == "badge bg-success");

            Assert.Contains(gioi, s => s.MaSV == "SV004" && s.DiemTrungBinh == 8.75 && s.HocLucBadgeClass == "badge bg-primary");
            Assert.Contains(gioi, s => s.MaSV == "SV007" && s.DiemTrungBinh == 8.65 && s.HocLucBadgeClass == "badge bg-primary");

            Assert.Contains(kha, s => s.MaSV == "SV008" && s.DiemTrungBinh == 7.80 && s.HocLucBadgeClass == "badge bg-info text-dark");
            Assert.Contains(kha, s => s.MaSV == "SV012" && s.DiemTrungBinh == 6.60 && s.HocLucBadgeClass == "badge bg-info text-dark");

            Assert.Contains(trungBinh, s => s.MaSV == "SV013" && s.DiemTrungBinh == 5.85 && s.HocLucBadgeClass == "badge bg-warning text-dark");
            Assert.Contains(trungBinh, s => s.MaSV == "SV016" && s.DiemTrungBinh == 5.15 && s.HocLucBadgeClass == "badge bg-warning text-dark");

            Assert.Contains(yeu, s => s.MaSV == "SV017" && s.DiemTrungBinh == 4.20 && s.HocLucBadgeClass == "badge bg-danger");
            Assert.Contains(yeu, s => s.MaSV == "SV018" && s.DiemTrungBinh == 3.80 && s.HocLucBadgeClass == "badge bg-danger");
        }
    }

    [Fact]
    public async Task ExistingPhysicalSqliteDatabase_HasAll18Students_MatchingGradingAndBadges()
    {
        // Find solution directory containing QuanLySinhVien.sln
        var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "QuanLySinhVien.sln")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        var dbPath = Path.Combine(dir.FullName, "QuanLySinhVien.db");
        Assert.True(File.Exists(dbPath), $"Physical database file must exist at {dbPath}");

        var options = new DbContextOptionsBuilder<QuanLySinhVienDbContext>()
            .UseSqlite($"Data Source={dbPath}")
            .Options;

        using var context = new QuanLySinhVienDbContext(options);
        var count = await context.SinhViens.CountAsync();
        Assert.Equal(18, count);

            var students = await context.SinhViens.ToListAsync();
            foreach (var sv in students)
            {
                Assert.Equal(AcademicGradeHelper.GetHocLuc(sv.DiemTrungBinh), sv.HocLuc);
                Assert.Equal(AcademicGradeHelper.GetBadgeClass(sv.DiemTrungBinh), sv.HocLucBadgeClass);
                Assert.Equal(AcademicGradeHelper.GetDiemHe4(sv.DiemTrungBinh), sv.DiemHe4);
            }
    }
}
