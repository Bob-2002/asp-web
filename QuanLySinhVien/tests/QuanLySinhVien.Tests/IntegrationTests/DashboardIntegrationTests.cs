using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using QuanLySinhVien.Data;
using QuanLySinhVien.Models;
using QuanLySinhVien.Tests.Fixtures;
using Xunit;

namespace QuanLySinhVien.Tests.IntegrationTests;

public class DashboardIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public DashboardIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private static async Task<string> GetDecodedHtmlAsync(HttpResponseMessage response)
    {
        var raw = await response.Content.ReadAsStringAsync();
        return WebUtility.HtmlDecode(raw);
    }

    [Fact]
    public async Task Dashboard_Get_AuthenticatedAdmin_ReturnsSuccess()
    {
        // Arrange
        var client = await _factory.CreateAuthenticatedClientAsync();

        // Act
        var response = await client.GetAsync("/");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await GetDecodedHtmlAsync(response);
        Assert.Contains("Bảng Điều Khiển & Phân Tích Dữ Liệu", html);
    }

    [Fact]
    public async Task Dashboard_Get_Unauthenticated_RedirectsToLogin()
    {
        // Arrange
        var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        // Act
        var response = await client.GetAsync("/");

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Account/Login", response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task Dashboard_VerifiesPresenceOfKpiCardsAndValues()
    {
        // Arrange - Pristine DB state
        await _factory.ResetDatabaseAsync();
        var client = await _factory.CreateAuthenticatedClientAsync();

        // Act
        var response = await client.GetAsync("/");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await GetDecodedHtmlAsync(response);

        // Verify KPI card elements exist
        Assert.Contains("id=\"kpi-total-students\"", html);
        Assert.Contains("id=\"kpi-total-faculties\"", html);
        Assert.Contains("id=\"kpi-total-classes\"", html);
        Assert.Contains("id=\"kpi-average-gpa\"", html);

        // Verify seed values
        Assert.Matches(@"id=""kpi-total-students"">\s*18\s*</h2>", html);
        Assert.Matches(@"id=""kpi-total-faculties"">\s*4\s*</h2>", html);
        Assert.Matches(@"id=""kpi-total-classes"">\s*5\s*</h2>", html);
    }

    [Fact]
    public async Task Dashboard_VerifiesChartJsContainerAndSerializedData()
    {
        // Arrange - Pristine DB state
        await _factory.ResetDatabaseAsync();
        var client = await _factory.CreateAuthenticatedClientAsync();

        // Act
        var response = await client.GetAsync("/");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await GetDecodedHtmlAsync(response);

        // 1. Verify canvas container
        Assert.Contains("<canvas id=\"gradeDistributionChart\"></canvas>", html);

        // 2. Verify serialized data variables in JavaScript
        Assert.Contains("const counts =", html);
        Assert.Contains("const labels =", html);
        Assert.Contains("const colors =", html);

        // 3. Verify labels contain all 5 academic tiers
        Assert.Contains("Xuất sắc", html);
        Assert.Contains("Giỏi", html);
        Assert.Contains("Khá", html);
        Assert.Contains("Trung bình", html);
        Assert.Contains("Yếu", html);

        // 4. Verify Chart.js instantiation script
        Assert.Contains("new Chart(canvas,", html);
        Assert.Contains("type: 'doughnut'", html);
    }

    [Fact]
    public async Task Dashboard_VerifiesFacultyStatisticsBreakdownTable()
    {
        // Arrange
        await _factory.ResetDatabaseAsync();
        var client = await _factory.CreateAuthenticatedClientAsync();

        // Act
        var response = await client.GetAsync("/");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await GetDecodedHtmlAsync(response);

        Assert.Contains("Thống Kê Theo Khoa Đào Tạo", html);
        Assert.Contains("Khoa Công nghệ Thông tin", html);
        Assert.Contains("Khoa Kinh tế & Quản trị Kinh doanh", html);
        Assert.Contains("Khoa Ngoại ngữ & Văn hóa Quốc tế", html);
        Assert.Contains("Khoa Điện tử - Viễn thông", html);
    }

    [Fact]
    public async Task Dashboard_VerifiesTop5StudentsTable()
    {
        // Arrange
        await _factory.ResetDatabaseAsync();
        var client = await _factory.CreateAuthenticatedClientAsync();

        // Act
        var response = await client.GetAsync("/");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await GetDecodedHtmlAsync(response);

        Assert.Contains("Top 5 Sinh Viên Xuất Sắc Nhất", html);
        // Top 1 student is SV003 with GPA 9.60
        Assert.Contains("SV003", html);
        Assert.Contains("Lê Hoàng Nam", html);
        Assert.Contains("9.60", html);
    }

    [Fact]
    public async Task Dashboard_DynamicallyUpdatesWhenStudentAdded()
    {
        // Arrange - Reset DB, then add 1 new student
        await _factory.ResetDatabaseAsync();
        var client = await _factory.CreateAuthenticatedClientAsync();

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<QuanLySinhVienDbContext>();
            var newStudent = new SinhVien
            {
                MaSV = "SV999",
                HoTen = "Sinh Viên Thêm Mới",
                NgaySinh = new DateTime(2003, 1, 1),
                GioiTinh = "Nam",
                Email = "sv999@student.edu.vn",
                DiemTrungBinh = 9.80,
                LopId = 1
            };
            db.SinhViens.Add(newStudent);
            await db.SaveChangesAsync();
        }

        // Act - Request dashboard again
        var response = await client.GetAsync("/");

        // Assert - Total count should be 19 now
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await GetDecodedHtmlAsync(response);
        Assert.Matches(@"id=""kpi-total-students"">\s*19\s*</h2>", html);
    }
}
