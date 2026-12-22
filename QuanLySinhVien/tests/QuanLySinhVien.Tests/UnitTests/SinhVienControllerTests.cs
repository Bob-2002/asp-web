using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using QuanLySinhVien.Controllers;
using QuanLySinhVien.Data;
using QuanLySinhVien.Helpers;
using QuanLySinhVien.Models;
using QuanLySinhVien.Services;
using QuanLySinhVien.ViewModels;
using Xunit;

namespace QuanLySinhVien.Tests.UnitTests;

public class SinhVienControllerTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<QuanLySinhVienDbContext> _options;

    public SinhVienControllerTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        _options = new DbContextOptionsBuilder<QuanLySinhVienDbContext>()
            .UseSqlite(_connection)
            .Options;

        // Initialize schema via Migrations and seed data
        using var context = new QuanLySinhVienDbContext(_options);
        DbInitializer.InitializeAsync(context).GetAwaiter().GetResult();
    }

    public void Dispose()
    {
        _connection.Dispose();
    }

    private static SinhVienController CreateController(QuanLySinhVienDbContext context, bool withTempData = false)
    {
        var controller = new SinhVienController(
            new SinhVienService(context),
            new CsvExportService(),
            new CsvImportService(context),
            new AvatarStorageService(),
            NullLogger<SinhVienController>.Instance);

        if (withTempData)
        {
            controller.TempData = CreateTempData();
        }

        return controller;
    }

    private static ITempDataDictionary CreateTempData()
    {
        var httpContext = new DefaultHttpContext();
        return new TempDataDictionary(httpContext, new TempDataProviderMock());
    }

    private class TempDataProviderMock : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }

    #region Search, Filter & Pagination Tests

    [Fact]
    public async Task SinhVienController_Index_DefaultPage1_Returns10StudentsAndCorrectMetadata()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = CreateController(context);

        var result = await controller.Index(null, null, null, 1);

        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<SinhVienIndexViewModel>(viewResult.Model);

        Assert.Equal(18, model.TotalCount);
        Assert.Equal(10, model.Students.Count);
        Assert.Equal(1, model.Students.PageIndex);
        Assert.Equal(2, model.Students.TotalPages);
        Assert.False(model.Students.HasPreviousPage);
        Assert.True(model.Students.HasNextPage);
        Assert.Equal("SV001", model.Students[0].MaSV);
        Assert.NotNull(model.KhoaList);
        Assert.NotNull(model.LopList);
    }

    [Fact]
    public async Task SinhVienController_Index_Page2_ReturnsRemaining8StudentsAndCorrectMetadata()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = CreateController(context);

        var result = await controller.Index(null, null, null, 2);

        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<SinhVienIndexViewModel>(viewResult.Model);

        Assert.Equal(18, model.TotalCount);
        Assert.Equal(8, model.Students.Count);
        Assert.Equal(2, model.Students.PageIndex);
        Assert.Equal(2, model.Students.TotalPages);
        Assert.True(model.Students.HasPreviousPage);
        Assert.False(model.Students.HasNextPage);
        Assert.Equal("SV011", model.Students[0].MaSV);
    }

    [Fact]
    public async Task SinhVienController_Index_SearchByMaSV_ReturnsExactMatch()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = CreateController(context);

        var result = await controller.Index("sv003", null, null, 1);

        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<SinhVienIndexViewModel>(viewResult.Model);

        Assert.Equal(1, model.TotalCount);
        Assert.Single(model.Students);
        Assert.Equal("SV003", model.Students[0].MaSV);
        Assert.Equal("Lê Hoàng Nam", model.Students[0].HoTen);
    }

    [Fact]
    public async Task SinhVienController_Index_SearchByHoTen_CaseInsensitive_ReturnsMatches()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = CreateController(context);

        // Search in lowercase
        var result = await controller.Index("nguyễn", null, null, 1);

        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<SinhVienIndexViewModel>(viewResult.Model);

        Assert.True(model.TotalCount >= 1);
        Assert.All(model.Students, s => Assert.Contains("Nguyễn", s.HoTen, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task SinhVienController_Index_SearchNonExistentTerm_ReturnsEmptyList()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = CreateController(context);

        var result = await controller.Index("KHONG_CO_AI_TEN_NAY_9999", null, null, 1);

        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<SinhVienIndexViewModel>(viewResult.Model);

        Assert.Equal(0, model.TotalCount);
        Assert.Empty(model.Students);
        Assert.Equal(0, model.Students.TotalPages);
    }

    [Fact]
    public async Task SinhVienController_Index_FilterByKhoa_ReturnsStudentsInFaculty()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = CreateController(context);

        var cnttKhoa = await context.Khoas.FirstAsync(k => k.MaKhoa == "CNTT");
        var result = await controller.Index(null, cnttKhoa.Id, null, 1);

        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<SinhVienIndexViewModel>(viewResult.Model);

        Assert.True(model.TotalCount > 0);
        Assert.All(model.Students, s =>
        {
            Assert.NotNull(s.Lop);
            Assert.Equal(cnttKhoa.Id, s.Lop.KhoaId);
        });
    }

    [Fact]
    public async Task SinhVienController_Index_FilterByLop_ReturnsStudentsInClass()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = CreateController(context);

        var lop = await context.Lops.FirstAsync(l => l.MaLop == "CNTT-K20A");
        var result = await controller.Index(null, null, lop.Id, 1);

        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<SinhVienIndexViewModel>(viewResult.Model);

        Assert.True(model.TotalCount > 0);
        Assert.All(model.Students, s => Assert.Equal(lop.Id, s.LopId));
    }

    [Fact]
    public async Task SinhVienController_Index_CombinedSearchAndFilter_ReturnsAccurateResults()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = CreateController(context);

        var cnttKhoa = await context.Khoas.FirstAsync(k => k.MaKhoa == "CNTT");
        var result = await controller.Index("An", cnttKhoa.Id, null, 1);

        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<SinhVienIndexViewModel>(viewResult.Model);

        Assert.Single(model.Students);
        Assert.Equal("SV001", model.Students[0].MaSV);
        Assert.Equal("Nguyễn Văn An", model.Students[0].HoTen);
        Assert.Equal(cnttKhoa.Id, model.Students[0].Lop!.KhoaId);
    }

    [Fact]
    public async Task SinhVienController_Index_InvalidPageNumber_NormalizesToPage1()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = CreateController(context);

        var result = await controller.Index(null, null, null, -5);

        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<SinhVienIndexViewModel>(viewResult.Model);

        Assert.Equal(1, model.Students.PageIndex);
        Assert.Equal(10, model.Students.Count);
    }

    [Fact]
    public async Task SinhVienController_GetLopsByKhoa_ReturnsCascadingClasses()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = CreateController(context);

        var cnttKhoa = await context.Khoas.FirstAsync(k => k.MaKhoa == "CNTT");
        var result = await controller.GetLopsByKhoa(cnttKhoa.Id);

        var jsonResult = Assert.IsType<JsonResult>(result);
        var lops = Assert.IsAssignableFrom<System.Collections.IEnumerable>(jsonResult.Value);
        var count = 0;
        foreach (var _ in lops)
        {
            count++;
        }

        var expectedCnttLopCount = await context.Lops.CountAsync(l => l.KhoaId == cnttKhoa.Id);
        Assert.Equal(expectedCnttLopCount, count);
    }

    [Fact]
    public async Task SinhVienController_GetLopsByKhoa_NullKhoa_ReturnsAllLops()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = CreateController(context);

        var result = await controller.GetLopsByKhoa(null);

        var jsonResult = Assert.IsType<JsonResult>(result);
        var lops = Assert.IsAssignableFrom<System.Collections.IEnumerable>(jsonResult.Value);
        var count = 0;
        foreach (var _ in lops)
        {
            count++;
        }

        var totalLops = await context.Lops.CountAsync();
        Assert.Equal(totalLops, count);
    }

    #endregion

    #region Details Tests

    [Fact]
    public async Task SinhVienController_Details_ValidId_ReturnsFullProfileAndGrades()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = CreateController(context);

        var student = await context.SinhViens.FirstAsync(s => s.MaSV == "SV001");
        var result = await controller.Details(student.Id);

        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<SinhVien>(viewResult.Model);

        Assert.Equal("SV001", model.MaSV);
        Assert.Equal("Nguyễn Văn An", model.HoTen);
        Assert.NotNull(model.Lop);
        Assert.NotNull(model.Lop.Khoa);
        Assert.Equal("Xuất sắc", model.HocLuc);
        Assert.Equal(4.0, model.DiemHe4);
        Assert.Equal("A+", model.DiemChu);
        Assert.Equal("badge bg-success", model.HocLucBadgeClass);
    }

    [Fact]
    public async Task SinhVienController_Details_InvalidOrNullId_ReturnsNotFound()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = CreateController(context);

        var resultNull = await controller.Details(null);
        Assert.IsType<NotFoundResult>(resultNull);

        var resultNotFound = await controller.Details(999999);
        Assert.IsType<NotFoundResult>(resultNotFound);
    }

    #endregion

    #region Create Tests

    [Fact]
    public async Task SinhVienController_Create_Get_PopulatesLopSelectList()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = CreateController(context);

        var result = await controller.Create();

        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<SinhVienFormViewModel>(viewResult.Model);
        Assert.NotNull(model.LopList);
    }

    [Fact]
    public async Task SinhVienController_Create_Post_ValidStudent_AddsAndRedirects()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = CreateController(context, withTempData: true);

        var lop = await context.Lops.FirstAsync();
        var newStudent = new SinhVienFormViewModel
        {
            MaSV = "SV999",
            HoTen = "Sinh Viên Mới",
            NgaySinh = new DateTime(2004, 5, 20),
            GioiTinh = "Nam",
            Email = "sv999@student.edu.vn",
            SoDienThoai = "0987654321",
            DiaChi = "Hà Nội",
            DiemTrungBinh = 8.5,
            LopId = lop.Id
        };

        var result = await controller.Create(newStudent);

        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(SinhVienController.Index), redirectResult.ActionName);
        Assert.Equal("Thêm mới Sinh viên thành công.", controller.TempData["SuccessMessage"]);

        var inDb = await context.SinhViens.FirstOrDefaultAsync(s => s.MaSV == "SV999");
        Assert.NotNull(inDb);
        Assert.Equal("Sinh Viên Mới", inDb.HoTen);
        Assert.Equal(8.5, inDb.DiemTrungBinh);
        Assert.Equal("Giỏi", inDb.HocLuc);
    }

    [Fact]
    public async Task SinhVienController_Create_Post_DuplicateMaSV_ReturnsModelError()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = CreateController(context, withTempData: true);

        var lop = await context.Lops.FirstAsync();
        var duplicateStudent = new SinhVienFormViewModel
        {
            MaSV = "SV001", // Duplicate of Nguyễn Văn An
            HoTen = "Sinh Viên Trùng Mã",
            NgaySinh = new DateTime(2004, 5, 20),
            GioiTinh = "Nam",
            Email = "unique_email_123@student.edu.vn",
            DiemTrungBinh = 8.0,
            LopId = lop.Id
        };

        var result = await controller.Create(duplicateStudent);

        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.False(controller.ModelState.IsValid);
        Assert.True(controller.ModelState.ContainsKey(nameof(SinhVien.MaSV)));
        Assert.Null(controller.TempData["SuccessMessage"]);
    }

    [Fact]
    public async Task SinhVienController_Create_Post_DuplicateEmail_ReturnsModelError()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = CreateController(context, withTempData: true);

        var lop = await context.Lops.FirstAsync();
        var duplicateStudent = new SinhVienFormViewModel
        {
            MaSV = "SV998",
            HoTen = "Sinh Viên Trùng Email",
            NgaySinh = new DateTime(2004, 5, 20),
            GioiTinh = "Nam",
            Email = "an.nv@student.edu.vn", // Duplicate of SV001's email
            DiemTrungBinh = 7.5,
            LopId = lop.Id
        };

        var result = await controller.Create(duplicateStudent);

        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.False(controller.ModelState.IsValid);
        Assert.True(controller.ModelState.ContainsKey(nameof(SinhVien.Email)));
    }

    [Fact]
    public async Task SinhVienController_Create_Post_InvalidGPA_ReturnsModelError()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = CreateController(context, withTempData: true);

        var lop = await context.Lops.FirstAsync();
        var invalidStudent = new SinhVienFormViewModel
        {
            MaSV = "SV997",
            HoTen = "Sinh Viên Điểm Không Hợp Lệ",
            NgaySinh = new DateTime(2004, 5, 20),
            GioiTinh = "Nam",
            Email = "invalid_gpa@student.edu.vn",
            DiemTrungBinh = 11.0, // Invalid: > 10.0
            LopId = lop.Id
        };

        var result = await controller.Create(invalidStudent);

        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.False(controller.ModelState.IsValid);
        Assert.True(controller.ModelState.ContainsKey(nameof(SinhVien.DiemTrungBinh)));
    }

    [Fact]
    public async Task SinhVienController_Create_Post_InvalidLopId_ReturnsModelError()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = CreateController(context, withTempData: true);

        var invalidStudent = new SinhVienFormViewModel
        {
            MaSV = "SV996",
            HoTen = "Sinh Viên Không Có Lớp",
            NgaySinh = new DateTime(2004, 5, 20),
            GioiTinh = "Nam",
            Email = "no_lop@student.edu.vn",
            DiemTrungBinh = 7.0,
            LopId = 99999 // Nonexistent LopId
        };

        var result = await controller.Create(invalidStudent);

        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.False(controller.ModelState.IsValid);
        Assert.True(controller.ModelState.ContainsKey(nameof(SinhVien.LopId)));
    }

    #endregion

    #region Edit Tests

    [Fact]
    public async Task SinhVienController_Edit_Get_ValidId_ReturnsStudentForEditing()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = CreateController(context);

        var student = await context.SinhViens.FirstAsync(s => s.MaSV == "SV001");
        var result = await controller.Edit(student.Id);

        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<SinhVienFormViewModel>(viewResult.Model);
        Assert.Equal("SV001", model.MaSV);
        Assert.NotNull(model.LopList);
    }

    [Fact]
    public async Task SinhVienController_Edit_Get_InvalidId_ReturnsNotFound()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = CreateController(context);

        var resultNull = await controller.Edit(null);
        Assert.IsType<NotFoundResult>(resultNull);

        var resultNotFound = await controller.Edit(99999);
        Assert.IsType<NotFoundResult>(resultNotFound);
    }

    [Fact]
    public async Task SinhVienController_Edit_Post_ValidUpdate_UpdatesAndRedirects()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = CreateController(context, withTempData: true);

        var student = await context.SinhViens.FirstAsync(s => s.MaSV == "SV001");
        var formModel = SinhVienFormViewModel.FromEntity(student);
        formModel.HoTen = "Nguyễn Văn An Cập Nhật";
        formModel.DiemTrungBinh = 9.85;

        var result = await controller.Edit(student.Id, formModel);

        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(SinhVienController.Index), redirectResult.ActionName);
        Assert.Equal("Cập nhật thông tin Sinh viên thành công.", controller.TempData["SuccessMessage"]);

        var updated = await context.SinhViens.FindAsync(student.Id);
        Assert.NotNull(updated);
        Assert.Equal("Nguyễn Văn An Cập Nhật", updated.HoTen);
        Assert.Equal(9.85, updated.DiemTrungBinh);
    }

    [Fact]
    public async Task SinhVienController_Edit_Post_MismatchedId_ReturnsNotFound()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = CreateController(context);

        var student = await context.SinhViens.FirstAsync();
        var formModel = SinhVienFormViewModel.FromEntity(student);
        var result = await controller.Edit(student.Id + 999, formModel);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task SinhVienController_Edit_Post_DuplicateMaSVExcludingSelf_ReturnsModelError()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = CreateController(context, withTempData: true);

        var student2 = await context.SinhViens.FirstAsync(s => s.MaSV == "SV002");
        var formModel = SinhVienFormViewModel.FromEntity(student2);
        formModel.MaSV = "SV001"; // Conflict with student 1

        var result = await controller.Edit(student2.Id, formModel);

        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.False(controller.ModelState.IsValid);
        Assert.True(controller.ModelState.ContainsKey(nameof(SinhVien.MaSV)));
    }

    [Fact]
    public async Task SinhVienController_Edit_Post_DuplicateEmailExcludingSelf_ReturnsModelError()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = CreateController(context, withTempData: true);

        var student2 = await context.SinhViens.FirstAsync(s => s.MaSV == "SV002");
        var formModel = SinhVienFormViewModel.FromEntity(student2);
        formModel.Email = "an.nv@student.edu.vn"; // Conflict with SV001's email

        var result = await controller.Edit(student2.Id, formModel);

        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.False(controller.ModelState.IsValid);
        Assert.True(controller.ModelState.ContainsKey(nameof(SinhVien.Email)));
    }

    [Fact]
    public async Task SinhVienController_Edit_Post_SameStudentSameCredentials_Succeeds()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = CreateController(context, withTempData: true);

        var student1 = await context.SinhViens.FirstAsync(s => s.MaSV == "SV001");
        var formModel = SinhVienFormViewModel.FromEntity(student1);
        formModel.DiaChi = "Địa chỉ mới";

        var result = await controller.Edit(student1.Id, formModel);

        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(SinhVienController.Index), redirectResult.ActionName);
        Assert.Equal("Cập nhật thông tin Sinh viên thành công.", controller.TempData["SuccessMessage"]);
    }

    #endregion

    #region Delete Tests

    [Fact]
    public async Task SinhVienController_Delete_Get_ValidId_ReturnsConfirmationView()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = CreateController(context);

        var student = await context.SinhViens.FirstAsync(s => s.MaSV == "SV001");
        var result = await controller.Delete(student.Id);

        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<SinhVien>(viewResult.Model);
        Assert.Equal("SV001", model.MaSV);
        Assert.NotNull(model.Lop);
    }

    [Fact]
    public async Task SinhVienController_Delete_Get_InvalidId_ReturnsNotFound()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = CreateController(context);

        var resultNull = await controller.Delete(null);
        Assert.IsType<NotFoundResult>(resultNull);

        var resultNotFound = await controller.Delete(99999);
        Assert.IsType<NotFoundResult>(resultNotFound);
    }

    [Fact]
    public async Task SinhVienController_Delete_Post_DeleteConfirmed_RemovesStudentAndRedirects()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = CreateController(context, withTempData: true);

        var studentToDelete = await context.SinhViens.FirstAsync(s => s.MaSV == "SV018");
        var id = studentToDelete.Id;

        var result = await controller.DeleteConfirmed(id);

        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(SinhVienController.Index), redirectResult.ActionName);
        Assert.Equal("Xóa Sinh viên thành công.", controller.TempData["SuccessMessage"]);

        var exists = await context.SinhViens.AnyAsync(s => s.Id == id);
        Assert.False(exists);
        Assert.Equal(17, await context.SinhViens.CountAsync());
    }

    #endregion

    #region PaginatedList Unit Tests

    [Fact]
    public void PaginatedList_Constructor_CalculatesTotalPagesCorrectly()
    {
        var items = new List<string> { "a", "b", "c" };
        var list = new PaginatedList<string>(items, 25, 2, 10);

        Assert.Equal(2, list.PageIndex);
        Assert.Equal(3, list.TotalPages);
        Assert.Equal(25, list.TotalCount);
        Assert.True(list.HasPreviousPage);
        Assert.True(list.HasNextPage);
        Assert.Equal(3, list.Count);
    }

    [Fact]
    public void PaginatedList_FirstPage_HasNoPreviousPage()
    {
        var items = new List<int> { 1, 2, 3 };
        var list = new PaginatedList<int>(items, 10, 1, 10);

        Assert.False(list.HasPreviousPage);
        Assert.False(list.HasNextPage);
        Assert.Equal(1, list.TotalPages);
    }

    [Fact]
    public void PaginatedList_LastPage_HasNoNextPage()
    {
        var items = new List<int> { 11, 12 };
        var list = new PaginatedList<int>(items, 12, 2, 10);

        Assert.True(list.HasPreviousPage);
        Assert.False(list.HasNextPage);
        Assert.Equal(2, list.TotalPages);
    }

    #endregion
}
