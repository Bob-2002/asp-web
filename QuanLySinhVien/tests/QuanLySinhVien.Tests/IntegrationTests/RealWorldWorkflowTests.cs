using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using QuanLySinhVien.Data;
using QuanLySinhVien.Models;
using QuanLySinhVien.Tests.Fixtures;
using Xunit;

namespace QuanLySinhVien.Tests.IntegrationTests;

public class RealWorldWorkflowTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public RealWorldWorkflowTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private static async Task<string> GetDecodedHtmlAsync(HttpResponseMessage response)
    {
        var raw = await response.Content.ReadAsStringAsync();
        return WebUtility.HtmlDecode(raw);
    }

    // =========================================================================
    // SCENARIO 1: COMPLETE ADMIN LIFECYCLE
    // (Login -> Create Khoa -> Create Lop -> Create SinhVien -> Verify on Dashboard)
    // =========================================================================
    [Fact]
    public async Task Scenario1_CompleteAdminLifecycle_CreatesEntitiesAndReflectsOnDashboard()
    {
        // Setup pristine state
        await _factory.ResetDatabaseAsync();

        // 1. Unauthenticated client performs Login
        var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

        var loginFormData = new Dictionary<string, string>
        {
            { "Username", "admin" },
            { "Password", "Admin@123" }
        };
        var loginResponse = await client.PostAsync("/Account/Login", new FormUrlEncodedContent(loginFormData));
        Assert.Equal(HttpStatusCode.Redirect, loginResponse.StatusCode);

        // 2. Create Khoa
        var khoaCode = $"KH_LIFE_{Guid.NewGuid().ToString("N")[..4].ToUpper()}";
        var khoaName = $"Khoa Khoa Học Dữ Liệu {khoaCode}";
        var khoaData = new Dictionary<string, string>
        {
            { "MaKhoa", khoaCode },
            { "TenKhoa", khoaName },
            { "MoTa", "Khoa đào tạo Trí tuệ Nhân tạo và Khoa học Dữ liệu" },
            { "Email", "ai_ds@qlsv.edu.vn" },
            { "SoDienThoai", "0243888999" }
        };
        var createKhoaResponse = await client.PostAsync("/Khoa/Create", new FormUrlEncodedContent(khoaData));
        Assert.Equal(HttpStatusCode.Redirect, createKhoaResponse.StatusCode);

        int newKhoaId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<QuanLySinhVienDbContext>();
            var k = await db.Khoas.FirstAsync(x => x.MaKhoa == khoaCode);
            newKhoaId = k.Id;
        }

        // 3. Create Lop belonging to new Khoa
        var lopCode = $"LOP_AI_{Guid.NewGuid().ToString("N")[..4].ToUpper()}";
        var lopName = $"Lớp AI & BigData {lopCode}";
        var lopData = new Dictionary<string, string>
        {
            { "MaLop", lopCode },
            { "TenLop", lopName },
            { "KhoaId", newKhoaId.ToString() },
            { "NienKhoa", "2024-2028" },
            { "CoVanHocTap", "GS. Viện Trưởng" }
        };
        var createLopResponse = await client.PostAsync("/Lop/Create", new FormUrlEncodedContent(lopData));
        Assert.Equal(HttpStatusCode.Redirect, createLopResponse.StatusCode);

        int newLopId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<QuanLySinhVienDbContext>();
            var l = await db.Lops.FirstAsync(x => x.MaLop == lopCode);
            newLopId = l.Id;
        }

        // 4. Create SinhVien with Outstanding GPA (9.95)
        var studentCode = $"SV_TOP_{Guid.NewGuid().ToString("N")[..4].ToUpper()}";
        var studentName = "Nguyễn Thủ Khoa Toàn Trường";
        var studentData = new Dictionary<string, string>
        {
            { "MaSV", studentCode },
            { "HoTen", studentName },
            { "NgaySinh", "2004-10-10" },
            { "GioiTinh", "Nam" },
            { "Email", $"top_{Guid.NewGuid().ToString("N")[..4]}@student.edu.vn" },
            { "SoDienThoai", "0999888777" },
            { "DiaChi", "Hà Nội" },
            { "DiemTrungBinh", "9.95" },
            { "LopId", newLopId.ToString() }
        };
        var createSvResponse = await client.PostAsync("/SinhVien/Create", new FormUrlEncodedContent(studentData));
        Assert.Equal(HttpStatusCode.Redirect, createSvResponse.StatusCode);

        // 5. Navigate to Dashboard and verify full state propagation
        var dashboardResponse = await client.GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, dashboardResponse.StatusCode);
        var dashboardHtml = await GetDecodedHtmlAsync(dashboardResponse);

        // 18 seed + 1 = 19 students
        Assert.Matches(@"id=""kpi-total-students"">\s*19\s*</h2>", dashboardHtml);
        // 4 seed + 1 = 5 faculties
        Assert.Matches(@"id=""kpi-total-faculties"">\s*5\s*</h2>", dashboardHtml);
        // 5 seed + 1 = 6 classes
        Assert.Matches(@"id=""kpi-total-classes"">\s*6\s*</h2>", dashboardHtml);

        // Top 1 student on dashboard must be our new student with GPA 9.95
        Assert.Contains(studentCode, dashboardHtml);
        Assert.Contains(studentName, dashboardHtml);
        Assert.Contains("9.95", dashboardHtml);
    }

    // =========================================================================
    // SCENARIO 2: MULTI-STEP FILTER & SEARCH WITH PAGINATION TRAVERSAL
    // =========================================================================
    [Fact]
    public async Task Scenario2_MultiStepFilterAndSearch_WithPaginationTraversal()
    {
        await _factory.ResetDatabaseAsync();
        var client = await _factory.CreateAuthenticatedClientAsync();

        // Step 1: Initial query returns 18 students across 2 pages
        var page1 = await client.GetAsync("/SinhVien?pageNumber=1");
        var htmlPage1 = await GetDecodedHtmlAsync(page1);
        Assert.Contains("<strong>18</strong>", htmlPage1);
        Assert.Contains("<strong>1</strong>", htmlPage1);
        Assert.Contains("<strong>2</strong>", htmlPage1);

        // Step 2: Navigate to Page 2
        var page2 = await client.GetAsync("/SinhVien?pageNumber=2");
        var htmlPage2 = await GetDecodedHtmlAsync(page2);
        Assert.Contains("Hiển thị trang", htmlPage2);
        Assert.Contains("<strong>2</strong>", htmlPage2);
        Assert.Contains("SV011", htmlPage2);

        // Step 3: Filter by Khoa 1 (CNTT - classes CNTT-K20A and CNTT-K20B)
        var khoaFilterResponse = await client.GetAsync("/SinhVien?khoaId=1");
        var htmlKhoa = await GetDecodedHtmlAsync(khoaFilterResponse);
        // Khoa 1 has 7 students (SV001, SV003, SV004, SV006, SV008, SV010, SV013, SV016, SV017) -> Fits in 1 page (size 10)
        Assert.Contains("SV001", htmlKhoa);
        Assert.DoesNotContain("SV002", htmlKhoa); // Belongs to KTKD

        // Step 4: Filter narrower by Lop 1 (CNTT-K20A)
        var lopFilterResponse = await client.GetAsync("/SinhVien?khoaId=1&lopId=1");
        var htmlLop = await GetDecodedHtmlAsync(lopFilterResponse);
        Assert.Contains("SV001", htmlLop); // CNTT-K20A
        Assert.DoesNotContain("SV003", htmlLop); // CNTT-K20B

        // Step 5: Combine with searchTerm "An"
        var combinedResponse = await client.GetAsync("/SinhVien?khoaId=1&lopId=1&searchTerm=An");
        var htmlCombined = await GetDecodedHtmlAsync(combinedResponse);
        Assert.Contains("SV001", htmlCombined);
        Assert.Contains("Nguyễn Văn An", htmlCombined);
        Assert.DoesNotContain("SV004", htmlCombined); // Phạm Minh Đức (does not match "An")
    }

    // =========================================================================
    // SCENARIO 3: ACADEMIC GRADING DISTRIBUTION BOUNDARY AUDIT
    // (Boundary testing at 4.99, 5.0, 6.49, 6.50, 7.99, 8.00, 8.99, 9.00)
    // =========================================================================
    [Theory]
    [InlineData("SV_B01", 4.99, "Yếu")]
    [InlineData("SV_B02", 5.00, "Trung bình")]
    [InlineData("SV_B03", 6.49, "Trung bình")]
    [InlineData("SV_B04", 6.50, "Khá")]
    [InlineData("SV_B05", 7.99, "Khá")]
    [InlineData("SV_B06", 8.00, "Giỏi")]
    [InlineData("SV_B07", 8.99, "Giỏi")]
    [InlineData("SV_B08", 9.00, "Xuất sắc")]
    public async Task Scenario3_AcademicGradingDistribution_BoundaryAudit(string maSV, double gpa, string expectedHocLuc)
    {
        var client = await _factory.CreateAuthenticatedClientAsync();

        // 1. Enroll boundary student via DB context
        int studentId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<QuanLySinhVienDbContext>();
            var student = new SinhVien
            {
                MaSV = $"{maSV}_{Guid.NewGuid().ToString("N")[..4].ToUpper()}",
                HoTen = $"Sinh Viên Ngưỡng {gpa}",
                NgaySinh = new DateTime(2004, 1, 1),
                GioiTinh = "Nam",
                Email = $"b_{Guid.NewGuid().ToString("N")[..6]}@student.edu.vn",
                DiemTrungBinh = gpa,
                LopId = 1
            };
            db.SinhViens.Add(student);
            await db.SaveChangesAsync();
            studentId = student.Id;
        }

        // 2. Fetch student details via HTTP GET
        var detailsResponse = await client.GetAsync($"/SinhVien/Details/{studentId}");
        Assert.Equal(HttpStatusCode.OK, detailsResponse.StatusCode);
        var html = await GetDecodedHtmlAsync(detailsResponse);

        // 3. Assert exact academic classification rendered on profile
        Assert.Contains(expectedHocLuc, html);
    }

    // =========================================================================
    // SCENARIO 4: RELATIONAL INTEGRITY GUARD REJECTION TESTS
    // (Full deletion lifecycle with relational integrity enforcement)
    // =========================================================================
    [Fact]
    public async Task Scenario4_RelationalIntegrityGuard_RejectionAndOrderedCleanup()
    {
        var client = await _factory.CreateAuthenticatedClientAsync();

        // Step 1: Create an isolated Khoa -> Lop -> SinhVien hierarchy
        int guardKhoaId, guardLopId, guardSvId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<QuanLySinhVienDbContext>();
            var k = new Khoa
            {
                MaKhoa = $"GRD_{Guid.NewGuid().ToString("N")[..4].ToUpper()}",
                TenKhoa = "Khoa Bảo Vệ Quan Hệ",
                Email = "guard@qlsv.edu.vn"
            };
            db.Khoas.Add(k);
            await db.SaveChangesAsync();
            guardKhoaId = k.Id;

            var l = new Lop
            {
                MaLop = $"GRD_{Guid.NewGuid().ToString("N")[..4].ToUpper()}",
                TenLop = "Lớp Bảo Vệ Quan Hệ",
                KhoaId = guardKhoaId,
                NienKhoa = "2024-2028"
            };
            db.Lops.Add(l);
            await db.SaveChangesAsync();
            guardLopId = l.Id;

            var s = new SinhVien
            {
                MaSV = $"GRD_{Guid.NewGuid().ToString("N")[..4].ToUpper()}",
                HoTen = "Sinh Viên Bảo Vệ Quan Hệ",
                NgaySinh = new DateTime(2004, 1, 1),
                GioiTinh = "Nam",
                Email = $"grd_{Guid.NewGuid().ToString("N")[..4]}@student.edu.vn",
                DiemTrungBinh = 8.0,
                LopId = guardLopId
            };
            db.SinhViens.Add(s);
            await db.SaveChangesAsync();
            guardSvId = s.Id;
        }

        // Step 2: Attempt deleting Khoa while Lop exists -> REJECTED
        var deleteKhoaResp = await client.PostAsync($"/Khoa/Delete/{guardKhoaId}", new FormUrlEncodedContent(new Dictionary<string, string>()));
        Assert.Equal(HttpStatusCode.Redirect, deleteKhoaResp.StatusCode);
        var khoaIndexHtml = await GetDecodedHtmlAsync(await client.GetAsync("/Khoa"));
        Assert.Contains("Không thể xóa Khoa vì đang có Lớp học trực thuộc", khoaIndexHtml);

        // Step 3: Attempt deleting Lop while SinhVien exists -> REJECTED
        var deleteLopResp = await client.PostAsync($"/Lop/Delete/{guardLopId}", new FormUrlEncodedContent(new Dictionary<string, string>()));
        Assert.Equal(HttpStatusCode.Redirect, deleteLopResp.StatusCode);
        var lopIndexHtml = await GetDecodedHtmlAsync(await client.GetAsync("/Lop"));
        Assert.Contains("Không thể xóa Lớp vì đang có Sinh viên đang học", lopIndexHtml);

        // Step 4: Delete SinhVien first -> SUCCEEDS
        var deleteSvResp = await client.PostAsync($"/SinhVien/Delete/{guardSvId}", new FormUrlEncodedContent(new Dictionary<string, string>()));
        Assert.Equal(HttpStatusCode.Redirect, deleteSvResp.StatusCode);

        // Verify SinhVien removed from DB
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<QuanLySinhVienDbContext>();
            Assert.Null(await db.SinhViens.FindAsync(guardSvId));
        }

        // Step 5: Now delete Lop (no students remaining) -> SUCCEEDS
        var deleteLopAgainResp = await client.PostAsync($"/Lop/Delete/{guardLopId}", new FormUrlEncodedContent(new Dictionary<string, string>()));
        Assert.Equal(HttpStatusCode.Redirect, deleteLopAgainResp.StatusCode);

        // Verify Lop removed from DB
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<QuanLySinhVienDbContext>();
            Assert.Null(await db.Lops.FindAsync(guardLopId));
        }

        // Step 6: Now delete Khoa (no classes remaining) -> SUCCEEDS
        var deleteKhoaAgainResp = await client.PostAsync($"/Khoa/Delete/{guardKhoaId}", new FormUrlEncodedContent(new Dictionary<string, string>()));
        Assert.Equal(HttpStatusCode.Redirect, deleteKhoaAgainResp.StatusCode);

        // Verify Khoa removed from DB
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<QuanLySinhVienDbContext>();
            Assert.Null(await db.Khoas.FindAsync(guardKhoaId));
        }
    }

    // =========================================================================
    // SCENARIO 5: UNAUTHORIZED INTRUSION ATTEMPTS ACROSS ALL ROUTES
    // =========================================================================
    [Theory]
    [InlineData("GET", "/")]
    [InlineData("GET", "/Khoa")]
    [InlineData("GET", "/Khoa/Details/1")]
    [InlineData("GET", "/Khoa/Create")]
    [InlineData("POST", "/Khoa/Create")]
    [InlineData("GET", "/Khoa/Edit/1")]
    [InlineData("POST", "/Khoa/Edit/1")]
    [InlineData("GET", "/Khoa/Delete/1")]
    [InlineData("POST", "/Khoa/Delete/1")]
    [InlineData("GET", "/Lop")]
    [InlineData("GET", "/Lop/Details/1")]
    [InlineData("GET", "/Lop/Create")]
    [InlineData("POST", "/Lop/Create")]
    [InlineData("GET", "/Lop/Edit/1")]
    [InlineData("POST", "/Lop/Edit/1")]
    [InlineData("GET", "/Lop/Delete/1")]
    [InlineData("POST", "/Lop/Delete/1")]
    [InlineData("GET", "/SinhVien")]
    [InlineData("GET", "/SinhVien/Details/1")]
    [InlineData("GET", "/SinhVien/Create")]
    [InlineData("POST", "/SinhVien/Create")]
    [InlineData("GET", "/SinhVien/Edit/1")]
    [InlineData("POST", "/SinhVien/Edit/1")]
    [InlineData("GET", "/SinhVien/Delete/1")]
    [InlineData("POST", "/SinhVien/Delete/1")]
    public async Task Scenario5_UnauthorizedIntrusionAttempts_RedirectedToLogin(string method, string url)
    {
        // Arrange - Completely unauthenticated client
        var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        // Act
        HttpResponseMessage response;
        if (method == "POST")
        {
            response = await client.PostAsync(url, new FormUrlEncodedContent(new Dictionary<string, string>()));
        }
        else
        {
            response = await client.GetAsync(url);
        }

        // Assert - Unauthorized access redirected to login
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        var location = response.Headers.Location.ToString();
        Assert.Contains("/Account/Login", location);
        Assert.Contains("ReturnUrl=", location);
    }
}
