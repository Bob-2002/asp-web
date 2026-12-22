using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using QuanLySinhVien.Controllers;
using QuanLySinhVien.Data;
using QuanLySinhVien.Models;
using QuanLySinhVien.Services;
using QuanLySinhVien.ViewModels;
using Xunit;

namespace QuanLySinhVien.Tests.UnitTests;

public class DashboardControllerTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<QuanLySinhVienDbContext> _options;

    public DashboardControllerTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        _options = new DbContextOptionsBuilder<QuanLySinhVienDbContext>()
            .UseSqlite(_connection)
            .Options;

        using var context = new QuanLySinhVienDbContext(_options);
        DbInitializer.InitializeAsync(context).GetAwaiter().GetResult();
    }

    public void Dispose()
    {
        _connection.Dispose();
    }

    [Fact]
    public async Task Dashboard_Index_ReturnsViewResultWithDashboardViewModel()
    {
        // Arrange
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = new HomeController(new DashboardService(context), NullLogger<HomeController>.Instance);

        // Act
        var result = await controller.Index();

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<DashboardViewModel>(viewResult.Model);
        Assert.NotNull(model);
    }

    [Fact]
    public async Task Dashboard_KpiMetrics_MatchActualDatabaseState()
    {
        // Arrange
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = new HomeController(new DashboardService(context), NullLogger<HomeController>.Instance);

        var expectedStudentCount = await context.SinhViens.CountAsync();
        var expectedFacultyCount = await context.Khoas.CountAsync();
        var expectedClassCount = await context.Lops.CountAsync();

        // Act
        var result = await controller.Index();

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<DashboardViewModel>(viewResult.Model);

        Assert.Equal(expectedStudentCount, model.TotalStudents);
        Assert.Equal(expectedFacultyCount, model.TotalFaculties);
        Assert.Equal(expectedClassCount, model.TotalClasses);
        Assert.Equal(18, model.TotalStudents);
        Assert.Equal(4, model.TotalFaculties);
        Assert.Equal(5, model.TotalClasses);
    }

    [Fact]
    public async Task Dashboard_AverageGpa_ComputesAccurateSchoolWideAverage()
    {
        // Arrange
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = new HomeController(new DashboardService(context), NullLogger<HomeController>.Instance);

        var allGpas = await context.SinhViens.Select(s => s.DiemTrungBinh).ToListAsync();
        var expectedAvgGpa = Math.Round(allGpas.Average(), 2);

        // Act
        var result = await controller.Index();

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<DashboardViewModel>(viewResult.Model);

        Assert.Equal(expectedAvgGpa, model.AverageGpa);
        Assert.True(model.AverageGpa > 0.0 && model.AverageGpa <= 10.0);
    }

    [Fact]
    public async Task Dashboard_GradeDistribution_CountsSumExactlyToTotalStudents()
    {
        // Arrange
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = new HomeController(new DashboardService(context), NullLogger<HomeController>.Instance);

        // Act
        var result = await controller.Index();

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<DashboardViewModel>(viewResult.Model);

        Assert.NotNull(model.GradeDistribution);
        Assert.Equal(5, model.GradeDistribution.Count);

        // Verify the sum of counts equals total students exactly
        var sumOfCounts = model.GradeDistribution.Sum(g => g.Count);
        Assert.Equal(model.TotalStudents, sumOfCounts);
        Assert.Equal(18, sumOfCounts);

        // Verify individual tier counts based on seed data
        var xuatSac = model.GradeDistribution.Single(g => g.Classification == "Xuất sắc");
        var gioi = model.GradeDistribution.Single(g => g.Classification == "Giỏi");
        var kha = model.GradeDistribution.Single(g => g.Classification == "Khá");
        var trungBinh = model.GradeDistribution.Single(g => g.Classification == "Trung bình");
        var yeu = model.GradeDistribution.Single(g => g.Classification == "Yếu");

        Assert.Equal(3, xuatSac.Count);
        Assert.Equal(4, gioi.Count);
        Assert.Equal(5, kha.Count);
        Assert.Equal(4, trungBinh.Count);
        Assert.Equal(2, yeu.Count);

        // Verify GpaRange labels
        Assert.Equal("9.0 - 10.0", xuatSac.GpaRange);
        Assert.Equal("8.0 - 8.9", gioi.GpaRange);
        Assert.Equal("6.5 - 7.9", kha.GpaRange);
        Assert.Equal("5.0 - 6.4", trungBinh.GpaRange);
        Assert.Equal("< 5.0", yeu.GpaRange);

        // Verify ColorHex codes
        Assert.Equal("#198754", xuatSac.ColorHex);
        Assert.Equal("#0d6efd", gioi.ColorHex);
        Assert.Equal("#0dcaf0", kha.ColorHex);
        Assert.Equal("#ffc107", trungBinh.ColorHex);
        Assert.Equal("#dc3545", yeu.ColorHex);

        // Verify BadgeClass
        Assert.Equal("bg-success", xuatSac.BadgeClass);
        Assert.Equal("bg-primary", gioi.BadgeClass);
        Assert.Equal("bg-info text-dark", kha.BadgeClass);
        Assert.Equal("bg-warning text-dark", trungBinh.BadgeClass);
        Assert.Equal("bg-danger", yeu.BadgeClass);

        // Verify percentage calculation
        foreach (var item in model.GradeDistribution)
        {
            var expectedPercentage = Math.Round((item.Count * 100.0) / model.TotalStudents, 2);
            Assert.Equal(expectedPercentage, item.Percentage);
        }

        var sumPercentages = model.GradeDistribution.Sum(g => g.Percentage);
        Assert.InRange(sumPercentages, 99.9, 100.1);
    }

    [Fact]
    public async Task Dashboard_Top5Students_SelectedInStrictDescendingOrder()
    {
        // Arrange
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = new HomeController(new DashboardService(context), NullLogger<HomeController>.Instance);

        // Act
        var result = await controller.Index();

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<DashboardViewModel>(viewResult.Model);

        Assert.NotNull(model.TopStudents);
        Assert.Equal(5, model.TopStudents.Count);

        // Verify descending order of GPA
        for (int i = 0; i < model.TopStudents.Count - 1; i++)
        {
            Assert.True(
                model.TopStudents[i].DiemTrungBinh >= model.TopStudents[i + 1].DiemTrungBinh,
                $"Student at rank {i + 1} ({model.TopStudents[i].DiemTrungBinh}) must have GPA >= student at rank {i + 2} ({model.TopStudents[i + 1].DiemTrungBinh})"
            );
        }

        // Verify seeded top students
        Assert.Equal("SV003", model.TopStudents[0].MaSV);
        Assert.Equal(9.60, model.TopStudents[0].DiemTrungBinh);

        Assert.Equal("SV001", model.TopStudents[1].MaSV);
        Assert.Equal(9.35, model.TopStudents[1].DiemTrungBinh);

        Assert.Equal("SV002", model.TopStudents[2].MaSV);
        Assert.Equal(9.10, model.TopStudents[2].DiemTrungBinh);

        Assert.Equal("SV004", model.TopStudents[3].MaSV);
        Assert.Equal(8.75, model.TopStudents[3].DiemTrungBinh);

        Assert.Equal("SV007", model.TopStudents[4].MaSV);
        Assert.Equal(8.65, model.TopStudents[4].DiemTrungBinh);

        // Verify relational navigation properties are loaded
        foreach (var student in model.TopStudents)
        {
            Assert.NotNull(student.Lop);
            Assert.False(string.IsNullOrWhiteSpace(student.Lop.TenLop));
            Assert.NotNull(student.Lop.Khoa);
            Assert.False(string.IsNullOrWhiteSpace(student.Lop.Khoa.TenKhoa));
        }
    }

    [Fact]
    public async Task Dashboard_FacultyStats_MatchesClassAndStudentAggregations()
    {
        // Arrange
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = new HomeController(new DashboardService(context), NullLogger<HomeController>.Instance);

        // Act
        var result = await controller.Index();

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<DashboardViewModel>(viewResult.Model);

        Assert.NotNull(model.FacultyStats);
        Assert.Equal(4, model.FacultyStats.Count);

        // Verify class count sum and student count sum
        Assert.Equal(model.TotalClasses, model.FacultyStats.Sum(f => f.ClassCount));
        Assert.Equal(model.TotalStudents, model.FacultyStats.Sum(f => f.StudentCount));

        // Verify specific faculties matching actual database counts
        var cntt = model.FacultyStats.Single(f => f.MaKhoa == "CNTT");
        Assert.Equal("Khoa Công nghệ Thông tin", cntt.TenKhoa);
        Assert.Equal(2, cntt.ClassCount);
        Assert.Equal(9, cntt.StudentCount);

        var ktkd = model.FacultyStats.Single(f => f.MaKhoa == "KTKD");
        Assert.Equal("Khoa Kinh tế & Quản trị Kinh doanh", ktkd.TenKhoa);
        Assert.Equal(2, ktkd.ClassCount);
        Assert.Equal(6, ktkd.StudentCount);

        var nnvh = model.FacultyStats.Single(f => f.MaKhoa == "NNVH");
        Assert.Equal("Khoa Ngoại ngữ & Văn hóa Quốc tế", nnvh.TenKhoa);
        Assert.Equal(1, nnvh.ClassCount);
        Assert.Equal(3, nnvh.StudentCount);

        var dtvt = model.FacultyStats.Single(f => f.MaKhoa == "DTVT");
        Assert.Equal("Khoa Điện tử - Viễn thông", dtvt.TenKhoa);
        Assert.Equal(0, dtvt.ClassCount);
        Assert.Equal(0, dtvt.StudentCount);
    }

    [Fact]
    public async Task Dashboard_EmptyDatabase_HandlesSafelyWithoutExceptions()
    {
        // Arrange: Create a clean empty in-memory database
        using var emptyConnection = new SqliteConnection("DataSource=:memory:");
        emptyConnection.Open();

        var emptyOptions = new DbContextOptionsBuilder<QuanLySinhVienDbContext>()
            .UseSqlite(emptyConnection)
            .Options;

        using (var emptyContext = new QuanLySinhVienDbContext(emptyOptions))
        {
            emptyContext.Database.Migrate();
        }

        using (var emptyContext = new QuanLySinhVienDbContext(emptyOptions))
        {
            var controller = new HomeController(new DashboardService(emptyContext), NullLogger<HomeController>.Instance);

            // Act
            var result = await controller.Index();

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            var model = Assert.IsType<DashboardViewModel>(viewResult.Model);

            Assert.Equal(0, model.TotalStudents);
            Assert.Equal(0, model.TotalFaculties);
            Assert.Equal(0, model.TotalClasses);
            Assert.Equal(0.0, model.AverageGpa);

            Assert.Equal(5, model.GradeDistribution.Count);
            foreach (var grade in model.GradeDistribution)
            {
                Assert.Equal(0, grade.Count);
                Assert.Equal(0.0, grade.Percentage);
            }

            Assert.Empty(model.TopStudents);
            Assert.Empty(model.FacultyStats);
        }
    }

    [Fact]
    public async Task Dashboard_DynamicUpdates_RecalculatesAccuratelyWhenDataChanges()
    {
        // Arrange
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = new HomeController(new DashboardService(context), NullLogger<HomeController>.Instance);

        // Add a superstar student with 10.0 GPA
        var firstClass = await context.Lops.FirstAsync();
        var superstar = new SinhVien
        {
            MaSV = "SV999",
            HoTen = "Nguyễn Thủ Khoa",
            NgaySinh = new DateTime(2004, 1, 1),
            GioiTinh = "Nam",
            Email = "thukhoa@qlsv.edu.vn",
            DiemTrungBinh = 10.0,
            LopId = firstClass.Id
        };
        await context.SinhViens.AddAsync(superstar);
        await context.SaveChangesAsync();

        // Act
        var result = await controller.Index();

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<DashboardViewModel>(viewResult.Model);

        Assert.Equal(19, model.TotalStudents);
        Assert.Equal(4, model.GradeDistribution.Single(g => g.Classification == "Xuất sắc").Count);
        Assert.Equal(19, model.GradeDistribution.Sum(g => g.Count));

        // The top student must now be SV999 with GPA 10.0
        Assert.Equal("SV999", model.TopStudents[0].MaSV);
        Assert.Equal(10.0, model.TopStudents[0].DiemTrungBinh);
    }

    [Fact]
    public void Dashboard_HomeController_HasAuthorizeAttribute()
    {
        // Verify class level security attribute
        var authorizeAttr = typeof(HomeController).GetCustomAttribute<AuthorizeAttribute>(inherit: true);
        Assert.NotNull(authorizeAttr);
    }

    [Fact]
    public void Dashboard_Privacy_And_Error_ActionsReturnViewResult()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = new HomeController(new DashboardService(context), NullLogger<HomeController>.Instance)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext()
            }
        };

        var privacyResult = controller.Privacy();
        Assert.IsType<ViewResult>(privacyResult);

        var errorResult = controller.Error();
        var errorView = Assert.IsType<ViewResult>(errorResult);
        var errorModel = Assert.IsType<ErrorViewModel>(errorView.Model);
        Assert.NotNull(errorModel);
    }
}
