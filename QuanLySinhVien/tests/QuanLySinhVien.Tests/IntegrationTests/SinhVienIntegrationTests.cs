using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using QuanLySinhVien.Data;
using QuanLySinhVien.Models;
using QuanLySinhVien.Tests.Fixtures;
using Xunit;

namespace QuanLySinhVien.Tests.IntegrationTests;

public class SinhVienIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public SinhVienIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private static async Task<string> GetDecodedHtmlAsync(HttpResponseMessage response)
    {
        var raw = await response.Content.ReadAsStringAsync();
        return WebUtility.HtmlDecode(raw);
    }

    // ==========================================
    // 1. SEARCH, FILTER & CASCADING API
    // ==========================================

    [Fact]
    public async Task SinhVien_Index_ReturnsSuccessAndListsInitialStudents()
    {
        // Arrange
        var client = await _factory.CreateAuthenticatedClientAsync();

        // Act
        var response = await client.GetAsync("/SinhVien");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await GetDecodedHtmlAsync(response);
        Assert.Contains("Danh sách Sinh viên", html);
        Assert.Contains("SV001", html);
        Assert.Contains("Nguyễn Văn An", html);
    }

    [Theory]
    [InlineData("SV001", "Nguyễn Văn An")]
    [InlineData("SV002", "Trần Thị Bích")]
    [InlineData("Hoàng Tuấn Kiệt", "SV006")]
    public async Task SinhVien_Index_SearchByKeyword_ReturnsMatchingStudents(string keyword, string expectedContent)
    {
        // Arrange
        var client = await _factory.CreateAuthenticatedClientAsync();

        // Act
        var response = await client.GetAsync($"/SinhVien?searchTerm={Uri.EscapeDataString(keyword)}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await GetDecodedHtmlAsync(response);
        Assert.Contains(expectedContent, html);
    }

    [Fact]
    public async Task SinhVien_Index_SearchNonExistentKeyword_ReturnsNoResultsMessage()
    {
        // Arrange
        var client = await _factory.CreateAuthenticatedClientAsync();

        // Act
        var response = await client.GetAsync("/SinhVien?searchTerm=XYZ999_NONEXISTENT");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await GetDecodedHtmlAsync(response);
        Assert.Contains("Không tìm thấy sinh viên nào phù hợp", html);
    }

    [Fact]
    public async Task SinhVien_Index_FilterByKhoa_ReturnsStudentsOfSelectedKhoa()
    {
        // Arrange - Khoa 1 is CNTT (classes CNTT-K20A and CNTT-K20B)
        var client = await _factory.CreateAuthenticatedClientAsync();

        // Act
        var response = await client.GetAsync("/SinhVien?khoaId=1");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await GetDecodedHtmlAsync(response);
        // CNTT students should be present
        Assert.Contains("SV001", html); // CNTT-K20A
        Assert.Contains("SV003", html); // CNTT-K20B
        // KTKD student should not be present in Khoa 1 filter
        Assert.DoesNotContain("SV002", html); // KTKD-K19A
    }

    [Fact]
    public async Task SinhVien_Index_FilterByLop_ReturnsOnlyStudentsOfSelectedLop()
    {
        // Arrange - Lop 1 is CNTT-K20A
        var client = await _factory.CreateAuthenticatedClientAsync();

        // Act
        var response = await client.GetAsync("/SinhVien?lopId=1");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await GetDecodedHtmlAsync(response);
        Assert.Contains("SV001", html); // In Lop 1
        Assert.Contains("SV004", html); // In Lop 1
        Assert.DoesNotContain("SV003", html); // In Lop 2 (CNTT-K20B)
    }

    [Fact]
    public async Task SinhVien_GetLopsByKhoa_ReturnsJsonArrayOfClasses()
    {
        // Arrange
        var client = await _factory.CreateAuthenticatedClientAsync();

        // Act - Cascading endpoint for Khoa 1 (CNTT)
        var response = await client.GetAsync("/SinhVien/GetLopsByKhoa?khoaId=1");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);

        var json = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        Assert.Equal(JsonValueKind.Array, root.ValueKind);
        Assert.True(root.GetArrayLength() >= 2);

        var classNames = root.EnumerateArray().Select(e => e.GetProperty("tenLop").GetString()).ToList();
        Assert.Contains("Công nghệ Thông tin K20A", classNames);
        Assert.Contains("Kỹ thuật Phần mềm K20B", classNames);
    }

    // ==========================================
    // 2. PAGINATION VERIFICATION
    // ==========================================

    [Fact]
    public async Task SinhVien_Pagination_Page1Returns10RecordsAndNextLink_Page2ReturnsRemaining()
    {
        // Arrange - Ensure pristine database state with exact 18 seed students
        await _factory.ResetDatabaseAsync();
        var client = await _factory.CreateAuthenticatedClientAsync();

        // Act - Page 1
        var page1Response = await client.GetAsync("/SinhVien?pageNumber=1");

        // Assert - Page 1
        Assert.Equal(HttpStatusCode.OK, page1Response.StatusCode);
        var htmlPage1 = await GetDecodedHtmlAsync(page1Response);
        Assert.Contains("Hiển thị trang", htmlPage1);
        Assert.Contains("<strong>1</strong>", htmlPage1);
        Assert.Contains("<strong>2</strong>", htmlPage1);
        Assert.Contains("SV001", htmlPage1);
        Assert.Contains("SV010", htmlPage1);
        Assert.DoesNotContain("SV011", htmlPage1); // On page 2
        Assert.Contains("pageNumber=2", htmlPage1); // Next page link

        // Act - Page 2
        var page2Response = await client.GetAsync("/SinhVien?pageNumber=2");

        // Assert - Page 2
        Assert.Equal(HttpStatusCode.OK, page2Response.StatusCode);
        var htmlPage2 = await GetDecodedHtmlAsync(page2Response);
        Assert.Contains("Hiển thị trang", htmlPage2);
        Assert.Contains("<strong>2</strong>", htmlPage2);
        Assert.Contains("SV011", htmlPage2);
        Assert.Contains("SV018", htmlPage2);
        Assert.DoesNotContain("SV001", htmlPage2); // On page 1
    }

    // ==========================================
    // 3. FULL CRUD & VALIDATION FOR SINHVIEN
    // ==========================================

    [Fact]
    public async Task SinhVien_Details_WithValidId_ReturnsStudentProfileAndHocLuc()
    {
        // Arrange - SV001 has GPA 9.35 (Xuất sắc)
        var client = await _factory.CreateAuthenticatedClientAsync();

        // Act
        var response = await client.GetAsync("/SinhVien/Details/1");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await GetDecodedHtmlAsync(response);
        Assert.Contains("SV001", html);
        Assert.Contains("Nguyễn Văn An", html);
        Assert.Contains("9.35", html);
        Assert.Contains("Xuất sắc", html);
    }

    [Fact]
    public async Task SinhVien_Details_WithNonExistentId_ReturnsNotFound()
    {
        // Arrange
        var client = await _factory.CreateAuthenticatedClientAsync();

        // Act
        var response = await client.GetAsync("/SinhVien/Details/99999");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task SinhVien_Create_Get_ReturnsCreateFormWithLopDropdown()
    {
        // Arrange
        var client = await _factory.CreateAuthenticatedClientAsync();

        // Act
        var response = await client.GetAsync("/SinhVien/Create");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await GetDecodedHtmlAsync(response);
        Assert.Contains("Thêm Mới Hồ Sơ Sinh Viên", html);
        Assert.Contains("name=\"MaSV\"", html);
        Assert.Contains("name=\"HoTen\"", html);
        Assert.Contains("name=\"DiemTrungBinh\"", html);
        Assert.Contains("name=\"LopId\"", html);
    }

    [Fact]
    public async Task SinhVien_Create_Post_WithValidData_CreatesStudentAndRedirects()
    {
        // Arrange
        var client = await _factory.CreateAuthenticatedClientAsync();
        var uniqueMaSV = $"SV_{Guid.NewGuid().ToString("N")[..4].ToUpper()}";
        var studentName = $"Sinh Viên Mới {uniqueMaSV}";
        var studentEmail = $"test_{uniqueMaSV.ToLower()}@student.edu.vn";

        var formData = new Dictionary<string, string>
        {
            { "MaSV", uniqueMaSV },
            { "HoTen", studentName },
            { "NgaySinh", "2003-05-20" },
            { "GioiTinh", "Nam" },
            { "Email", studentEmail },
            { "SoDienThoai", "0912999888" },
            { "DiaChi", "Hà Nội" },
            { "DiemTrungBinh", "8.5" },
            { "LopId", "1" }
        };

        // Act
        var response = await client.PostAsync("/SinhVien/Create", new FormUrlEncodedContent(formData));

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        Assert.Contains("/SinhVien", response.Headers.Location.ToString());

        // Verify in database
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<QuanLySinhVienDbContext>();
        var created = await db.SinhViens.FirstOrDefaultAsync(s => s.MaSV == uniqueMaSV);
        Assert.NotNull(created);
        Assert.Equal(studentName, created.HoTen);
        Assert.Equal(8.5, created.DiemTrungBinh);
    }

    [Fact]
    public async Task SinhVien_Create_Post_WithDuplicateMaSV_ReturnsValidationError()
    {
        // Arrange
        var client = await _factory.CreateAuthenticatedClientAsync();

        var formData = new Dictionary<string, string>
        {
            { "MaSV", "SV001" }, // Already exists
            { "HoTen", "Tên Trùng Mã" },
            { "NgaySinh", "2003-01-01" },
            { "GioiTinh", "Nam" },
            { "Email", "unique_different_email@student.edu.vn" },
            { "DiemTrungBinh", "7.0" },
            { "LopId", "1" }
        };

        // Act
        var response = await client.PostAsync("/SinhVien/Create", new FormUrlEncodedContent(formData));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await GetDecodedHtmlAsync(response);
        Assert.Contains("Mã sinh viên này đã tồn tại", html);
    }

    [Fact]
    public async Task SinhVien_Create_Post_WithDuplicateEmail_ReturnsValidationError()
    {
        // Arrange
        var client = await _factory.CreateAuthenticatedClientAsync();

        var formData = new Dictionary<string, string>
        {
            { "MaSV", $"SV_{Guid.NewGuid().ToString("N")[..4].ToUpper()}" },
            { "HoTen", "Tên Trùng Email" },
            { "NgaySinh", "2003-01-01" },
            { "GioiTinh", "Nam" },
            { "Email", "an.nv@student.edu.vn" }, // Already exists for SV001
            { "DiemTrungBinh", "7.0" },
            { "LopId", "1" }
        };

        // Act
        var response = await client.PostAsync("/SinhVien/Create", new FormUrlEncodedContent(formData));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await GetDecodedHtmlAsync(response);
        Assert.Contains("Email này đã được sử dụng bởi sinh viên khác", html);
    }

    [Theory]
    [InlineData("-0.1")]
    [InlineData("10.1")]
    [InlineData("15.0")]
    public async Task SinhVien_Create_Post_WithInvalidGpa_ReturnsValidationError(string invalidGpa)
    {
        // Arrange
        var client = await _factory.CreateAuthenticatedClientAsync();

        var formData = new Dictionary<string, string>
        {
            { "MaSV", $"SV_{Guid.NewGuid().ToString("N")[..4].ToUpper()}" },
            { "HoTen", "Sinh Viên GPA Lỗi" },
            { "NgaySinh", "2003-01-01" },
            { "GioiTinh", "Nam" },
            { "Email", $"gpa_error_{Guid.NewGuid().ToString("N")[..4]}@student.edu.vn" },
            { "DiemTrungBinh", invalidGpa },
            { "LopId", "1" }
        };

        // Act
        var response = await client.PostAsync("/SinhVien/Create", new FormUrlEncodedContent(formData));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await GetDecodedHtmlAsync(response);
        Assert.True(
            html.Contains("Điểm trung bình phải từ 0.0 đến 10.0") ||
            html.Contains("is not valid") ||
            html.Contains("không hợp lệ") ||
            html.Contains("must be between"),
            "Expected GPA validation error was not found in response.");
    }

    [Fact]
    public async Task SinhVien_Create_Post_WithInvalidLopId_ReturnsValidationError()
    {
        // Arrange
        var client = await _factory.CreateAuthenticatedClientAsync();

        var formData = new Dictionary<string, string>
        {
            { "MaSV", $"SV_{Guid.NewGuid().ToString("N")[..4].ToUpper()}" },
            { "HoTen", "Sinh Viên Lớp Lỗi" },
            { "NgaySinh", "2003-01-01" },
            { "GioiTinh", "Nam" },
            { "Email", $"lop_error_{Guid.NewGuid().ToString("N")[..4]}@student.edu.vn" },
            { "DiemTrungBinh", "7.5" },
            { "LopId", "99999" } // Non-existent class
        };

        // Act
        var response = await client.PostAsync("/SinhVien/Create", new FormUrlEncodedContent(formData));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await GetDecodedHtmlAsync(response);
        Assert.Contains("Vui lòng chọn Lớp học hợp lệ", html);
    }

    [Fact]
    public async Task SinhVien_Edit_Get_WithValidId_ReturnsEditForm()
    {
        // Arrange
        var client = await _factory.CreateAuthenticatedClientAsync();

        // Act
        var response = await client.GetAsync("/SinhVien/Edit/1");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await GetDecodedHtmlAsync(response);
        Assert.Contains("Chỉnh Sửa Hồ Sơ Sinh Viên", html);
        Assert.Contains("SV001", html);
        Assert.Contains("Nguyễn Văn An", html);
    }

    [Fact]
    public async Task SinhVien_Edit_Post_WithValidData_UpdatesStudentAndRedirects()
    {
        // Arrange
        var client = await _factory.CreateAuthenticatedClientAsync();
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<QuanLySinhVienDbContext>();
        var sv = new SinhVien
        {
            MaSV = $"ED_{Guid.NewGuid().ToString("N")[..4].ToUpper()}",
            HoTen = "Sinh Viên Cần Sửa",
            NgaySinh = new DateTime(2004, 1, 1),
            GioiTinh = "Nam",
            Email = $"edit_{Guid.NewGuid().ToString("N")[..4]}@student.edu.vn",
            DiemTrungBinh = 7.0,
            LopId = 1
        };
        db.SinhViens.Add(sv);
        await db.SaveChangesAsync();

        var formData = new Dictionary<string, string>
        {
            { "Id", sv.Id.ToString() },
            { "MaSV", sv.MaSV },
            { "HoTen", "Sinh Viên Đã Được Cập Nhật" },
            { "NgaySinh", "2004-01-01" },
            { "GioiTinh", "Nam" },
            { "Email", sv.Email },
            { "DiemTrungBinh", "9.5" },
            { "LopId", "1" }
        };

        // Act
        var response = await client.PostAsync($"/SinhVien/Edit/{sv.Id}", new FormUrlEncodedContent(formData));

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        // Verify updated in DB
        using var verifyScope = _factory.Services.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<QuanLySinhVienDbContext>();
        var updated = await verifyDb.SinhViens.FindAsync(sv.Id);
        Assert.NotNull(updated);
        Assert.Equal("Sinh Viên Đã Được Cập Nhật", updated.HoTen);
        Assert.Equal(9.5, updated.DiemTrungBinh);
    }

    [Fact]
    public async Task SinhVien_Delete_Post_DeletesStudentAndRedirects()
    {
        // Arrange - Create a disposable student
        var client = await _factory.CreateAuthenticatedClientAsync();
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<QuanLySinhVienDbContext>();
        var disposableStudent = new SinhVien
        {
            MaSV = $"DEL_{Guid.NewGuid().ToString("N")[..4].ToUpper()}",
            HoTen = "Sinh Viên Sẽ Xóa",
            NgaySinh = new DateTime(2004, 1, 1),
            GioiTinh = "Nữ",
            Email = $"delete_sv_{Guid.NewGuid().ToString("N")[..4]}@student.edu.vn",
            DiemTrungBinh = 6.0,
            LopId = 1
        };
        db.SinhViens.Add(disposableStudent);
        await db.SaveChangesAsync();

        // Act - Submit Delete POST
        var response = await client.PostAsync($"/SinhVien/Delete/{disposableStudent.Id}", new FormUrlEncodedContent(new Dictionary<string, string>()));

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        // Verify deleted from DB
        using var verifyScope = _factory.Services.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<QuanLySinhVienDbContext>();
        var deleted = await verifyDb.SinhViens.FindAsync(disposableStudent.Id);
        Assert.Null(deleted);
    }
}
