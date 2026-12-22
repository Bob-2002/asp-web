using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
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

public class KhoaLopControllerTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<QuanLySinhVienDbContext> _options;

    public KhoaLopControllerTests()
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

    #region KhoaController Tests

    [Fact]
    public async Task KhoaController_Index_ReturnsViewWithAllKhoas()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = new KhoaController(new KhoaService(context), NullLogger<KhoaController>.Instance);

        var result = await controller.Index();

        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsAssignableFrom<IEnumerable<KhoaListItemViewModel>>(viewResult.Model);
        Assert.True(model.Count() >= 4);
        Assert.Contains(model, k => k.MaKhoa == "CNTT" && k.SoLuongLop > 0 && k.SoLuongSinhVien > 0);
    }

    [Fact]
    public async Task KhoaController_Details_ValidId_ReturnsKhoaWithLops()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = new KhoaController(new KhoaService(context), NullLogger<KhoaController>.Instance);

        var cnttKhoa = await context.Khoas.FirstAsync(k => k.MaKhoa == "CNTT");
        var result = await controller.Details(cnttKhoa.Id);

        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<Khoa>(viewResult.Model);
        Assert.Equal("CNTT", model.MaKhoa);
        Assert.NotEmpty(model.Lops);
    }

    [Fact]
    public async Task KhoaController_Details_InvalidId_ReturnsNotFound()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = new KhoaController(new KhoaService(context), NullLogger<KhoaController>.Instance);

        var resultNull = await controller.Details(null);
        Assert.IsType<NotFoundResult>(resultNull);

        var resultNotFound = await controller.Details(99999);
        Assert.IsType<NotFoundResult>(resultNotFound);
    }

    [Fact]
    public async Task KhoaController_Create_Post_ValidKhoa_AddsAndRedirects()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = new KhoaController(new KhoaService(context), NullLogger<KhoaController>.Instance)
        {
            TempData = CreateTempData()
        };

        var newKhoa = new KhoaFormViewModel
        {
            MaKhoa = "SPKT",
            TenKhoa = "Khoa Sư phạm Kỹ thuật",
            Email = "spkt@qlsv.edu.vn",
            SoDienThoai = "0243555888"
        };

        var result = await controller.Create(newKhoa);

        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(KhoaController.Index), redirectResult.ActionName);
        Assert.Equal("Thêm mới Khoa thành công.", controller.TempData["SuccessMessage"]);

        var inDb = await context.Khoas.FirstOrDefaultAsync(k => k.MaKhoa == "SPKT");
        Assert.NotNull(inDb);
    }

    [Fact]
    public async Task KhoaController_Create_Post_DuplicateMaKhoa_AddsModelError()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = new KhoaController(new KhoaService(context), NullLogger<KhoaController>.Instance)
        {
            TempData = CreateTempData()
        };

        var duplicateKhoa = new KhoaFormViewModel
        {
            MaKhoa = "CNTT", // Already exists in seed data
            TenKhoa = "Khoa CNTT Trùng Lặp"
        };

        var result = await controller.Create(duplicateKhoa);

        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.False(controller.ModelState.IsValid);
        Assert.True(controller.ModelState.ContainsKey("MaKhoa"));
        Assert.Contains(controller.ModelState["MaKhoa"]!.Errors, e => e.ErrorMessage.Contains("đã tồn tại"));
    }

    [Fact]
    public async Task KhoaController_Edit_Post_UpdatesKhoaSuccessfully()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = new KhoaController(new KhoaService(context), NullLogger<KhoaController>.Instance)
        {
            TempData = CreateTempData()
        };

        var khoa = await context.Khoas.FirstAsync(k => k.MaKhoa == "DTVT");
        var formModel = KhoaFormViewModel.FromEntity(khoa);
        formModel.TenKhoa = "Khoa Điện tử - Viễn thông Cập Nhật";

        var result = await controller.Edit(khoa.Id, formModel);

        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(KhoaController.Index), redirectResult.ActionName);
        Assert.Equal("Cập nhật thông tin Khoa thành công.", controller.TempData["SuccessMessage"]);

        var updated = await context.Khoas.FindAsync(khoa.Id);
        Assert.Equal("Khoa Điện tử - Viễn thông Cập Nhật", updated!.TenKhoa);
    }

    [Fact]
    public async Task KhoaController_Edit_Post_DuplicateMaKhoaExcludingCurrent_ReturnsModelError()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = new KhoaController(new KhoaService(context), NullLogger<KhoaController>.Instance)
        {
            TempData = CreateTempData()
        };

        var dtvt = await context.Khoas.FirstAsync(k => k.MaKhoa == "DTVT");
        var formModel = KhoaFormViewModel.FromEntity(dtvt);
        formModel.MaKhoa = "CNTT"; // Attempt to change to another existing MaKhoa

        var result = await controller.Edit(dtvt.Id, formModel);

        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.False(controller.ModelState.IsValid);
        Assert.True(controller.ModelState.ContainsKey("MaKhoa"));
    }

    [Fact]
    public async Task KhoaController_Delete_WhenClassesExist_DoesNotDeleteAndSetsErrorMessage()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = new KhoaController(new KhoaService(context), NullLogger<KhoaController>.Instance)
        {
            TempData = CreateTempData()
        };

        var cntt = await context.Khoas.FirstAsync(k => k.MaKhoa == "CNTT");
        // Verify CNTT has classes
        Assert.True(await context.Lops.AnyAsync(l => l.KhoaId == cntt.Id));

        var result = await controller.DeleteConfirmed(cntt.Id);

        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(KhoaController.Index), redirectResult.ActionName);
        Assert.Equal("Không thể xóa Khoa vì đang có Lớp học trực thuộc. Vui lòng chuyển hoặc xóa các lớp trước.", controller.TempData["ErrorMessage"]);

        // Verify still in database
        var stillExists = await context.Khoas.AnyAsync(k => k.Id == cntt.Id);
        Assert.True(stillExists);
    }

    [Fact]
    public async Task KhoaController_Delete_WhenNoClassesExist_DeletesSuccessfully()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = new KhoaController(new KhoaService(context), NullLogger<KhoaController>.Instance)
        {
            TempData = CreateTempData()
        };

        var dtvt = await context.Khoas.FirstAsync(k => k.MaKhoa == "DTVT");
        // Verify DTVT has 0 classes in seed data
        Assert.False(await context.Lops.AnyAsync(l => l.KhoaId == dtvt.Id));

        var result = await controller.DeleteConfirmed(dtvt.Id);

        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(KhoaController.Index), redirectResult.ActionName);
        Assert.Equal("Xóa Khoa thành công.", controller.TempData["SuccessMessage"]);

        var deleted = await context.Khoas.AnyAsync(k => k.Id == dtvt.Id);
        Assert.False(deleted);
    }

    #endregion

    #region LopController Tests

    [Fact]
    public async Task LopController_Index_ReturnsViewWithAllLops()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = new LopController(new LopService(context), NullLogger<LopController>.Instance);

        var result = await controller.Index();

        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsAssignableFrom<IEnumerable<LopListItemViewModel>>(viewResult.Model);
        Assert.True(model.Count() >= 5);
        Assert.All(model, l => Assert.False(string.IsNullOrEmpty(l.TenKhoa)));
        Assert.Contains(model, l => l.MaLop == "CNTT-K20A" && l.SoLuongSinhVien > 0 && l.DiemTrungBinhLop.HasValue);
    }

    [Fact]
    public async Task LopController_Details_ValidId_ReturnsLopWithStudents()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = new LopController(new LopService(context), NullLogger<LopController>.Instance);

        var lop = await context.Lops.FirstAsync(l => l.MaLop == "CNTT-K20A");
        var result = await controller.Details(lop.Id);

        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<Lop>(viewResult.Model);
        Assert.Equal("CNTT-K20A", model.MaLop);
        Assert.NotNull(model.Khoa);
        Assert.NotEmpty(model.SinhViens);
    }

    [Fact]
    public async Task LopController_Details_InvalidId_ReturnsNotFound()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = new LopController(new LopService(context), NullLogger<LopController>.Instance);

        var resultNull = await controller.Details(null);
        Assert.IsType<NotFoundResult>(resultNull);

        var resultNotFound = await controller.Details(99999);
        Assert.IsType<NotFoundResult>(resultNotFound);
    }

    [Fact]
    public async Task LopController_Create_Get_PopulatesKhoaSelectList()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = new LopController(new LopService(context), NullLogger<LopController>.Instance);

        var result = await controller.Create();

        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<LopFormViewModel>(viewResult.Model);
        Assert.NotNull(model.KhoaList);
    }

    [Fact]
    public async Task LopController_Create_Post_ValidLop_AddsAndRedirects()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = new LopController(new LopService(context), NullLogger<LopController>.Instance)
        {
            TempData = CreateTempData()
        };

        var dtvtKhoa = await context.Khoas.FirstAsync(k => k.MaKhoa == "DTVT");
        var newLop = new LopFormViewModel
        {
            MaLop = "DTVT-K22A",
            TenLop = "Điện tử Viễn thông K22A",
            KhoaId = dtvtKhoa.Id,
            NienKhoa = "2024-2028",
            CoVanHocTap = "TS. Lê Viết Hoàng"
        };

        var result = await controller.Create(newLop);

        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(LopController.Index), redirectResult.ActionName);
        Assert.Equal("Thêm mới Lớp học thành công.", controller.TempData["SuccessMessage"]);

        var inDb = await context.Lops.FirstOrDefaultAsync(l => l.MaLop == "DTVT-K22A");
        Assert.NotNull(inDb);
    }

    [Fact]
    public async Task LopController_Create_Post_DuplicateMaLop_AddsModelError()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = new LopController(new LopService(context), NullLogger<LopController>.Instance)
        {
            TempData = CreateTempData()
        };

        var cnttKhoa = await context.Khoas.FirstAsync(k => k.MaKhoa == "CNTT");
        var duplicateLop = new LopFormViewModel
        {
            MaLop = "CNTT-K20A", // Already exists
            TenLop = "Trùng lặp mã",
            KhoaId = cnttKhoa.Id
        };

        var result = await controller.Create(duplicateLop);

        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.False(controller.ModelState.IsValid);
        Assert.True(controller.ModelState.ContainsKey("MaLop"));
        Assert.Contains(controller.ModelState["MaLop"]!.Errors, e => e.ErrorMessage.Contains("đã tồn tại"));
    }

    [Fact]
    public async Task LopController_Edit_Post_UpdatesLopSuccessfully()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = new LopController(new LopService(context), NullLogger<LopController>.Instance)
        {
            TempData = CreateTempData()
        };

        var lop = await context.Lops.FirstAsync(l => l.MaLop == "NN-K21A");
        var formModel = LopFormViewModel.FromEntity(lop);
        formModel.TenLop = "Ngôn ngữ Anh K21A Cập Nhật";

        var result = await controller.Edit(lop.Id, formModel);

        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(LopController.Index), redirectResult.ActionName);
        Assert.Equal("Cập nhật thông tin Lớp học thành công.", controller.TempData["SuccessMessage"]);

        var updated = await context.Lops.FindAsync(lop.Id);
        Assert.Equal("Ngôn ngữ Anh K21A Cập Nhật", updated!.TenLop);
    }

    [Fact]
    public async Task LopController_Edit_Post_DuplicateMaLopExcludingCurrent_ReturnsModelError()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = new LopController(new LopService(context), NullLogger<LopController>.Instance)
        {
            TempData = CreateTempData()
        };

        var lopNN = await context.Lops.FirstAsync(l => l.MaLop == "NN-K21A");
        var formModel = LopFormViewModel.FromEntity(lopNN);
        formModel.MaLop = "CNTT-K20A"; // Attempt to rename to existing MaLop

        var result = await controller.Edit(lopNN.Id, formModel);

        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.False(controller.ModelState.IsValid);
        Assert.True(controller.ModelState.ContainsKey("MaLop"));
    }

    [Fact]
    public async Task LopController_Delete_WhenStudentsExist_DoesNotDeleteAndSetsErrorMessage()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = new LopController(new LopService(context), NullLogger<LopController>.Instance)
        {
            TempData = CreateTempData()
        };

        var lopWithStudents = await context.Lops.FirstAsync(l => l.MaLop == "CNTT-K20A");
        Assert.True(await context.SinhViens.AnyAsync(s => s.LopId == lopWithStudents.Id));

        var result = await controller.DeleteConfirmed(lopWithStudents.Id);

        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(LopController.Index), redirectResult.ActionName);
        Assert.Equal("Không thể xóa Lớp vì đang có Sinh viên đang học. Vui lòng chuyển sinh viên sang lớp khác trước.", controller.TempData["ErrorMessage"]);

        var stillExists = await context.Lops.AnyAsync(l => l.Id == lopWithStudents.Id);
        Assert.True(stillExists);
    }

    [Fact]
    public async Task LopController_Delete_WhenNoStudentsExist_DeletesSuccessfully()
    {
        using var context = new QuanLySinhVienDbContext(_options);
        var controller = new LopController(new LopService(context), NullLogger<LopController>.Instance)
        {
            TempData = CreateTempData()
        };

        // Create an empty class without students
        var dtvtKhoa = await context.Khoas.FirstAsync(k => k.MaKhoa == "DTVT");
        var emptyLop = new Lop
        {
            MaLop = "EMPTY-L01",
            TenLop = "Lớp Không Có Sinh Viên",
            KhoaId = dtvtKhoa.Id
        };
        context.Lops.Add(emptyLop);
        await context.SaveChangesAsync();

        var result = await controller.DeleteConfirmed(emptyLop.Id);

        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(LopController.Index), redirectResult.ActionName);
        Assert.Equal("Xóa Lớp thành công.", controller.TempData["SuccessMessage"]);

        var deleted = await context.Lops.AnyAsync(l => l.Id == emptyLop.Id);
        Assert.False(deleted);
    }

    #endregion
}
