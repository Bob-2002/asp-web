using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using QuanLySinhVien.Data;
using QuanLySinhVien.Helpers;
using QuanLySinhVien.Models;
using QuanLySinhVien.Tests.Fixtures;
using Xunit;

namespace QuanLySinhVien.Tests.IntegrationTests;

public class Tier5AdversarialTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public Tier5AdversarialTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private static async Task<string> GetDecodedHtmlAsync(HttpResponseMessage response)
    {
        var raw = await response.Content.ReadAsStringAsync();
        return WebUtility.HtmlDecode(raw);
    }

    // =========================================================================
    // 1. ACADEMIC GRADING DECIMAL THRESHOLDS & OUT-OF-RANGE REJECTIONS
    // =========================================================================

    [Theory]
    [InlineData(0.00, "Yếu", "badge bg-danger", 0.0, "F")]
    [InlineData(4.99, "Yếu", "badge bg-danger", 1.0, "D")]
    [InlineData(5.00, "Trung bình", "badge bg-warning text-dark", 1.5, "D+")]
    [InlineData(6.49, "Trung bình", "badge bg-warning text-dark", 2.0, "C")]
    [InlineData(6.50, "Khá", "badge bg-info text-dark", 2.5, "C+")]
    [InlineData(7.99, "Khá", "badge bg-info text-dark", 3.0, "B")]
    [InlineData(8.00, "Giỏi", "badge bg-primary", 3.5, "B+")]
    [InlineData(8.99, "Giỏi", "badge bg-primary", 4.0, "A")]
    [InlineData(9.00, "Xuất sắc", "badge bg-success", 4.0, "A+")]
    [InlineData(10.00, "Xuất sắc", "badge bg-success", 4.0, "A+")]
    public async Task AcademicGrading_ExactDecimalThresholds_ClassifiesAndRendersAccurately(
        double gpa, string expectedHocLuc, string expectedBadge, double expectedHe4, string expectedDiemChu)
    {
        // 1. Unit Oracle check
        Assert.Equal(expectedHocLuc, AcademicGradeHelper.GetHocLuc(gpa));
        Assert.Equal(expectedBadge, AcademicGradeHelper.GetBadgeClass(gpa));
        Assert.Equal(expectedHe4, AcademicGradeHelper.GetDiemHe4(gpa));
        Assert.Equal(expectedDiemChu, AcademicGradeHelper.GetDiemChu(gpa));

        // 2. Integration / End-to-End rendering check
        var client = await _factory.CreateAuthenticatedClientAsync();
        int createdId;
        string uniqueMaSV = $"TH_{Guid.NewGuid().ToString("N")[..4].ToUpper()}";

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<QuanLySinhVienDbContext>();
            var sv = new SinhVien
            {
                MaSV = uniqueMaSV,
                HoTen = $"Sinh Viên Ngưỡng {gpa}",
                NgaySinh = new DateTime(2003, 1, 1),
                GioiTinh = "Nam",
                Email = $"{uniqueMaSV.ToLower()}@test.edu.vn",
                DiemTrungBinh = gpa,
                LopId = 1
            };
            db.SinhViens.Add(sv);
            await db.SaveChangesAsync();
            createdId = sv.Id;
        }

        // Details page verification
        var detailsResp = await client.GetAsync($"/SinhVien/Details/{createdId}");
        Assert.Equal(HttpStatusCode.OK, detailsResp.StatusCode);
        var detailsHtml = await GetDecodedHtmlAsync(detailsResp);

        Assert.Contains(expectedHocLuc, detailsHtml);
        Assert.Contains(gpa.ToString("0.00"), detailsHtml);
    }

    [Theory]
    [InlineData("-0.01")]
    [InlineData("-1.0")]
    [InlineData("-10.0")]
    [InlineData("10.01")]
    [InlineData("10.5")]
    [InlineData("100.0")]
    public async Task AcademicGrading_OutOfRangeGpa_RejectedOnCreateAndEdit(string invalidGpa)
    {
        var client = await _factory.CreateAuthenticatedClientAsync();

        // 1. Test POST Create with invalid GPA
        var createData = new Dictionary<string, string>
        {
            { "MaSV", $"OOR_{Guid.NewGuid().ToString("N")[..4].ToUpper()}" },
            { "HoTen", "Học Sinh Điểm Ngoài Miền" },
            { "NgaySinh", "2003-01-01" },
            { "GioiTinh", "Nam" },
            { "Email", $"oor_{Guid.NewGuid().ToString("N")[..4]}@test.edu.vn" },
            { "DiemTrungBinh", invalidGpa },
            { "LopId", "1" }
        };

        var createResp = await client.PostAsync("/SinhVien/Create", new FormUrlEncodedContent(createData));
        Assert.Equal(HttpStatusCode.OK, createResp.StatusCode);
        var createHtml = await GetDecodedHtmlAsync(createResp);
        Assert.True(
            createHtml.Contains("Điểm trung bình phải từ 0.0 đến 10.0") ||
            createHtml.Contains("is not valid") ||
            createHtml.Contains("không hợp lệ"),
            $"Expected GPA out-of-range validation error for input '{invalidGpa}'.");

        // 2. Test POST Edit with invalid GPA on existing SV001
        var editData = new Dictionary<string, string>
        {
            { "Id", "1" },
            { "MaSV", "SV001" },
            { "HoTen", "Nguyễn Văn An" },
            { "NgaySinh", "2003-01-15" },
            { "GioiTinh", "Nam" },
            { "Email", "an.nv@student.edu.vn" },
            { "DiemTrungBinh", invalidGpa },
            { "LopId", "1" }
        };

        var editResp = await client.PostAsync("/SinhVien/Edit/1", new FormUrlEncodedContent(editData));
        Assert.Equal(HttpStatusCode.OK, editResp.StatusCode);
        var editHtml = await GetDecodedHtmlAsync(editResp);
        Assert.True(
            editHtml.Contains("Điểm trung bình phải từ 0.0 đến 10.0") ||
            editHtml.Contains("is not valid") ||
            editHtml.Contains("không hợp lệ"),
            $"Expected GPA out-of-range validation error on Edit for input '{invalidGpa}'.");
    }

    // =========================================================================
    // 2. RELATIONAL INTEGRITY CONSTRAINTS
    // =========================================================================

    [Fact]
    public async Task RelationalIntegrity_DuplicateMaKhoa_IsRejectedByControllerAndDatabase()
    {
        var client = await _factory.CreateAuthenticatedClientAsync();

        // HTTP POST with existing MaKhoa "CNTT"
        var postData = new Dictionary<string, string>
        {
            { "MaKhoa", "CNTT" },
            { "TenKhoa", "Khoa CNTT Fake" }
        };
        var response = await client.PostAsync("/Khoa/Create", new FormUrlEncodedContent(postData));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await GetDecodedHtmlAsync(response);
        Assert.Contains("Mã khoa này đã tồn tại", html);

        // Database level direct insertion rejection
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<QuanLySinhVienDbContext>();
        db.Khoas.Add(new Khoa { MaKhoa = "CNTT", TenKhoa = "Trùng Khoa DB" });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task RelationalIntegrity_DuplicateMaLop_IsRejectedByControllerAndDatabase()
    {
        var client = await _factory.CreateAuthenticatedClientAsync();

        // HTTP POST with existing MaLop "CNTT-K20A"
        var postData = new Dictionary<string, string>
        {
            { "MaLop", "CNTT-K20A" },
            { "TenLop", "Lớp Trùng Fake" },
            { "KhoaId", "1" }
        };
        var response = await client.PostAsync("/Lop/Create", new FormUrlEncodedContent(postData));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await GetDecodedHtmlAsync(response);
        Assert.Contains("Mã lớp này đã tồn tại", html);

        // Database level direct insertion rejection
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<QuanLySinhVienDbContext>();
        db.Lops.Add(new Lop { MaLop = "CNTT-K20A", TenLop = "Trùng Lop DB", KhoaId = 1 });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task RelationalIntegrity_DuplicateMaSV_IsRejectedByControllerAndDatabase()
    {
        var client = await _factory.CreateAuthenticatedClientAsync();

        // HTTP POST with existing MaSV "SV001"
        var postData = new Dictionary<string, string>
        {
            { "MaSV", "SV001" },
            { "HoTen", "Học Sinh Trùng MaSV" },
            { "NgaySinh", "2003-01-01" },
            { "GioiTinh", "Nam" },
            { "Email", $"unique_{Guid.NewGuid():N}@test.edu.vn" },
            { "DiemTrungBinh", "8.0" },
            { "LopId", "1" }
        };
        var response = await client.PostAsync("/SinhVien/Create", new FormUrlEncodedContent(postData));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await GetDecodedHtmlAsync(response);
        Assert.Contains("Mã sinh viên này đã tồn tại", html);

        // Database level direct insertion rejection
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<QuanLySinhVienDbContext>();
        db.SinhViens.Add(new SinhVien
        {
            MaSV = "SV001",
            HoTen = "Trùng MaSV DB",
            Email = $"db_{Guid.NewGuid():N}@test.edu.vn",
            DiemTrungBinh = 7.0,
            LopId = 1
        });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task RelationalIntegrity_DuplicateEmail_IsRejectedByControllerAndDatabase()
    {
        var client = await _factory.CreateAuthenticatedClientAsync();

        // HTTP POST with existing Email "an.nv@student.edu.vn" (belonging to SV001)
        var postData = new Dictionary<string, string>
        {
            { "MaSV", $"UNIQ_{Guid.NewGuid():N}"[..8].ToUpper() },
            { "HoTen", "Học Sinh Trùng Email" },
            { "NgaySinh", "2003-01-01" },
            { "GioiTinh", "Nam" },
            { "Email", "an.nv@student.edu.vn" },
            { "DiemTrungBinh", "8.0" },
            { "LopId", "1" }
        };
        var response = await client.PostAsync("/SinhVien/Create", new FormUrlEncodedContent(postData));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await GetDecodedHtmlAsync(response);
        Assert.Contains("Email này đã được sử dụng bởi sinh viên khác", html);

        // Database level direct insertion rejection
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<QuanLySinhVienDbContext>();
        db.SinhViens.Add(new SinhVien
        {
            MaSV = $"DB_{Guid.NewGuid():N}"[..8].ToUpper(),
            HoTen = "Trùng Email DB",
            Email = "an.nv@student.edu.vn",
            DiemTrungBinh = 7.0,
            LopId = 1
        });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task RelationalIntegrity_DuplicateUsername_IsRejectedByDatabase()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<QuanLySinhVienDbContext>();

        db.Users.Add(new User
        {
            Username = "admin", // Already exists
            PasswordHash = "dummy_hash",
            FullName = "Fake Duplicate Admin",
            Email = "fake_admin@qlsv.edu.vn",
            Role = "Admin"
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    // =========================================================================
    // 3. CASCADING DELETE BLOCKS
    // =========================================================================

    [Fact]
    public async Task CascadingDelete_DeletingFacultyWithClasses_IsBlocked()
    {
        var client = await _factory.CreateAuthenticatedClientAsync();

        // Faculty 1 (CNTT) has classes CNTT-K20A and CNTT-K20B
        var response = await client.PostAsync("/Khoa/Delete/1", new FormUrlEncodedContent(new Dictionary<string, string>()));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        // Verify redirect goes to Index and shows error flash message
        var indexResp = await client.GetAsync("/Khoa");
        var html = await GetDecodedHtmlAsync(indexResp);
        Assert.Contains("Không thể xóa Khoa vì đang có Lớp học trực thuộc", html);

        // Verify entity remains in database
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<QuanLySinhVienDbContext>();
        var faculty = await db.Khoas.FindAsync(1);
        Assert.NotNull(faculty);
    }

    [Fact]
    public async Task CascadingDelete_DeletingClassWithStudents_IsBlocked()
    {
        var client = await _factory.CreateAuthenticatedClientAsync();

        // Class 1 (CNTT-K20A) has students
        var response = await client.PostAsync("/Lop/Delete/1", new FormUrlEncodedContent(new Dictionary<string, string>()));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        // Verify redirect goes to Index and shows error flash message
        var indexResp = await client.GetAsync("/Lop");
        var html = await GetDecodedHtmlAsync(indexResp);
        Assert.Contains("Không thể xóa Lớp vì đang có Sinh viên đang học", html);

        // Verify entity remains in database
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<QuanLySinhVienDbContext>();
        var lop = await db.Lops.FindAsync(1);
        Assert.NotNull(lop);
    }

    // =========================================================================
    // 4. SECURITY BOUNDARIES: OPEN REDIRECT & CSRF & ANONYMOUS INTRUSION
    // =========================================================================

    [Theory]
    [InlineData("https://evil.attacker.com")]
    [InlineData("http://evil.com")]
    [InlineData("//attacker.com/malicious")]
    [InlineData(@"\\attacker.com\share")]
    [InlineData("javascript:alert(1)")]
    [InlineData("/\\evil.com")]
    public async Task Security_OpenRedirectAttack_IsPreventedByUrlValidation(string maliciousReturnUrl)
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

        var formData = new Dictionary<string, string>
        {
            { "Username", "admin" },
            { "Password", "Admin@123" },
            { "ReturnUrl", maliciousReturnUrl }
        };

        var response = await client.PostAsync("/Account/Login", new FormUrlEncodedContent(formData));

        // Must redirect
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.NotNull(response.Headers.Location);

        var redirectTarget = response.Headers.Location.ToString();

        // Must NOT redirect to malicious URL; must redirect safely to home
        Assert.DoesNotContain("evil.com", redirectTarget, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("attacker.com", redirectTarget, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("javascript:", redirectTarget, StringComparison.OrdinalIgnoreCase);
        Assert.True(redirectTarget == "/" || redirectTarget == "/Home" || redirectTarget.EndsWith("/Home/Index") || redirectTarget == "");
    }

    [Fact]
    public async Task Security_AnonymousIntrusion_RejectsDirectPostToMutatingEndpoints()
    {
        var unauthenticatedClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var postEndpoints = new[]
        {
            "/Khoa/Create",
            "/Khoa/Edit/1",
            "/Khoa/Delete/1",
            "/Lop/Create",
            "/Lop/Edit/1",
            "/Lop/Delete/1",
            "/SinhVien/Create",
            "/SinhVien/Edit/1",
            "/SinhVien/Delete/1"
        };

        foreach (var endpoint in postEndpoints)
        {
            var response = await unauthenticatedClient.PostAsync(endpoint, new FormUrlEncodedContent(new Dictionary<string, string>()));
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.NotNull(response.Headers.Location);
            var loc = response.Headers.Location.ToString();
            Assert.Contains("/Account/Login", loc);
            Assert.Contains("ReturnUrl=", loc);
        }
    }

    [Fact]
    public async Task Security_AntiCsrfTokenEnforcement_RejectsPostWhenAntiforgeryActiveAndMissingToken()
    {
        // Custom factory that keeps standard Antiforgery enabled (BypassAntiforgery = false)
        using var strictFactory = new CustomWebApplicationFactory
        {
            BypassAntiforgery = false
        };

        var client = strictFactory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var loginData = new Dictionary<string, string>
        {
            { "Username", "admin" },
            { "Password", "Admin@123" }
        };

        // POST /Account/Login without token when Antiforgery is enforced
        var response = await client.PostAsync("/Account/Login", new FormUrlEncodedContent(loginData));

        // When ValidateAntiForgeryToken is enforced, missing token yields 400 Bad Request
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // =========================================================================
    // 5. SEARCH & PAGINATION BOUNDARIES
    // =========================================================================

    [Theory]
    [InlineData(9999)]
    [InlineData(100)]
    public async Task SearchPagination_PageIndexBeyondTotalPages_ReturnsEmptyListWithoutCrashing(int outOfBoundsPage)
    {
        var client = await _factory.CreateAuthenticatedClientAsync();

        var response = await client.GetAsync($"/SinhVien?pageNumber={outOfBoundsPage}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var html = await GetDecodedHtmlAsync(response);
        Assert.Contains("Không tìm thấy sinh viên nào phù hợp", html);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-999)]
    public async Task SearchPagination_NegativeOrZeroPageIndex_ClampedToPage1(int invalidPage)
    {
        var client = await _factory.CreateAuthenticatedClientAsync();

        var response = await client.GetAsync($"/SinhVien?pageNumber={invalidPage}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var html = await GetDecodedHtmlAsync(response);
        // Returns page 1 with students
        Assert.Contains("SV001", html);
        Assert.Contains("Nguyễn Văn An", html);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task SearchPagination_EmptySearchString_ReturnsAllRecords(string emptySearch)
    {
        var client = await _factory.CreateAuthenticatedClientAsync();

        int expectedCount;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<QuanLySinhVienDbContext>();
            expectedCount = await db.SinhViens.CountAsync();
        }

        var response = await client.GetAsync($"/SinhVien?searchTerm={Uri.EscapeDataString(emptySearch)}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var html = await GetDecodedHtmlAsync(response);
        Assert.Contains($"Tổng cộng: {expectedCount} sinh viên", html);
        Assert.Contains("SV001", html);
    }

    [Theory]
    [InlineData("' OR '1'='1")]
    [InlineData("'; DROP TABLE SinhViens; --")]
    [InlineData("<script>alert('XSS')</script>")]
    [InlineData("!@#$%^&*()_+=-`~[]{}|;:,.<>?")]
    [InlineData("Nguyễn")]
    [InlineData("Phạm")]
    public async Task SearchPagination_AdversarialSpecialCharactersInSearch_HandledSafelyWithoutExploitation(string attackQuery)
    {
        var client = await _factory.CreateAuthenticatedClientAsync();

        var response = await client.GetAsync($"/SinhVien?searchTerm={Uri.EscapeDataString(attackQuery)}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var html = await GetDecodedHtmlAsync(response);

        // Verify table integrity: database was NOT dropped or damaged
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<QuanLySinhVienDbContext>();
        var studentCount = await db.SinhViens.CountAsync();
        Assert.True(studentCount >= 18, "Database count decreased unexpectedly; possible SQL injection issue.");

        // Vietnamese search query should match Vietnamese students
        if (attackQuery == "Nguyễn")
        {
            Assert.Contains("Nguyễn Văn An", html);
        }
        else if (attackQuery == "Phạm")
        {
            Assert.Contains("Phạm Minh Đức", html);
        }
    }
}
