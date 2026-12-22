using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging.Abstractions;
using QuanLySinhVien.Controllers;
using QuanLySinhVien.Data;
using QuanLySinhVien.Helpers;
using QuanLySinhVien.Models;
using QuanLySinhVien.Services;
using QuanLySinhVien.ViewModels;
using Xunit;

namespace QuanLySinhVien.Tests.UnitTests;

public class UpgradeFeaturesTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<QuanLySinhVienDbContext> _options;

    public UpgradeFeaturesTests()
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

    [Theory]
    [InlineData("Nguyễn Văn An", "NA")]
    [InlineData("Trần Bình", "TB")]
    [InlineData("Minh", "MI")]
    [InlineData("", "SV")]
    [InlineData(null, "SV")]
    public void AvatarHelper_GetInitials_ReturnsExpectedInitials(string? fullName, string expected)
    {
        var result = AvatarHelper.GetInitials(fullName);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void AvatarHelper_GetColorHex_IsDeterministicAndValidHex()
    {
        var color1 = AvatarHelper.GetColorHex("Nguyễn Văn An");
        var color2 = AvatarHelper.GetColorHex("Nguyễn Văn An");
        Assert.Equal(color1, color2);
        Assert.StartsWith("#", color1);
    }

    [Fact]
    public async Task SinhVienController_Index_FilterByScholarship_ReturnsOnlyGpaAbove85()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = CreateSinhVienControllerWithTempWebRoot(context, Path.GetTempPath());

        var result = await controller.Index(null, null, null, 1, "hoc-bong", null);
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<SinhVienIndexViewModel>(viewResult.Model);

        Assert.NotEmpty(model.Students);
        Assert.All(model.Students, s => Assert.True(s.DiemTrungBinh >= 8.5));
    }

    [Fact]
    public async Task SinhVienController_Index_FilterByWarning_ReturnsOnlyGpaBelow5()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = CreateSinhVienControllerWithTempWebRoot(context, Path.GetTempPath());

        var result = await controller.Index(null, null, null, 1, "canh-bao", null);
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<SinhVienIndexViewModel>(viewResult.Model);

        Assert.NotEmpty(model.Students);
        Assert.All(model.Students, s => Assert.True(s.DiemTrungBinh < 5.0));
    }

    [Fact]
    public async Task SinhVienController_Index_SortByGpaDesc_OrdersDescending()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = CreateSinhVienControllerWithTempWebRoot(context, Path.GetTempPath());

        var result = await controller.Index(null, null, null, 1, null, "gpa_desc");
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<SinhVienIndexViewModel>(viewResult.Model);

        var gpas = model.Students.Select(s => s.DiemTrungBinh).ToList();
        var sorted = gpas.OrderByDescending(x => x).ToList();
        Assert.Equal(sorted, gpas);
    }

    [Fact]
    public async Task SinhVienController_ExportCsv_ReturnsValidUtf8BomCsvFile()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = CreateSinhVienControllerWithTempWebRoot(context, Path.GetTempPath());

        var result = await controller.ExportCsv(hocLuc: "hoc-bong");
        var fileResult = Assert.IsType<FileContentResult>(result);

        Assert.Equal("text/csv; charset=utf-8", fileResult.ContentType);
        Assert.StartsWith("DanhSachSinhVien_", fileResult.FileDownloadName);
        Assert.EndsWith(".csv", fileResult.FileDownloadName);

        // Verify UTF-8 BOM
        var preamble = Encoding.UTF8.GetPreamble();
        Assert.True(fileResult.FileContents.Take(preamble.Length).SequenceEqual(preamble));

        var csvText = Encoding.UTF8.GetString(fileResult.FileContents, preamble.Length, fileResult.FileContents.Length - preamble.Length);
        Assert.Contains("Mã Sinh Viên,Họ và Tên", csvText);
    }

    [Fact]
    public async Task HomeController_Index_ReturnsAcademicAndDemographicInsights()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = new HomeController(new DashboardService(context));

        var result = await controller.Index();
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<DashboardViewModel>(viewResult.Model);

        var expectedScholarship = await context.SinhViens.CountAsync(s => s.DiemTrungBinh >= 8.5);
        var expectedWarning = await context.SinhViens.CountAsync(s => s.DiemTrungBinh < 5.0);
        var expectedMale = await context.SinhViens.CountAsync(s => s.GioiTinh == "Nam");
        var expectedFemale = await context.SinhViens.CountAsync(s => s.GioiTinh == "Nữ");

        Assert.Equal(expectedScholarship, model.ScholarshipCount);
        Assert.Equal(expectedWarning, model.WarningCount);
        Assert.Equal(expectedMale, model.MaleCount);
        Assert.Equal(expectedFemale, model.FemaleCount);
    }

    [Fact]
    public async Task SinhVienController_ExportCsv_NeutralizesFormulaInjection()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var lopId = await context.Lops.Select(l => l.Id).FirstAsync();

        context.SinhViens.AddRange(
            new SinhVien
            {
                MaSV = "=SUM(1,1)",
                HoTen = "@cmd|' /C calc'!A0",
                NgaySinh = new DateTime(2003, 1, 1),
                GioiTinh = "Nam",
                Email = "csv1@qlsv.edu.vn",
                SoDienThoai = "+84912345678",
                DiemTrungBinh = 8.0,
                LopId = lopId
            },
            new SinhVien
            {
                MaSV = "-1+1",
                HoTen = "\t=HYPERLINK(\"http://evil\")",
                NgaySinh = new DateTime(2003, 1, 1),
                GioiTinh = "Nữ",
                Email = "csv2@qlsv.edu.vn",
                DiemTrungBinh = 7.5,
                LopId = lopId
            });
        await context.SaveChangesAsync();

        var controller = CreateSinhVienControllerWithTempWebRoot(context, Path.GetTempPath());
        var result = await controller.ExportCsv();
        var fileResult = Assert.IsType<FileContentResult>(result);

        var preamble = Encoding.UTF8.GetPreamble();
        var csvText = Encoding.UTF8.GetString(fileResult.FileContents, preamble.Length, fileResult.FileContents.Length - preamble.Length);

        Assert.Contains("\"'=SUM(1,1)\"", csvText);
        Assert.Contains("'@cmd|' /C calc'!A0", csvText);
        Assert.Contains("'+84912345678", csvText);
        Assert.Contains("'-1+1", csvText);
        Assert.Contains("'\t=HYPERLINK(\"\"http://evil\"\")", csvText);
    }

    [Fact]
    public async Task SinhVienController_Create_InvalidModel_DoesNotWriteOrphanAvatarFile()
    {
        var tempWebRoot = Path.Combine(Path.GetTempPath(), $"qlsv_test_wwwroot_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempWebRoot);
        try
        {
            using var context = new QuanLySinhVienDbContext(_options);
            var existing = await context.SinhViens.FirstAsync();
            var controller = CreateSinhVienControllerWithTempWebRoot(context, tempWebRoot);

            // Valid PNG magic bytes, but duplicate MaSV causes validation failure
            var pngBytes = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D };
            using var ms = new MemoryStream(pngBytes);
            IFormFile avatarFile = new FormFile(ms, 0, pngBytes.Length, "avatarFile", "avatar.png");

            var duplicateStudent = new SinhVienFormViewModel
            {
                MaSV = existing.MaSV, // duplicate!
                HoTen = "Test Duplicate",
                NgaySinh = new DateTime(2003, 5, 10),
                GioiTinh = "Nam",
                Email = "unique_orphan_test@qlsv.edu.vn",
                DiemTrungBinh = 8.0,
                LopId = existing.LopId
            };

            var result = await controller.Create(duplicateStudent, avatarFile);

            Assert.IsType<ViewResult>(result);
            Assert.False(controller.ModelState.IsValid);
            var avatarsDir = Path.Combine(tempWebRoot, "uploads", "avatars");
            Assert.True(!Directory.Exists(avatarsDir) || Directory.GetFiles(avatarsDir).Length == 0);
        }
        finally
        {
            if (Directory.Exists(tempWebRoot))
            {
                Directory.Delete(tempWebRoot, recursive: true);
            }
        }
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("data:text/html,<script>alert(1)</script>")]
    [InlineData("ftp://example.com/a.png")]
    [InlineData("/uploads/../appsettings.json")]
    [InlineData("not-a-valid-url")]
    public async Task SinhVienController_Create_RejectsInvalidAvatarUrl(string badUrl)
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var lopId = await context.Lops.Select(l => l.Id).FirstAsync();
        var controller = CreateSinhVienControllerWithTempWebRoot(context, Path.GetTempPath());

        var student = new SinhVienFormViewModel
        {
            MaSV = "SV991",
            HoTen = "Test Bad Url",
            NgaySinh = new DateTime(2003, 5, 10),
            GioiTinh = "Nam",
            Email = "badurl@qlsv.edu.vn",
            DiemTrungBinh = 8.0,
            LopId = lopId,
            HinhAnh = badUrl
        };

        var result = await controller.Create(student);

        Assert.IsType<ViewResult>(result);
        Assert.True(controller.ModelState.ContainsKey(nameof(SinhVien.HinhAnh)));
    }

    [Fact]
    public async Task SinhVienController_Create_RejectsFakeImageMagicBytes()
    {
        var tempWebRoot = Path.Combine(Path.GetTempPath(), $"qlsv_test_wwwroot_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempWebRoot);
        try
        {
            using var context = new QuanLySinhVienDbContext(_options);
            var lopId = await context.Lops.Select(l => l.Id).FirstAsync();
            var controller = CreateSinhVienControllerWithTempWebRoot(context, tempWebRoot);

            var fakeBytes = Encoding.UTF8.GetBytes("<html>not a png</html>");
            using var ms = new MemoryStream(fakeBytes);
            IFormFile fakeFile = new FormFile(ms, 0, fakeBytes.Length, "avatarFile", "fake.png");

            var student = new SinhVienFormViewModel
            {
                MaSV = "SV992",
                HoTen = "Test Fake Image",
                NgaySinh = new DateTime(2003, 5, 10),
                GioiTinh = "Nam",
                Email = "fakeimg@qlsv.edu.vn",
                DiemTrungBinh = 8.0,
                LopId = lopId
            };

            var result = await controller.Create(student, fakeFile);

            Assert.IsType<ViewResult>(result);
            Assert.True(controller.ModelState.ContainsKey(nameof(SinhVien.HinhAnh)));
            var avatarsDir = Path.Combine(tempWebRoot, "uploads", "avatars");
            Assert.True(!Directory.Exists(avatarsDir) || Directory.GetFiles(avatarsDir).Length == 0);
        }
        finally
        {
            if (Directory.Exists(tempWebRoot))
            {
                Directory.Delete(tempWebRoot, recursive: true);
            }
        }
    }

    [Fact]
    public async Task SinhVienController_EditAndDelete_CleansUpOldLocalAvatarFiles()
    {
        var tempWebRoot = Path.Combine(Path.GetTempPath(), $"qlsv_test_wwwroot_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempWebRoot);
        try
        {
            var pngBytes = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D };
            var jpgBytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10 };

            int createdId;
            string firstAvatarRelPath;
            string firstAvatarFullPath;

            // 1. Create with PNG avatar
            using (var context = new QuanLySinhVienDbContext(_options))
            {
                var lopId = await context.Lops.Select(l => l.Id).FirstAsync();
                var controller = CreateSinhVienControllerWithTempWebRoot(context, tempWebRoot);

                using var ms1 = new MemoryStream(pngBytes);
                IFormFile file1 = new FormFile(ms1, 0, pngBytes.Length, "avatarFile", "first.png");
                var student = new SinhVienFormViewModel
                {
                    MaSV = "SV993",
                    HoTen = "Avatar Lifecycle",
                    NgaySinh = new DateTime(2003, 5, 10),
                    GioiTinh = "Nam",
                    Email = "avatar_life@qlsv.edu.vn",
                    DiemTrungBinh = 8.5,
                    LopId = lopId
                };

                var createRes = await controller.Create(student, file1);
                Assert.IsType<RedirectToActionResult>(createRes);

                var saved = await context.SinhViens.FirstAsync(s => s.MaSV == "SV993");
                createdId = saved.Id;
                firstAvatarRelPath = saved.HinhAnh!;
                Assert.StartsWith("/uploads/avatars/", firstAvatarRelPath);
                firstAvatarFullPath = Path.Combine(tempWebRoot, firstAvatarRelPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
                Assert.True(File.Exists(firstAvatarFullPath));
            }

            // 2. Edit with new JPG avatar -> first PNG should be deleted
            string secondAvatarFullPath;
            using (var context = new QuanLySinhVienDbContext(_options))
            {
                var existing = await context.SinhViens.AsNoTracking().FirstAsync(s => s.Id == createdId);
                var controller = CreateSinhVienControllerWithTempWebRoot(context, tempWebRoot);

                using var ms2 = new MemoryStream(jpgBytes);
                IFormFile file2 = new FormFile(ms2, 0, jpgBytes.Length, "avatarFile", "second.jpg");

                var editRes = await controller.Edit(createdId, SinhVienFormViewModel.FromEntity(existing), file2);
                Assert.IsType<RedirectToActionResult>(editRes);

                var updated = await context.SinhViens.AsNoTracking().FirstAsync(s => s.Id == createdId);
                Assert.NotEqual(firstAvatarRelPath, updated.HinhAnh);
                Assert.False(File.Exists(firstAvatarFullPath));

                secondAvatarFullPath = Path.Combine(tempWebRoot, updated.HinhAnh!.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
                Assert.True(File.Exists(secondAvatarFullPath));
            }

            // 3. Delete student -> second JPG should be deleted
            using (var context = new QuanLySinhVienDbContext(_options))
            {
                var controller = CreateSinhVienControllerWithTempWebRoot(context, tempWebRoot);
                var delRes = await controller.DeleteConfirmed(createdId);
                Assert.IsType<RedirectToActionResult>(delRes);
                Assert.False(File.Exists(secondAvatarFullPath));
            }
        }
        finally
        {
            if (Directory.Exists(tempWebRoot))
            {
                Directory.Delete(tempWebRoot, recursive: true);
            }
        }
    }

    [Fact]
    public async Task SinhVienController_Edit_DoesNotOverwriteNgayTao()
    {
        int studentId;
        DateTime originalNgayTao;
        int lopId;

        using (var context = new QuanLySinhVienDbContext(_options))
        {
            var existing = await context.SinhViens.FirstAsync();
            studentId = existing.Id;
            originalNgayTao = existing.NgayTao;
            lopId = existing.LopId;
        }

        using (var context = new QuanLySinhVienDbContext(_options))
        {
            var controller = CreateSinhVienControllerWithTempWebRoot(context, Path.GetTempPath());
            var formModel = new SinhVienFormViewModel
            {
                Id = studentId,
                MaSV = "SV001",
                HoTen = "Nguyễn Văn An Updated",
                NgaySinh = new DateTime(2004, 3, 15),
                GioiTinh = "Nam",
                Email = "an.nv@student.edu.vn",
                SoDienThoai = "0912345678",
                DiemTrungBinh = 9.50,
                LopId = lopId
            };

            var result = await controller.Edit(studentId, formModel);
            Assert.IsType<RedirectToActionResult>(result);
        }

        using (var context = new QuanLySinhVienDbContext(_options))
        {
            var updated = await context.SinhViens.FindAsync(studentId);
            Assert.NotNull(updated);
            Assert.Equal("Nguyễn Văn An Updated", updated!.HoTen);
            Assert.Equal(originalNgayTao, updated.NgayTao);
            Assert.NotNull(updated.NgayCapNhat);
        }
    }

    [Theory]
    [InlineData(1, false)]     // future birth date (+1 day from today -> invalid)
    [InlineData(-365 * 10, false)] // 10 years old (< 15 -> invalid)
    [InlineData(-365 * 105, false)] // 105 years old (> 100 -> invalid)
    [InlineData(-365 * 20, true)]  // 20 years old -> valid
    public void SinhVien_Validation_EnforcesBirthDateRange(int daysOffsetFromToday, bool expectedValid)
    {
        var sv = new SinhVien
        {
            MaSV = "SV800",
            HoTen = "Test BirthDate",
            NgaySinh = DateTime.Today.AddDays(daysOffsetFromToday),
            GioiTinh = "Nam",
            Email = "birthdate@qlsv.edu.vn",
            DiemTrungBinh = 8.0,
            LopId = 1
        };

        var results = new List<ValidationResult>();
        var isValid = Validator.TryValidateObject(sv, new ValidationContext(sv), results, validateAllProperties: true);

        Assert.Equal(expectedValid, isValid);
        if (!expectedValid)
        {
            Assert.Contains(results, r => r.MemberNames.Contains(nameof(SinhVien.NgaySinh)));
        }
    }

    [Theory]
    [InlineData("Nam", true)]
    [InlineData("Nữ", true)]
    [InlineData("Khác", true)]
    [InlineData("Unknown", false)]
    [InlineData("Male", false)]
    public void SinhVien_Validation_EnforcesValidGioiTinh(string gioiTinh, bool expectedValid)
    {
        var sv = new SinhVien
        {
            MaSV = "SV801",
            HoTen = "Test Gender",
            NgaySinh = DateTime.Today.AddYears(-20),
            GioiTinh = gioiTinh,
            Email = "gender@qlsv.edu.vn",
            DiemTrungBinh = 8.0,
            LopId = 1
        };

        var results = new List<ValidationResult>();
        var isValid = Validator.TryValidateObject(sv, new ValidationContext(sv), results, validateAllProperties: true);

        Assert.Equal(expectedValid, isValid);
        if (!expectedValid)
        {
            Assert.Contains(results, r => r.MemberNames.Contains(nameof(SinhVien.GioiTinh)));
        }
    }

    [Fact]
    public void KhoaAndLop_ComputedProperties_HaveNotMappedAttribute()
    {
        Assert.NotNull(typeof(Khoa).GetProperty(nameof(Khoa.SoLuongLop))?.GetCustomAttributes(typeof(NotMappedAttribute), false).FirstOrDefault());
        Assert.NotNull(typeof(Khoa).GetProperty(nameof(Khoa.SoLuongSinhVien))?.GetCustomAttributes(typeof(NotMappedAttribute), false).FirstOrDefault());
        Assert.NotNull(typeof(Lop).GetProperty(nameof(Lop.SoLuongSinhVien))?.GetCustomAttributes(typeof(NotMappedAttribute), false).FirstOrDefault());
        Assert.NotNull(typeof(Lop).GetProperty(nameof(Lop.DiemTrungBinhLop))?.GetCustomAttributes(typeof(NotMappedAttribute), false).FirstOrDefault());
    }

    [Fact]
    public async Task CsvImportService_ImportsValidRowsAndReportsInvalidRows()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var importService = new CsvImportService(context);

        var csvContent = string.Join("\n",
            "MaSV,HoTen,NgaySinh,GioiTinh,Email,SoDienThoai,DiaChi,DiemTrungBinh,MaLop",
            "SV501,Lê Thị Hợp Lệ,15/06/2004,Nữ,sv501@student.edu.vn,0912345601,\"10 Cầu Giấy, Hà Nội\",8.75,CNTT-K20A",
            "SV001,Trùng Mã SV,15/06/2004,Nam,sv502@student.edu.vn,0912345602,Hà Nội,7.50,CNTT-K20A",
            "SV503,Sai Lớp Và Giới Tính,15/06/2004,InvalidGender,sv503@student.edu.vn,0912345603,Hà Nội,8.00,NO-SUCH-LOP");

        var bytes = Encoding.UTF8.GetBytes(csvContent);
        using var ms = new MemoryStream(bytes);
        IFormFile file = new FormFile(ms, 0, bytes.Length, "csvFile", "students.csv");

        var result = await importService.ImportStudentsAsync(file);

        Assert.Equal(1, result.ImportedCount);
        Assert.Equal(2, result.FailedCount);
        Assert.Equal(2, result.Errors.Count);

        var imported = await context.SinhViens.FirstOrDefaultAsync(s => s.MaSV == "SV501");
        Assert.NotNull(imported);
        Assert.Equal("Lê Thị Hợp Lệ", imported!.HoTen);
        Assert.Equal("10 Cầu Giấy, Hà Nội", imported.DiaChi);
        Assert.Equal(8.75, imported.DiemTrungBinh);
    }

    private static SinhVienController CreateSinhVienControllerWithTempWebRoot(QuanLySinhVienDbContext context, string webRootPath)
    {
        var env = new StubWebHostEnvironment { WebRootPath = webRootPath };
        var controller = new SinhVienController(
            new SinhVienService(context),
            new CsvExportService(),
            new CsvImportService(context),
            new AvatarStorageService(env),
            NullLogger<SinhVienController>.Instance);
        var httpContext = new DefaultHttpContext();
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
        controller.TempData = new TempDataDictionary(httpContext, new StubTempDataProvider());
        return controller;
    }

    private sealed class StubWebHostEnvironment : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "QuanLySinhVien";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; } = string.Empty;
        public string EnvironmentName { get; set; } = "Development";
        public string ContentRootPath { get; set; } = string.Empty;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private sealed class StubTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }
}
