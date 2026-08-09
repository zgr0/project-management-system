using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Xunit;
using project_management_system.Tests.Infrastructure;

namespace project_management_system.Tests.Tests;

public class ProjectEndpointsTests : TestBase, IClassFixture<CustomWebApplicationFactory>
{
    public ProjectEndpointsTests(CustomWebApplicationFactory factory) : base(factory) { }

    // --- POST /api/projects ---

    [Fact]
    public async Task CreateProject_NoAuth_Returns401()
    {
        var body = new { name = "X", startDate = DateTime.UtcNow, status = "Active", ownerId = AdminId };
        var response = await AnonymousClient().PostAsJsonAsync("/api/projects", body);
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CreateProject_TeamMember_Returns403()
    {
        var body = new { name = "X", startDate = DateTime.UtcNow, status = "Active", ownerId = BurakId };
        var response = await BurakClient().PostAsJsonAsync("/api/projects", body);
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task CreateProject_EmptyName_Returns400()
    {
        var body = new { name = "", startDate = DateTime.UtcNow, status = "Active", ownerId = AdminId };
        var response = await AdminClient().PostAsJsonAsync("/api/projects", body);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateProject_InvalidOwner_Returns400()
    {
        var body = new { name = "NewProj", startDate = DateTime.UtcNow, status = "Active", ownerId = 9999 };
        var response = await AdminClient().PostAsJsonAsync("/api/projects", body);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateProject_Admin_Returns201()
    {
        var body = new { name = "CI Test Project", startDate = DateTime.UtcNow, status = "Planning", ownerId = AdminId };
        var response = await AdminClient().PostAsJsonAsync("/api/projects", body);
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        json.GetProperty("name").GetString().Should().Be("CI Test Project");
    }

    [Fact]
    public async Task CreateProject_ProjectManager_Returns201()
    {
        var body = new { name = "PM Project", startDate = DateTime.UtcNow, status = "Active", ownerId = AhmetId };
        var response = await AhmetClient().PostAsJsonAsync("/api/projects", body);
        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    // --- GET /api/projects ---

    [Fact]
    public async Task GetProjects_NoAuth_Returns401()
    {
        var response = await AnonymousClient().GetAsync("/api/projects");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetProjects_Admin_SeesAllProjects()
    {
        var response = await AdminClient().GetAsync("/api/projects");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        json.GetProperty("totalCount").GetInt32().Should().Be(3);
    }

    [Fact]
    public async Task GetProjects_TeamMember_SeesOnlyMemberProjects()
    {
        // Burak is member of P1 and P3
        var response = await BurakClient().GetAsync("/api/projects");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        json.GetProperty("totalCount").GetInt32().Should().Be(2);
    }

    [Fact]
    public async Task GetProjects_StatusFilter_ReturnsFiltered()
    {
        var response = await AdminClient().GetAsync("/api/projects?status=Completed");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        json.GetProperty("totalCount").GetInt32().Should().Be(1);
    }

    // --- GET /api/projects/{id} ---

    [Fact]
    public async Task GetProjectById_NoAuth_Returns401()
    {
        var response = await AnonymousClient().GetAsync($"/api/projects/{P1Id}");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetProjectById_NotFound_Returns404()
    {
        var response = await AdminClient().GetAsync("/api/projects/9999");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetProjectById_NonMember_Returns403()
    {
        // Selin is viewer of P2 only, not member of P3 directly... wait
        // Actually: Selin is member of P1 and viewer of P2
        // Murat is member of P1 and P2
        // Let's use Selin trying to access P3 (she's not a member of P3)
        var response = await SelinClient().GetAsync($"/api/projects/{P3Id}");
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task GetProjectById_Member_Returns200WithDetails()
    {
        var response = await ZeynepClient().GetAsync($"/api/projects/{P1Id}");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        json.GetProperty("id").GetInt32().Should().Be(P1Id);
        json.GetProperty("ownerId").GetInt32().Should().Be(ZeynepId);
    }

    // --- PUT /api/projects/{id} ---

    [Fact]
    public async Task UpdateProject_EmptyName_Returns400()
    {
        var body = new { name = "", startDate = DateTime.UtcNow, status = "Active" };
        var response = await AdminClient().PutAsJsonAsync($"/api/projects/{P1Id}", body);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UpdateProject_NotFound_Returns404()
    {
        var body = new { name = "X", startDate = DateTime.UtcNow, status = "Active" };
        var response = await AdminClient().PutAsJsonAsync("/api/projects/9999", body);
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task UpdateProject_NonOwner_Returns403()
    {
        // Burak is a TeamMember and not the owner of P1
        var body = new { name = "Hacked", startDate = DateTime.UtcNow, status = "Active" };
        var response = await BurakClient().PutAsJsonAsync($"/api/projects/{P1Id}", body);
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task UpdateProject_Owner_Returns200()
    {
        // Zeynep owns P1
        var body = new { name = "Updated E-Ticaret", startDate = DateTime.UtcNow, status = "Active" };
        var response = await ZeynepClient().PutAsJsonAsync($"/api/projects/{P1Id}", body);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        json.GetProperty("name").GetString().Should().Be("Updated E-Ticaret");
    }

    // --- DELETE /api/projects/{id} ---

    [Fact]
    public async Task DeleteProject_NonOwner_Returns403()
    {
        var response = await BurakClient().DeleteAsync($"/api/projects/{P1Id}");
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task DeleteProject_NotFound_Returns404()
    {
        var response = await AdminClient().DeleteAsync("/api/projects/9999");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DeleteProject_Admin_Returns200()
    {
        // Create a fresh project to delete
        var body = new { name = "ToDelete", startDate = DateTime.UtcNow, status = "Planning", ownerId = AdminId };
        var created = await AdminClient().PostAsJsonAsync("/api/projects", body);
        var createdJson = await created.Content.ReadFromJsonAsync<JsonElement>();
        var id = createdJson.GetProperty("id").GetInt32();

        var response = await AdminClient().DeleteAsync($"/api/projects/{id}");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    // --- GET /api/projects/{id}/members ---

    [Fact]
    public async Task GetProjectMembers_Returns200WithMembers()
    {
        var response = await AdminClient().GetAsync($"/api/projects/{P1Id}/members");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var members = await response.Content.ReadFromJsonAsync<JsonElement>();
        members.GetArrayLength().Should().Be(5); // zeynep, burak, selin, murat + viewer@demo.com
    }

    // --- POST /api/projects/{id}/members ---

    [Fact]
    public async Task AddMember_NonOwner_Returns403()
    {
        var body = new { userId = SelinId, role = "Member" };
        var response = await BurakClient().PostAsJsonAsync($"/api/projects/{P2Id}/members", body);
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task AddMember_ProjectNotFound_Returns404()
    {
        var body = new { userId = BurakId, role = "Member" };
        var response = await AdminClient().PostAsJsonAsync("/api/projects/9999/members", body);
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task AddMember_InvalidUser_Returns400()
    {
        var body = new { userId = 9999, role = "Member" };
        var response = await AdminClient().PostAsJsonAsync($"/api/projects/{P2Id}/members", body);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task AddMember_AlreadyMember_Returns400()
    {
        // Ahmet is already member of P2
        var body = new { userId = AhmetId, role = "Member" };
        var response = await AdminClient().PostAsJsonAsync($"/api/projects/{P2Id}/members", body);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task AddMember_Valid_Returns201()
    {
        // Add BurakId to P2 (not already a member)
        var body = new { userId = BurakId, role = "Member" };
        var response = await AdminClient().PostAsJsonAsync($"/api/projects/{P2Id}/members", body);
        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    // --- DELETE /api/projects/{projectId}/members/{memberId} ---

    [Fact]
    public async Task RemoveMember_NonOwner_Returns403()
    {
        var response = await BurakClient().DeleteAsync($"/api/projects/{P1Id}/members/1");
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task RemoveMember_NotFound_Returns404()
    {
        var response = await AdminClient().DeleteAsync($"/api/projects/{P1Id}/members/9999");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task RemoveMember_Valid_Returns200()
    {
        // Add a member first, then remove them
        var addBody = new { userId = SelinId, role = "Member" };
        var addResp = await AhmetClient().PostAsJsonAsync($"/api/projects/{P3Id}/members", addBody);
        addResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var addJson = await addResp.Content.ReadFromJsonAsync<JsonElement>();
        var memberId = addJson.GetProperty("id").GetInt32();

        var response = await AhmetClient().DeleteAsync($"/api/projects/{P3Id}/members/{memberId}");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    // --- GET /api/projects/{id}/comments ---

    [Fact]
    public async Task GetProjectComments_Returns200()
    {
        var response = await AdminClient().GetAsync($"/api/projects/{P1Id}/comments");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var comments = await response.Content.ReadFromJsonAsync<JsonElement>();
        comments.GetArrayLength().Should().BeGreaterThanOrEqualTo(1);
    }

    // --- POST /api/projects/{id}/comments ---

    [Fact]
    public async Task CreateProjectComment_EmptyContent_Returns400()
    {
        var body = new { content = "" };
        var response = await ZeynepClient().PostAsJsonAsync($"/api/projects/{P1Id}/comments", body);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateProjectComment_ProjectNotFound_Returns404()
    {
        var body = new { content = "hello" };
        var response = await AdminClient().PostAsJsonAsync("/api/projects/9999/comments", body);
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task CreateProjectComment_NonMember_Returns403()
    {
        // Selin is not a member of P3
        var body = new { content = "hello" };
        var response = await SelinClient().PostAsJsonAsync($"/api/projects/{P3Id}/comments", body);
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task CreateProjectComment_Viewer_Returns403()
    {
        // Global Viewer role is blocked from commenting, even as a project member
        var body = new { content = "I am a viewer" };
        var response = await ViewerClient().PostAsJsonAsync($"/api/projects/{P2Id}/comments", body);
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task CreateProjectComment_Member_Returns201()
    {
        var body = new { content = "Sprint meeting at 3pm" };
        var response = await ZeynepClient().PostAsJsonAsync($"/api/projects/{P1Id}/comments", body);
        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }
}
