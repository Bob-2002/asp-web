using System.Data.Common;
using System.Net.Http.Headers;
using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using QuanLySinhVien.Data;
using QuanLySinhVien.Models;

namespace QuanLySinhVien.Tests.Fixtures;

public class AllowAllAntiforgery : IAntiforgery
{
    public AntiforgeryTokenSet GetAndStoreTokens(HttpContext httpContext)
    {
        return new AntiforgeryTokenSet("test-token", "test-cookie", "__RequestVerificationToken", "X-CSRF-TOKEN");
    }

    public AntiforgeryTokenSet GetTokens(HttpContext httpContext)
    {
        return new AntiforgeryTokenSet("test-token", "test-cookie", "__RequestVerificationToken", "X-CSRF-TOKEN");
    }

    public Task<bool> IsRequestValidAsync(HttpContext httpContext)
    {
        return Task.FromResult(true);
    }

    public void SetCookieTokenAndHeader(HttpContext httpContext)
    {
    }

    public Task ValidateRequestAsync(HttpContext httpContext)
    {
        return Task.CompletedTask;
    }
}

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    private SqliteConnection? _connection;

    public bool BypassAntiforgery { get; set; } = true;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(services =>
        {
            // 1. Remove existing DbContext registrations
            var descriptors = services.Where(d =>
                d.ServiceType == typeof(DbContextOptions<QuanLySinhVienDbContext>) ||
                d.ServiceType == typeof(DbContextOptions) ||
                d.ServiceType == typeof(QuanLySinhVienDbContext)).ToList();

            foreach (var descriptor in descriptors)
            {
                services.Remove(descriptor);
            }

            // 2. Open dedicated SQLite in-memory connection that stays open for factory lifetime
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();

            services.AddDbContext<QuanLySinhVienDbContext>(options =>
            {
                options.UseSqlite(_connection);
            });

            // 3. Antiforgery bypass if enabled
            if (BypassAntiforgery)
            {
                var antiforgeryDescriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IAntiforgery));
                if (antiforgeryDescriptor != null)
                {
                    services.Remove(antiforgeryDescriptor);
                }
                services.AddSingleton<IAntiforgery, AllowAllAntiforgery>();
            }

            // 4. Configure HtmlEncoder for full Unicode range (Vietnamese text fidelity)
            services.AddSingleton(System.Text.Encodings.Web.HtmlEncoder.Create(System.Text.Unicode.UnicodeRanges.All));
        });
    }

    public async Task ResetDatabaseAsync()
    {
        using var scope = Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<QuanLySinhVienDbContext>();
        await context.Database.EnsureDeletedAsync();
        await DbInitializer.InitializeAsync(context);
    }

    public async Task<HttpClient> CreateAuthenticatedClientAsync(string username = "admin", string password = "Admin@123")
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

        var loginContent = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            { "Username", username },
            { "Password", password },
            { "RememberMe", "false" }
        });

        var loginResponse = await client.PostAsync("/Account/Login", loginContent);

        // Verify login response redirects (indicating successful authentication)
        if (loginResponse.StatusCode != System.Net.HttpStatusCode.Redirect && 
            loginResponse.StatusCode != System.Net.HttpStatusCode.Found &&
            loginResponse.StatusCode != System.Net.HttpStatusCode.SeeOther)
        {
            var body = await loginResponse.Content.ReadAsStringAsync();
            throw new InvalidOperationException($"Failed to authenticate test client. Status: {loginResponse.StatusCode}, Body: {body}");
        }

        return client;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _connection?.Close();
            _connection?.Dispose();
            _connection = null;
        }
    }
}
