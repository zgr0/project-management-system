using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using project_management_system.Data;
using project_management_system.Tests.Infrastructure;

namespace project_management_system.Tests.Tests;

public class AuthEndpointsTests : TestBase, IClassFixture<CustomWebApplicationFactory>
{
    public AuthEndpointsTests(CustomWebApplicationFactory factory) : base(factory) { }

    // --- Register ---

    [Fact]
    public async Task Register_ValidRequest_Returns200()
    {
        var client = AnonymousClient();
        var request = new { firstName = "Test", lastName = "User", email = "new@test.com", password = "password123", role = "TeamMember" };

        var response = await client.PostAsJsonAsync("/api/auth/register", request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var responseBody = await response.Content.ReadAsStringAsync();
        responseBody.Should().Contain("Kayıt");
    }

    [Fact]
    public async Task Register_DuplicateEmail_Returns400()
    {
        var client = AnonymousClient();
        var body = new { firstName = "Admin", lastName = "User", email = "admin@demo.com", password = "Demo1234", role = "Admin" };

        var response = await client.PostAsJsonAsync("/api/auth/register", body);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // --- Departments ---

    [Fact]
    public async Task GetDepartments_NoAuth_ReturnsConfiguredList()
    {
        var response = await AnonymousClient().GetAsync("/api/auth/departments");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var departments = await response.Content.ReadFromJsonAsync<string[]>();
        departments.Should().Contain(new[] { "Yönetim", "Ürün", "Yazılım", "Tasarım" });
    }

    [Fact]
    public async Task Register_WithDepartment_StoresIt()
    {
        var client = AnonymousClient();
        var request = new { firstName = "Dept", lastName = "User", email = "dept@test.com", password = "password123", department = "Tasarım" };

        var response = await client.PostAsJsonAsync("/api/auth/register", request);
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var login = await client.PostAsJsonAsync("/api/auth/login", new { email = "dept@test.com", password = "password123" });
        var token = (await login.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("user").GetProperty("token").GetString();

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var limits = await (await client.GetAsync("/api/attachments/limits")).Content.ReadFromJsonAsync<JsonElement>();
        limits.GetProperty("department").GetString().Should().Be("Tasarım");
    }

    [Fact]
    public async Task Register_DepartmentCasingIsNormalized()
    {
        // Matching is ordinal/ignore-case: "ürün" resolves to the configured "Ürün".
        // Note this does NOT fold Turkish dotted/dotless I — "yazIlIm" would be rejected.
        var client = AnonymousClient();
        var request = new { firstName = "Case", lastName = "User", email = "case@test.com", password = "password123", department = "ürün" };

        var response = await client.PostAsJsonAsync("/api/auth/register", request);
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var login = await client.PostAsJsonAsync("/api/auth/login", new { email = "case@test.com", password = "password123" });
        var token = (await login.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("user").GetProperty("token").GetString();

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var limits = await (await client.GetAsync("/api/attachments/limits")).Content.ReadFromJsonAsync<JsonElement>();
        limits.GetProperty("department").GetString().Should().Be("Ürün");
    }

    [Fact]
    public async Task Register_UnknownDepartment_Returns400()
    {
        var request = new { firstName = "Bad", lastName = "User", email = "bad-dept@test.com", password = "password123", department = "Hackerlar" };

        var response = await AnonymousClient().PostAsJsonAsync("/api/auth/register", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        json.GetProperty("message").GetString().Should().Be("Invalid department.");
    }

    [Fact]
    public async Task Register_WithoutDepartment_Returns200()
    {
        var request = new { firstName = "NoDept", lastName = "User", email = "nodept@test.com", password = "password123" };

        var response = await AnonymousClient().PostAsJsonAsync("/api/auth/register", request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    // --- Login ---

    [Fact]
    public async Task Login_ValidCredentials_ReturnsTokenAndUser()
    {
        // Admin accounts are blocked from /api/auth/login (must use /admin/login), so use a non-admin seed user.
        var client = AnonymousClient();
        var body = new { email = "ahmet@demo.com", password = "Demo1234" };

        var response = await client.PostAsJsonAsync("/api/auth/login", body);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        json.GetProperty("user").GetProperty("token").GetString().Should().NotBeNullOrEmpty();
        json.GetProperty("user").GetProperty("email").GetString().Should().Be("ahmet@demo.com");
    }

    [Fact]
    public async Task Login_AdminCredentials_Returns400()
    {
        // Admin accounts must log in via the /admin/login MVC panel, not the JWT API.
        var client = AnonymousClient();
        var body = new { email = "admin@demo.com", password = "Demo1234" };

        var response = await client.PostAsJsonAsync("/api/auth/login", body);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Login_WrongPassword_Returns400()
    {
        var client = AnonymousClient();
        var body = new { email = "admin@demo.com", password = "wrongpassword" };

        var response = await client.PostAsJsonAsync("/api/auth/login", body);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Login_NonExistentEmail_Returns400()
    {
        var client = AnonymousClient();
        var body = new { email = "nobody@demo.com", password = "Demo1234" };

        var response = await client.PostAsJsonAsync("/api/auth/login", body);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // --- Single session (oldest login wins) ---

    /// <summary>Registers a throwaway user and logs in, returning its id and token.</summary>
    private async Task<(int Id, string Token)> RegisterAndLogin(string email)
    {
        var client = AnonymousClient();
        await client.PostAsJsonAsync("/api/auth/register",
            new { firstName = "Session", lastName = "User", email, password = "password123", department = "Ürün" });

        var login = await client.PostAsJsonAsync("/api/auth/login", new { email, password = "password123" });
        login.StatusCode.Should().Be(HttpStatusCode.OK);
        var user = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("user");
        return (user.GetProperty("userId").GetInt32(), user.GetProperty("token").GetString()!);
    }

    private HttpClient ClientWithToken(string token)
    {
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    [Fact]
    public async Task Login_WhileSessionActive_Returns409AndFirstSessionSurvives()
    {
        var first = await RegisterAndLogin("session-a@test.com");

        var second = await AnonymousClient().PostAsJsonAsync("/api/auth/login",
            new { email = "session-a@test.com", password = "password123" });

        second.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await second.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("message").GetString().Should().Contain("already signed in");

        // Oldest login wins: the original session keeps working.
        var stillWorks = await ClientWithToken(first.Token).GetAsync($"/api/tasks/{Task1Id}");
        stillWorks.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Logout_ReleasesSessionAndInvalidatesToken()
    {
        var session = await RegisterAndLogin("session-b@test.com");
        var client = ClientWithToken(session.Token);

        var logout = await client.PostAsync("/api/auth/logout", null);
        logout.StatusCode.Should().Be(HttpStatusCode.OK);

        // The token is dead immediately...
        var reuse = await ClientWithToken(session.Token).GetAsync($"/api/tasks/{Task1Id}");
        reuse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        // ...and the account can sign in again.
        var again = await AnonymousClient().PostAsJsonAsync("/api/auth/login",
            new { email = "session-b@test.com", password = "password123" });
        again.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ChangePassword_InvalidatesExistingToken()
    {
        var session = await RegisterAndLogin("session-c@test.com");
        var client = ClientWithToken(session.Token);

        var changed = await client.PostAsJsonAsync("/api/auth/change-password",
            new { currentPassword = "password123", newPassword = "password456" });
        changed.StatusCode.Should().Be(HttpStatusCode.OK);

        var reuse = await ClientWithToken(session.Token).GetAsync($"/api/tasks/{Task1Id}");
        reuse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Deactivate_InvalidatesExistingToken()
    {
        var session = await RegisterAndLogin("session-d@test.com");

        var deactivated = await AdminClient().PatchAsync($"/api/users/{session.Id}/deactivate", null);
        deactivated.StatusCode.Should().Be(HttpStatusCode.OK);

        var reuse = await ClientWithToken(session.Token).GetAsync($"/api/tasks/{Task1Id}");
        reuse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_AfterSessionExpiry_IsAllowed()
    {
        var session = await RegisterAndLogin("session-e@test.com");

        // Simulate the 8-hour session lapsing without an explicit logout.
        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = db.Users.First(u => u.Email == "session-e@test.com");
            user.ActiveSessionExpiresAt = DateTime.UtcNow.AddMinutes(-1);
            db.SaveChanges();
        }

        var again = await AnonymousClient().PostAsJsonAsync("/api/auth/login",
            new { email = "session-e@test.com", password = "password123" });
        again.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    // --- Change Password ---

    [Fact]
    public async Task ChangePassword_NoAuth_Returns401()
    {
        var client = AnonymousClient();
        var body = new { currentPassword = "Demo1234", newPassword = "NewPass123" };

        var response = await client.PostAsJsonAsync("/api/auth/change-password", body);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ChangePassword_WrongCurrentPassword_Returns400()
    {
        var client = BurakClient();
        var body = new { currentPassword = "WrongPassword", newPassword = "NewPass123" };

        var response = await client.PostAsJsonAsync("/api/auth/change-password", body);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ChangePassword_NewPasswordTooShort_Returns400()
    {
        var client = BurakClient();
        var body = new { currentPassword = "Demo1234", newPassword = "abc" };

        var response = await client.PostAsJsonAsync("/api/auth/change-password", body);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ChangePassword_Valid_Returns200()
    {
        var client = SelinClient();
        var body = new { currentPassword = "Demo1234", newPassword = "NewPass999" };

        var response = await client.PostAsJsonAsync("/api/auth/change-password", body);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
