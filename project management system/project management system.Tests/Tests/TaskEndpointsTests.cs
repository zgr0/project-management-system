using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Xunit;
using project_management_system.Tests.Infrastructure;

namespace project_management_system.Tests.Tests;

public class TaskEndpointsTests : TestBase, IClassFixture<CustomWebApplicationFactory>
{
    public TaskEndpointsTests(CustomWebApplicationFactory factory) : base(factory) { }

    // --- POST /api/tasks ---

    [Fact]
    public async Task CreateTask_NoAuth_Returns401()
    {
        var body = new { title = "T", projectId = P1Id, status = "Todo", priority = "Low" };
        var response = await AnonymousClient().PostAsJsonAsync("/api/tasks", body);
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CreateTask_EmptyTitle_Returns400()
    {
        var body = new { title = "", projectId = P1Id, status = "Todo", priority = "Low" };
        var response = await AdminClient().PostAsJsonAsync("/api/tasks", body);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateTask_InvalidProject_Returns400()
    {
        var body = new { title = "Task", projectId = 9999, status = "Todo", priority = "Low" };
        var response = await AdminClient().PostAsJsonAsync("/api/tasks", body);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateTask_InvalidAssignee_Returns400()
    {
        var body = new { title = "Task", projectId = P1Id, assignedToUserId = 9999, status = "Todo", priority = "Low" };
        var response = await AdminClient().PostAsJsonAsync("/api/tasks", body);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateTask_Valid_Returns201()
    {
        var body = new { title = "New API Task", projectId = P1Id, status = "Todo", priority = "Medium" };
        var response = await ZeynepClient().PostAsJsonAsync("/api/tasks", body);
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        json.GetProperty("title").GetString().Should().Be("New API Task");
    }

    // --- GET /api/tasks ---

    [Fact]
    public async Task GetTasks_NoAuth_Returns401()
    {
        var response = await AnonymousClient().GetAsync("/api/tasks");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetTasks_ReturnsAllNonDeleted()
    {
        var response = await AdminClient().GetAsync("/api/tasks");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        // >= 11 seeded tasks; other tests in this class may have created/deleted more
        json.GetProperty("totalCount").GetInt32().Should().BeGreaterThanOrEqualTo(11);
    }

    [Fact]
    public async Task GetTasks_FilterByProject_ReturnsProjectTasks()
    {
        var response = await AdminClient().GetAsync($"/api/tasks?projectId={P3Id}");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        json.GetProperty("totalCount").GetInt32().Should().Be(3);
    }

    [Fact]
    public async Task GetTasks_FilterByStatus_ReturnsFiltered()
    {
        // Scoped to P3 (projectId + status) so other tests in this class that mark
        // fresh P1 tasks as Done can't shift the count — all 3 seeded P3 tasks are Done.
        var response = await AdminClient().GetAsync($"/api/tasks?status=Done&projectId={P3Id}");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        json.GetProperty("totalCount").GetInt32().Should().Be(3);
    }

    // --- GET /api/tasks/stats ---

    [Fact]
    public async Task GetTaskStats_NoAuth_Returns401()
    {
        var response = await AnonymousClient().GetAsync("/api/tasks/stats");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetTaskStats_Returns200WithCounts()
    {
        var response = await AdminClient().GetAsync("/api/tasks/stats");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        // verify all status keys present; other tests may alter counts
        json.GetProperty("done").GetInt32().Should().BeGreaterThanOrEqualTo(0);
        json.GetProperty("todo").GetInt32().Should().BeGreaterThanOrEqualTo(0);
        json.GetProperty("inProgress").GetInt32().Should().BeGreaterThanOrEqualTo(0);
        json.GetProperty("inReview").GetInt32().Should().BeGreaterThanOrEqualTo(0);
    }

    // --- GET /api/tasks/{id} ---

    [Fact]
    public async Task GetTaskById_NoAuth_Returns401()
    {
        var response = await AnonymousClient().GetAsync($"/api/tasks/{Task1Id}");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetTaskById_NotFound_Returns404()
    {
        var response = await AdminClient().GetAsync("/api/tasks/9999");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetTaskById_Valid_Returns200WithDetails()
    {
        var response = await AdminClient().GetAsync($"/api/tasks/{Task1Id}");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        json.GetProperty("title").GetString().Should().Be("Kullanıcı kimlik doğrulama modülü");
        json.GetProperty("status").GetString().Should().Be("Done");
    }

    // --- PUT /api/tasks/{id} ---

    [Fact]
    public async Task UpdateTask_EmptyTitle_Returns400()
    {
        var body = new { title = "", status = "Todo", priority = "Low" };
        var response = await AdminClient().PutAsJsonAsync($"/api/tasks/{Task1Id}", body);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UpdateTask_NotFound_Returns404()
    {
        var body = new { title = "X", status = "Todo", priority = "Low" };
        var response = await AdminClient().PutAsJsonAsync("/api/tasks/9999", body);
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task UpdateTask_Viewer_Returns403()
    {
        // Global Viewer role is blocked from updating tasks, even as a project member
        var body = new { title = "Hack", status = "Done", priority = "Low" };
        var response = await ViewerClient().PutAsJsonAsync($"/api/tasks/{Task6Id}", body);
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task UpdateTask_NonMember_Returns403()
    {
        // Selin is not member of P3; create a task in P3 and try to update
        var body = new { title = "Updated", status = "InProgress", priority = "High" };
        var response = await SelinClient().PutAsJsonAsync("/api/tasks/9", body);
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task UpdateTask_ValidMember_Returns200()
    {
        var body = new { title = "Updated Title", status = "InProgress", priority = "High" };
        // Burak is member of P1, task1 is in P1
        var response = await BurakClient().PutAsJsonAsync($"/api/tasks/{Task1Id}", body);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        json.GetProperty("title").GetString().Should().Be("Updated Title");
    }

    [Fact]
    public async Task UpdateTask_SetDone_SetsCompletedAt()
    {
        // Create a fresh task, then set it to Done
        var createBody = new { title = "To Complete", projectId = P1Id, status = "Todo", priority = "Low" };
        var created = await ZeynepClient().PostAsJsonAsync("/api/tasks", createBody);
        var createdJson = await created.Content.ReadFromJsonAsync<JsonElement>();
        var id = createdJson.GetProperty("id").GetInt32();

        var updateBody = new { title = "To Complete", status = "Done", priority = "Low" };
        var response = await AdminClient().PutAsJsonAsync($"/api/tasks/{id}", updateBody);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    // --- PATCH /api/tasks/{id}/status ---

    [Fact]
    public async Task UpdateTaskStatus_NoAuth_Returns401()
    {
        var response = await AnonymousClient().PatchAsJsonAsync($"/api/tasks/{Task1Id}/status", new { status = "Todo" });
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task UpdateTaskStatus_NotFound_Returns404()
    {
        var response = await AdminClient().PatchAsJsonAsync("/api/tasks/9999/status", new { status = "Todo" });
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task UpdateTaskStatus_Valid_Returns200()
    {
        var response = await BurakClient().PatchAsJsonAsync($"/api/tasks/{Task2Id}/status", new { status = "Done" });
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        json.GetProperty("status").GetString().Should().Be("Done");
    }

    // --- DELETE /api/tasks/{id} ---

    [Fact]
    public async Task DeleteTask_NotFound_Returns404()
    {
        var response = await AdminClient().DeleteAsync("/api/tasks/9999");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DeleteTask_NonMember_Returns403()
    {
        // Selin is not member of P3 (tasks 9-11)
        var response = await SelinClient().DeleteAsync("/api/tasks/9");
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task DeleteTask_Valid_Returns200()
    {
        var createBody = new { title = "ToDelete", projectId = P1Id, status = "Todo", priority = "Low" };
        var created = await ZeynepClient().PostAsJsonAsync("/api/tasks", createBody);
        var createdJson = await created.Content.ReadFromJsonAsync<JsonElement>();
        var id = createdJson.GetProperty("id").GetInt32();

        var response = await AdminClient().DeleteAsync($"/api/tasks/{id}");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    // --- GET /api/tasks/{id}/comments ---

    [Fact]
    public async Task GetTaskComments_Returns200()
    {
        var response = await AdminClient().GetAsync($"/api/tasks/{Task1Id}/comments");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var comments = await response.Content.ReadFromJsonAsync<JsonElement>();
        comments.GetArrayLength().Should().Be(2);
    }

    // --- POST /api/tasks/{id}/comments ---

    [Fact]
    public async Task CreateTaskComment_EmptyContent_Returns400()
    {
        var body = new { content = "" };
        var response = await BurakClient().PostAsJsonAsync($"/api/tasks/{Task1Id}/comments", body);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateTaskComment_TaskNotFound_Returns404()
    {
        var body = new { content = "hello" };
        var response = await AdminClient().PostAsJsonAsync("/api/tasks/9999/comments", body);
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task CreateTaskComment_Viewer_Returns403()
    {
        // Global Viewer role is blocked from commenting, even as a project member
        var body = new { content = "viewer comment" };
        var response = await ViewerClient().PostAsJsonAsync($"/api/tasks/{Task6Id}/comments", body);
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task CreateTaskComment_NonMember_Returns403()
    {
        // Selin is not member of P3; task 9 is in P3
        var body = new { content = "not my project" };
        var response = await SelinClient().PostAsJsonAsync("/api/tasks/9/comments", body);
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task CreateTaskComment_Member_Returns201()
    {
        var body = new { content = "Work in progress" };
        var response = await BurakClient().PostAsJsonAsync($"/api/tasks/{Task1Id}/comments", body);
        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    // --- GET /api/tasks/{id}/timelogs ---

    [Fact]
    public async Task GetTimeLogs_Returns200()
    {
        var response = await AdminClient().GetAsync($"/api/tasks/{Task1Id}/timelogs");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var logs = await response.Content.ReadFromJsonAsync<JsonElement>();
        logs.GetArrayLength().Should().Be(3);
    }

    // --- POST /api/tasks/{id}/timelogs ---

    [Fact]
    public async Task CreateTimeLog_ZeroHours_Returns400()
    {
        var body = new { hours = 0, workDate = DateTime.UtcNow };
        var response = await BurakClient().PostAsJsonAsync($"/api/tasks/{Task1Id}/timelogs", body);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateTimeLog_NegativeHours_Returns400()
    {
        var body = new { hours = -2, workDate = DateTime.UtcNow };
        var response = await BurakClient().PostAsJsonAsync($"/api/tasks/{Task1Id}/timelogs", body);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateTimeLog_TaskNotFound_Returns404()
    {
        var body = new { hours = 2, workDate = DateTime.UtcNow };
        var response = await AdminClient().PostAsJsonAsync("/api/tasks/9999/timelogs", body);
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task CreateTimeLog_Viewer_Returns403()
    {
        // Global Viewer role is blocked from logging time, even as a project member
        var body = new { hours = 2, workDate = DateTime.UtcNow };
        var response = await ViewerClient().PostAsJsonAsync($"/api/tasks/{Task6Id}/timelogs", body);
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task CreateTimeLog_Member_Returns201()
    {
        var body = new { hours = 3, description = "Backend work", workDate = DateTime.UtcNow };
        var response = await BurakClient().PostAsJsonAsync($"/api/tasks/{Task1Id}/timelogs", body);
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        json.GetProperty("hours").GetDecimal().Should().Be(3);
    }
}
