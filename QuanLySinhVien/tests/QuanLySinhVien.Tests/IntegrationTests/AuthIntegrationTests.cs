using System.Net;
using Microsoft.AspNetCore.Hosting;
using QuanLySinhVien.Tests.Fixtures;
using Xunit;

namespace QuanLySinhVien.Tests.IntegrationTests;

public class AuthIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public AuthIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/Khoa")]
    [InlineData("/Khoa/Create")]
    [InlineData("/Lop")]
    [InlineData("/Lop/Create")]
    [InlineData("/SinhVien")]
    [InlineData("/SinhVien/Create")]
    public async Task UnauthenticatedAccess_ToProtectedRoutes_RedirectsToLogin(string protectedRoute)
    {
        // Arrange
        var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        // Act
        var response = await client.GetAsync(protectedRoute);

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        var location = response.Headers.Location.ToString();
        Assert.Contains("/Account/Login", location);
        Assert.Contains("ReturnUrl=", location);
    }

    [Fact]
    public async Task GetLogin_AnonymousUser_ReturnsSuccessAndLoginForm()
    {
        // Arrange
        var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        // Act
        var response = await client.GetAsync("/Account/Login");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("<form", html);
        Assert.Contains("name=\"Username\"", html);
        Assert.Contains("name=\"Password\"", html);
    }

    [Fact]
    public async Task ValidLogin_WithAdminCredentials_IssuesAuthCookieAndAllowsAccess()
    {
        // Arrange
        var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

        var formData = new Dictionary<string, string>
        {
            { "Username", "admin" },
            { "Password", "Admin@123" },
            { "RememberMe", "false" }
        };

        // Act - Submit login
        var loginResponse = await client.PostAsync("/Account/Login", new FormUrlEncodedContent(formData));

        // Assert - Redirect issued
        Assert.Equal(HttpStatusCode.Redirect, loginResponse.StatusCode);
        Assert.True(loginResponse.Headers.Contains("Set-Cookie"));
        var cookies = loginResponse.Headers.GetValues("Set-Cookie").ToList();
        Assert.Contains(cookies, c => c.Contains("QLSV_AuthCookie"));

        // Act - Access protected route with the authenticated client
        var protectedResponse = await client.GetAsync("/");

        // Assert - Successfully access protected page (HTTP 200)
        Assert.Equal(HttpStatusCode.OK, protectedResponse.StatusCode);
        var html = await protectedResponse.Content.ReadAsStringAsync();
        Assert.Contains("Bảng Điều Khiển &amp; Phân Tích Dữ Liệu", html);
    }

    [Fact]
    public async Task ValidLogin_WithReturnUrl_RedirectsToOriginalRequestedUrl()
    {
        // Arrange
        var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

        var formData = new Dictionary<string, string>
        {
            { "Username", "admin" },
            { "Password", "Admin@123" },
            { "ReturnUrl", "/SinhVien" }
        };

        // Act
        var loginResponse = await client.PostAsync("/Account/Login", new FormUrlEncodedContent(formData));

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, loginResponse.StatusCode);
        Assert.NotNull(loginResponse.Headers.Location);
        Assert.Equal("/SinhVien", loginResponse.Headers.Location.ToString());
    }

    [Theory]
    [InlineData("admin", "WrongPassword!")]
    [InlineData("non_existent_user", "Admin@123")]
    [InlineData("hacker", "password123")]
    public async Task InvalidLogin_WrongCredentials_ReturnsValidationError(string username, string password)
    {
        // Arrange
        var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

        var formData = new Dictionary<string, string>
        {
            { "Username", username },
            { "Password", password }
        };

        // Act
        var response = await client.PostAsync("/Account/Login", new FormUrlEncodedContent(formData));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var rawHtml = await response.Content.ReadAsStringAsync();
        var html = WebUtility.HtmlDecode(rawHtml);
        Assert.Contains("Tên đăng nhập hoặc mật khẩu không chính xác.", html);

        // Verify auth cookie was NOT issued
        if (response.Headers.Contains("Set-Cookie"))
        {
            var cookies = response.Headers.GetValues("Set-Cookie").ToList();
            Assert.DoesNotContain(cookies, c => c.Contains("QLSV_AuthCookie="));
        }
    }

    [Fact]
    public async Task InvalidLogin_EmptyFields_ReturnsValidationErrors()
    {
        // Arrange
        var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var formData = new Dictionary<string, string>
        {
            { "Username", "" },
            { "Password", "" }
        };

        // Act
        var response = await client.PostAsync("/Account/Login", new FormUrlEncodedContent(formData));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var rawHtml = await response.Content.ReadAsStringAsync();
        var html = WebUtility.HtmlDecode(rawHtml);
        Assert.Contains("Vui lòng nhập tên đăng nhập", html);
        Assert.Contains("Vui lòng nhập mật khẩu", html);
    }

    [Fact]
    public async Task Logout_ClearsSessionAndRevokesAccess()
    {
        // Arrange - Log in as admin
        var client = await _factory.CreateAuthenticatedClientAsync();

        // Verify protected access works
        var homeBefore = await client.GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, homeBefore.StatusCode);

        // Act - Log out via POST
        var logoutResponse = await client.PostAsync("/Account/Logout", new FormUrlEncodedContent(new Dictionary<string, string>()));

        // Assert - Redirected to login
        Assert.Equal(HttpStatusCode.Redirect, logoutResponse.StatusCode);
        Assert.NotNull(logoutResponse.Headers.Location);
        Assert.Contains("/Account/Login", logoutResponse.Headers.Location.ToString());

        // Act - Try to access protected route again
        var homeAfter = await client.GetAsync("/");

        // Assert - Access revoked, redirected to login
        Assert.Equal(HttpStatusCode.Redirect, homeAfter.StatusCode);
        Assert.NotNull(homeAfter.Headers.Location);
        Assert.Contains("/Account/Login", homeAfter.Headers.Location.ToString());
    }

    [Fact]
    public async Task LogoutGet_IsRejectedAndDoesNotRevokeAccess()
    {
        // Arrange - Log in as admin
        var client = await _factory.CreateAuthenticatedClientAsync();

        // Act - Attempt to log out via GET (must be blocked to prevent Logout CSRF)
        var logoutResponse = await client.GetAsync("/Account/Logout");

        // Assert - Rejected with 404 NotFound or 405 MethodNotAllowed
        Assert.True(
            logoutResponse.StatusCode == HttpStatusCode.NotFound ||
            logoutResponse.StatusCode == HttpStatusCode.MethodNotAllowed,
            $"Expected 404 or 405 for GET /Account/Logout, got {(int)logoutResponse.StatusCode} {logoutResponse.StatusCode}");

        // Verify session is still active
        var homeAfter = await client.GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, homeAfter.StatusCode);
    }

    [Fact]
    public async Task GetLogin_InProductionEnvironment_HidesDefaultAdminCredentials()
    {
        // Arrange
        using var prodFactory = _factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(Microsoft.Extensions.Hosting.Environments.Production);
        });
        var client = prodFactory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        // Act
        var response = await client.GetAsync("/Account/Login");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
        Assert.DoesNotContain("Admin@123", html);
        Assert.DoesNotContain("Viewer@123", html);
        Assert.DoesNotContain("Tài khoản thử nghiệm", html);
    }

    [Theory]
    [InlineData("/SinhVien/Create")]
    [InlineData("/SinhVien/Edit/1")]
    [InlineData("/SinhVien/Delete/1")]
    [InlineData("/Khoa/Create")]
    [InlineData("/Lop/Create")]
    public async Task ViewerUser_AccessingAdminOnlyRoutes_IsDeniedOrRedirectedToAccessDenied(string adminRoute)
    {
        // Arrange - Log in as Viewer (read-only role)
        var client = await _factory.CreateAuthenticatedClientAsync("viewer", "Viewer@123");

        // Act
        var response = await client.GetAsync(adminRoute);

        // Assert - Cookie Auth redirects to /Account/AccessDenied (302) or returns 403 Forbidden
        Assert.True(
            response.StatusCode == HttpStatusCode.Forbidden ||
            (response.StatusCode == HttpStatusCode.Redirect &&
             response.Headers.Location != null &&
             response.Headers.Location.ToString().Contains("/Account/AccessDenied")),
            $"Expected 403 or Redirect to /Account/AccessDenied for Viewer accessing {adminRoute}, got {(int)response.StatusCode} ({response.Headers.Location})");
    }

    [Fact]
    public async Task ViewerUser_CanViewLists_AndAdminActionButtonsAreHidden()
    {
        // Arrange - Log in as Viewer
        var client = await _factory.CreateAuthenticatedClientAsync("viewer", "Viewer@123");

        // Act
        var svResponse = await client.GetAsync("/SinhVien");
        var khoaResponse = await client.GetAsync("/Khoa");
        var lopResponse = await client.GetAsync("/Lop");

        // Assert - Can view all list pages
        Assert.Equal(HttpStatusCode.OK, svResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, khoaResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, lopResponse.StatusCode);

        var svHtml = WebUtility.HtmlDecode(await svResponse.Content.ReadAsStringAsync());
        Assert.DoesNotContain("/SinhVien/Create", svHtml);
        Assert.DoesNotContain("/SinhVien/Edit/", svHtml);
        Assert.DoesNotContain("/SinhVien/Delete/", svHtml);
        Assert.Contains("/SinhVien/Details/", svHtml);
    }
}
