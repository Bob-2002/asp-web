using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using QuanLySinhVien.Data;
using QuanLySinhVien.Models;
using QuanLySinhVien.Tests.Fixtures;
using Xunit;

namespace QuanLySinhVien.Tests.IntegrationTests;

public class KhoaLopIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public KhoaLopIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private static async Task<string> GetDecodedHtmlAsync(HttpResponseMessage response)
    {
        var raw = await response.Content.ReadAsStringAsync();
        return WebUtility.HtmlDecode(raw);
    }

    // ==========================================
    // KHOA (FACULTY) INTEGRATION TESTS
    // ==========================================

    [Fact]
    public async Task Khoa_Index_ReturnsSuccessAndListsFaculties()
    {
        // Arrange
        var client = await _factory.CreateAuthenticatedClientAsync();

        // Act
        var response = await client.GetAsync("/Khoa");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await GetDecodedHtmlAsync(response);
        Assert.Contains("Khoa Công nghệ Thông tin", html);
        Assert.Contains("CNTT", html);
        Assert.Contains("Khoa Kinh tế & Quản trị Kinh doanh", html);
    }

    [Fact]
    public async Task Khoa_Details_WithValidId_ReturnsSuccessAndDetails()
    {
        // Arrange
        var client = await _factory.CreateAuthenticatedClientAsync();

        // Act
        var response = await client.GetAsync("/Khoa/Details/1");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await GetDecodedHtmlAsync(response);
        Assert.Contains("CNTT", html);
        Assert.Contains("cntt@qlsv.edu.vn", html);
    }

    [Fact]
    public async Task Khoa_Details_WithNonExistentId_ReturnsNotFound()
    {
        // Arrange
        var client = await _factory.CreateAuthenticatedClientAsync();

        // Act
        var response = await client.GetAsync("/Khoa/Details/99999");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Khoa_Create_Get_ReturnsSuccessAndForm()
    {
        // Arrange
        var client = await _factory.CreateAuthenticatedClientAsync();

        // Act
        var response = await client.GetAsync("/Khoa/Create");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await GetDecodedHtmlAsync(response);
        Assert.Contains("Thêm Mới Khoa", html);
        Assert.Contains("name=\"MaKhoa\"", html);
        Assert.Contains("name=\"TenKhoa\"", html);
    }

    [Fact]
    public async Task Khoa_Create_Post_WithValidData_CreatesFacultyAndRedirects()
    {
        // Arrange
        var client = await _factory.CreateAuthenticatedClientAsync();
        var uniqueCode = $"KH_{Guid.NewGuid().ToString("N")[..4].ToUpper()}";
        var facultyName = $"Khoa Kiểm Thử {uniqueCode}";

        var formData = new Dictionary<string, string>
        {
            { "MaKhoa", uniqueCode },
            { "TenKhoa", facultyName },
            { "MoTa", "Mô tả khoa kiểm thử tích hợp" },
            { "NgayThanhLap", "2020-01-01" },
            { "Email", "kiemthu@qlsv.edu.vn" },
            { "SoDienThoai", "0243999888" }
        };

        // Act - Submit create form
        var response = await client.PostAsync("/Khoa/Create", new FormUrlEncodedContent(formData));

        // Assert - Redirect to Index
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        Assert.Contains("/Khoa", response.Headers.Location.ToString());

        // Verify in DB and view
        var indexResponse = await client.GetAsync("/Khoa");
        var html = await GetDecodedHtmlAsync(indexResponse);
        Assert.Contains(uniqueCode, html);
        Assert.Contains(facultyName, html);
    }

    [Fact]
    public async Task Khoa_Create_Post_WithDuplicateMaKhoa_ReturnsValidationError()
    {
        // Arrange
        var client = await _factory.CreateAuthenticatedClientAsync();

        var formData = new Dictionary<string, string>
        {
            { "MaKhoa", "CNTT" }, // Already exists
            { "TenKhoa", "Khoa CNTT Trùng Lặp" },
            { "Email", "trunglap@qlsv.edu.vn" }
        };

        // Act
        var response = await client.PostAsync("/Khoa/Create", new FormUrlEncodedContent(formData));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await GetDecodedHtmlAsync(response);
        Assert.Contains("Mã khoa này đã tồn tại", html);
    }

    [Fact]
    public async Task Khoa_Edit_Get_WithValidId_ReturnsEditForm()
    {
        // Arrange
        var client = await _factory.CreateAuthenticatedClientAsync();

        // Act
        var response = await client.GetAsync("/Khoa/Edit/1");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await GetDecodedHtmlAsync(response);
        Assert.Contains("Chỉnh Sửa", html);
        Assert.Contains("CNTT", html);
    }

    [Fact]
    public async Task Khoa_Edit_Post_WithValidData_UpdatesFacultyAndRedirects()
    {
        // Arrange
        var client = await _factory.CreateAuthenticatedClientAsync();
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<QuanLySinhVienDbContext>();
        var khoa = new Khoa
        {
            MaKhoa = $"EDIT_{Guid.NewGuid().ToString("N")[..4].ToUpper()}",
            TenKhoa = "Khoa Cần Sửa",
            Email = "edit@qlsv.edu.vn"
        };
        db.Khoas.Add(khoa);
        await db.SaveChangesAsync();

        var formData = new Dictionary<string, string>
        {
            { "Id", khoa.Id.ToString() },
            { "MaKhoa", khoa.MaKhoa },
            { "TenKhoa", "Khoa Đã Được Sửa Thành Công" },
            { "Email", "updated@qlsv.edu.vn" }
        };

        // Act
        var response = await client.PostAsync($"/Khoa/Edit/{khoa.Id}", new FormUrlEncodedContent(formData));

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        // Verify update in Index
        var indexResponse = await client.GetAsync("/Khoa");
        var html = await GetDecodedHtmlAsync(indexResponse);
        Assert.Contains("Khoa Đã Được Sửa Thành Công", html);
    }

    [Fact]
    public async Task Khoa_Delete_CascadeProtection_BlocksDeleteWhenClassesExist()
    {
        // Arrange - Faculty 1 (CNTT) has classes CNTT-K20A and CNTT-K20B
        var client = await _factory.CreateAuthenticatedClientAsync();

        // Act - Attempt to delete faculty 1
        var response = await client.PostAsync("/Khoa/Delete/1", new FormUrlEncodedContent(new Dictionary<string, string>()));

        // Assert - Redirect to Index with error message
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        // Follow redirect to inspect flash alert message
        var indexResponse = await client.GetAsync("/Khoa");
        var html = await GetDecodedHtmlAsync(indexResponse);
        Assert.Contains("Không thể xóa Khoa vì đang có Lớp học trực thuộc", html);

        // Verify faculty 1 still exists in database
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<QuanLySinhVienDbContext>();
        var faculty = await db.Khoas.FindAsync(1);
        Assert.NotNull(faculty);
    }

    [Fact]
    public async Task Khoa_Delete_Success_WhenFacultyHasNoClasses()
    {
        // Arrange - Create an empty faculty without classes
        var client = await _factory.CreateAuthenticatedClientAsync();
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<QuanLySinhVienDbContext>();
        var emptyKhoa = new Khoa
        {
            MaKhoa = $"DEL_{Guid.NewGuid().ToString("N")[..4].ToUpper()}",
            TenKhoa = "Khoa Không Có Lớp",
            Email = "del@qlsv.edu.vn"
        };
        db.Khoas.Add(emptyKhoa);
        await db.SaveChangesAsync();

        // Act - Delete the empty faculty
        var response = await client.PostAsync($"/Khoa/Delete/{emptyKhoa.Id}", new FormUrlEncodedContent(new Dictionary<string, string>()));

        // Assert - Redirect to Index
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        // Verify faculty was deleted
        using var verifyScope = _factory.Services.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<QuanLySinhVienDbContext>();
        var deletedFaculty = await verifyDb.Khoas.FindAsync(emptyKhoa.Id);
        Assert.Null(deletedFaculty);
    }

    // ==========================================
    // LOP (CLASS) INTEGRATION TESTS
    // ==========================================

    [Fact]
    public async Task Lop_Index_ReturnsSuccessAndListsClassesWithFacultyNames()
    {
        // Arrange
        var client = await _factory.CreateAuthenticatedClientAsync();

        // Act
        var response = await client.GetAsync("/Lop");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await GetDecodedHtmlAsync(response);
        Assert.Contains("CNTT-K20A", html);
        Assert.Contains("Công nghệ Thông tin K20A", html);
        Assert.Contains("Khoa Công nghệ Thông tin", html);
    }

    [Fact]
    public async Task Lop_Details_WithValidId_ReturnsClassDetails()
    {
        // Arrange
        var client = await _factory.CreateAuthenticatedClientAsync();

        // Act
        var response = await client.GetAsync("/Lop/Details/1");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await GetDecodedHtmlAsync(response);
        Assert.Contains("CNTT-K20A", html);
        Assert.Contains("TS. Nguyễn Thanh Sơn", html);
    }

    [Fact]
    public async Task Lop_Details_WithNonExistentId_ReturnsNotFound()
    {
        // Arrange
        var client = await _factory.CreateAuthenticatedClientAsync();

        // Act
        var response = await client.GetAsync("/Lop/Details/99999");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Lop_Create_Get_RendersKhoaDropdown()
    {
        // Arrange
        var client = await _factory.CreateAuthenticatedClientAsync();

        // Act
        var response = await client.GetAsync("/Lop/Create");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await GetDecodedHtmlAsync(response);
        Assert.Contains("Thêm Mới Lớp Học", html);
        Assert.Contains("name=\"KhoaId\"", html);
        Assert.Contains("<select", html);
        Assert.Contains("Khoa Công nghệ Thông tin", html);
    }

    [Fact]
    public async Task Lop_Create_Post_WithValidData_CreatesClassAndRedirects()
    {
        // Arrange
        var client = await _factory.CreateAuthenticatedClientAsync();
        var uniqueCode = $"LOP_{Guid.NewGuid().ToString("N")[..4].ToUpper()}";
        var className = $"Lớp Kiểm Thử {uniqueCode}";

        var formData = new Dictionary<string, string>
        {
            { "MaLop", uniqueCode },
            { "TenLop", className },
            { "KhoaId", "1" },
            { "NienKhoa", "2024-2028" },
            { "CoVanHocTap", "TS. Người Hướng Dẫn" }
        };

        // Act
        var response = await client.PostAsync("/Lop/Create", new FormUrlEncodedContent(formData));

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        Assert.Contains("/Lop", response.Headers.Location.ToString());

        // Verify in Index
        var indexResponse = await client.GetAsync("/Lop");
        var html = await GetDecodedHtmlAsync(indexResponse);
        Assert.Contains(uniqueCode, html);
        Assert.Contains(className, html);
    }

    [Fact]
    public async Task Lop_Create_Post_WithDuplicateMaLop_ReturnsValidationError()
    {
        // Arrange
        var client = await _factory.CreateAuthenticatedClientAsync();

        var formData = new Dictionary<string, string>
        {
            { "MaLop", "CNTT-K20A" }, // Already exists
            { "TenLop", "Lớp Trùng Mã" },
            { "KhoaId", "1" }
        };

        // Act
        var response = await client.PostAsync("/Lop/Create", new FormUrlEncodedContent(formData));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await GetDecodedHtmlAsync(response);
        Assert.Contains("Mã lớp này đã tồn tại", html);
    }

    [Fact]
    public async Task Lop_Edit_Get_RendersEditFormWithCurrentDataAndDropdown()
    {
        // Arrange
        var client = await _factory.CreateAuthenticatedClientAsync();

        // Act
        var response = await client.GetAsync("/Lop/Edit/1");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await GetDecodedHtmlAsync(response);
        Assert.Contains("Chỉnh Sửa Thông Tin Lớp Học", html);
        Assert.Contains("CNTT-K20A", html);
        Assert.Contains("name=\"KhoaId\"", html);
    }

    [Fact]
    public async Task Lop_Edit_Post_WithValidData_UpdatesClassAndRedirects()
    {
        // Arrange
        var client = await _factory.CreateAuthenticatedClientAsync();
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<QuanLySinhVienDbContext>();
        var lop = new Lop
        {
            MaLop = $"L_ED_{Guid.NewGuid().ToString("N")[..4].ToUpper()}",
            TenLop = "Lớp Cần Sửa",
            KhoaId = 1,
            NienKhoa = "2023-2027"
        };
        db.Lops.Add(lop);
        await db.SaveChangesAsync();

        var formData = new Dictionary<string, string>
        {
            { "Id", lop.Id.ToString() },
            { "MaLop", lop.MaLop },
            { "TenLop", "Lớp Đã Được Cập Nhật Tên Mới" },
            { "KhoaId", "1" },
            { "NienKhoa", "2023-2027" }
        };

        // Act
        var response = await client.PostAsync($"/Lop/Edit/{lop.Id}", new FormUrlEncodedContent(formData));

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        // Verify in Index
        var indexResponse = await client.GetAsync("/Lop");
        var html = await GetDecodedHtmlAsync(indexResponse);
        Assert.Contains("Lớp Đã Được Cập Nhật Tên Mới", html);
    }

    [Fact]
    public async Task Lop_Delete_CascadeProtection_BlocksDeleteWhenStudentsExist()
    {
        // Arrange - Class 1 (CNTT-K20A) has students (SV001, SV004, SV008, etc.)
        var client = await _factory.CreateAuthenticatedClientAsync();

        // Act - Attempt to delete Lop 1
        var response = await client.PostAsync("/Lop/Delete/1", new FormUrlEncodedContent(new Dictionary<string, string>()));

        // Assert - Redirect to Index with error message
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        // Follow redirect to inspect flash alert message
        var indexResponse = await client.GetAsync("/Lop");
        var html = await GetDecodedHtmlAsync(indexResponse);
        Assert.Contains("Không thể xóa Lớp vì đang có Sinh viên đang học", html);

        // Verify class 1 still exists in database
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<QuanLySinhVienDbContext>();
        var lop = await db.Lops.FindAsync(1);
        Assert.NotNull(lop);
    }

    [Fact]
    public async Task Lop_Delete_Success_WhenClassHasNoStudents()
    {
        // Arrange - Create an empty class without students
        var client = await _factory.CreateAuthenticatedClientAsync();
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<QuanLySinhVienDbContext>();
        var emptyLop = new Lop
        {
            MaLop = $"DEL_{Guid.NewGuid().ToString("N")[..4].ToUpper()}",
            TenLop = "Lớp Không Có Sinh Viên",
            KhoaId = 1,
            NienKhoa = "2024-2028"
        };
        db.Lops.Add(emptyLop);
        await db.SaveChangesAsync();

        // Act - Delete the empty class
        var response = await client.PostAsync($"/Lop/Delete/{emptyLop.Id}", new FormUrlEncodedContent(new Dictionary<string, string>()));

        // Assert - Redirect to Index
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        // Verify class was deleted
        using var verifyScope = _factory.Services.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<QuanLySinhVienDbContext>();
        var deletedLop = await verifyDb.Lops.FindAsync(emptyLop.Id);
        Assert.Null(deletedLop);
    }
}
