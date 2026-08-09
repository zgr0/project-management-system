using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Xunit;
using project_management_system.Tests.Infrastructure;

namespace project_management_system.Tests.Tests;

public class UserEndpointTests : TestBase, IClassFixture<CustomWebApplicationFactory>
{
    public UserEndpointTests(CustomWebApplicationFactory factory) : base(factory) { }

    // --- GET /api/users ---

    [Fact]
    public async Task GetAllUsers_NoAuth_Returns401()
    {
        var response = await AnonymousClient().GetAsync("/api/users");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetAllUsers_Authenticated_ReturnsSeedUsers()
    {
        var response = await AdminClient().GetAsync("/api/users");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var users = await response.Content.ReadFromJsonAsync<JsonElement>();
        users.GetArrayLength().Should().Be(7); // 6 core seed users + viewer@demo.com
    }

    // --- POST /api/users/{id}/reset-password ---

    [Fact]
    public async Task ResetPassword_NonAdmin_Returns403()
    {
        var body = new { newPassword = "NewPass123" };
        var response = await BurakClient().PostAsJsonAsync($"/api/users/{BurakId}/reset-password", body);
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task ResetPassword_ShortPassword_Returns400()
    {
        var body = new { newPassword = "abc" };
        var response = await AdminClient().PostAsJsonAsync($"/api/users/{BurakId}/reset-password", body);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ResetPassword_UserNotFound_Returns404()
    {
        var body = new { newPassword = "NewPass123" };
        var response = await AdminClient().PostAsJsonAsync("/api/users/9999/reset-password", body);
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ResetPassword_Admin_Returns200()
    {
        var body = new { newPassword = "AdminReset1" };
        var response = await AdminClient().PostAsJsonAsync($"/api/users/{MuratId}/reset-password", body);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    // --- PATCH /api/users/{id}/role ---

    [Fact]
    public async Task UpdateRole_NonAdmin_Returns403()
    {
        // RoleEnum is a simple type — minimal API binds from query string, not body
        var response = await BurakClient().PatchAsync($"/api/users/{SelinId}/role?newRole=Admin", null);
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task UpdateRole_UserNotFound_Returns404()
    {
        var response = await AdminClient().PatchAsync("/api/users/9999/role?newRole=TeamMember", null);
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task UpdateRole_Admin_Returns200()
    {
        var response = await AdminClient().PatchAsync($"/api/users/{MuratId}/role?newRole=ProjectManager", null);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
