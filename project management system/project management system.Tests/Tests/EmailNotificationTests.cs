using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Xunit;
using project_management_system.Tests.Infrastructure;

namespace project_management_system.Tests.Tests;

public class EmailNotificationTests : TestBase, IClassFixture<CustomWebApplicationFactory>
{
    public EmailNotificationTests(CustomWebApplicationFactory factory) : base(factory) { }

    private SpyEmailSender Spy => Factory.EmailSpy;

    /// <summary>
    /// Creates a task as Burak (P1 member; task creation has no membership requirement, just role).
    /// Creator email = burak@demo.com.
    /// </summary>
    private async Task<int> CreateTaskAsync(string title, int projectId, int? assignedToUserId = null)
    {
        var body = new { title, projectId, status = "Todo", priority = "Medium", assignedToUserId };
        var response = await BurakClient().PostAsJsonAsync("/api/tasks", body);
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        return json.GetProperty("id").GetInt32();
    }

    // ── Task assigned ──────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateTask_WithAssignee_SendsAssignmentEmailToAssignee()
    {
        Spy.Clear();

        await CreateTaskAsync("Assigned Task", P1Id, SelinId);

        Spy.SentEmails.Should().ContainSingle();
        var email = Spy.SentEmails[0];
        email.To.Should().Be("selin@demo.com");
        email.Subject.Should().Contain("assigned");
        email.Body.Should().Contain("Selin");
    }

    [Fact]
    public async Task CreateTask_WithoutAssignee_NoEmailSent()
    {
        Spy.Clear();

        await CreateTaskAsync("Unassigned Task", P1Id);

        Spy.SentEmails.Should().BeEmpty();
    }

    // ── Task status changed ────────────────────────────────────────────────────

    [Fact]
    public async Task UpdateTask_StatusChanged_SendsEmailToAssigneeAndCreator()
    {
        // Creator = BurakClient() → burak@demo.com; Assignee = SelinId → selin@demo.com
        var taskId = await CreateTaskAsync("Status Change Task", P1Id, SelinId);
        Spy.Clear();

        var body = new { title = "Status Change Task", status = "InProgress", priority = "Medium", assignedToUserId = SelinId };
        var response = await BurakClient().PutAsJsonAsync($"/api/tasks/{taskId}", body);
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        Spy.SentEmails.Should().HaveCount(2);
        Spy.SentEmails.Select(e => e.To).Should()
            .Contain("burak@demo.com")
            .And.Contain("selin@demo.com");
        Spy.SentEmails.Should().AllSatisfy(e => e.Subject.Should().Contain("Status"));
    }

    [Fact]
    public async Task UpdateTask_StatusUnchanged_NoEmailSent()
    {
        var taskId = await CreateTaskAsync("No-change Task", P1Id, SelinId);
        Spy.Clear();

        // Same status (Todo) + same assignee → no email
        var body = new { title = "No-change Task", status = "Todo", priority = "Medium", assignedToUserId = SelinId };
        var response = await BurakClient().PutAsJsonAsync($"/api/tasks/{taskId}", body);
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        Spy.SentEmails.Should().BeEmpty();
    }

    [Fact]
    public async Task UpdateTask_AssigneeChanged_SendsAssignmentEmailToNewAssignee()
    {
        var taskId = await CreateTaskAsync("Reassign Task", P1Id, SelinId); // assignee = selin@demo.com
        Spy.Clear();

        // Reassign to MuratId, keep status
        var body = new { title = "Reassign Task", status = "Todo", priority = "Medium", assignedToUserId = MuratId };
        var response = await BurakClient().PutAsJsonAsync($"/api/tasks/{taskId}", body);
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        Spy.SentEmails.Should().ContainSingle(e =>
            e.To == "murat@demo.com" && e.Subject.Contains("assigned"));
    }

    [Fact]
    public async Task UpdateTask_StatusAndAssigneeChanged_SendsAllEmails()
    {
        var taskId = await CreateTaskAsync("Both Change Task", P1Id); // no assignee, creator = burak
        Spy.Clear();

        // Change status + assign to SelinId
        var body = new { title = "Both Change Task", status = "InProgress", priority = "Medium", assignedToUserId = SelinId };
        var response = await BurakClient().PutAsJsonAsync($"/api/tasks/{taskId}", body);
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        // Status email: burak(creator) + selin(new assignee) = 2
        // Assignment email: selin = 1
        // Total: 3 (burak×1, selin×2)
        Spy.SentEmails.Should().HaveCount(3);
        Spy.SentEmails.Select(e => e.To).Should().Contain("burak@demo.com");
        Spy.SentEmails.Select(e => e.To).Should().Contain("selin@demo.com");
    }

    // ── PATCH /status ──────────────────────────────────────────────────────────

    [Fact]
    public async Task PatchTaskStatus_StatusChanged_SendsEmailToAssigneeAndCreator()
    {
        // Creator = burak@demo.com; Assignee = SelinId → selin@demo.com
        var taskId = await CreateTaskAsync("Patch Status Task", P1Id, SelinId);
        Spy.Clear();

        // AhmetClient() = ProjectManager; status patch has no membership requirement, just role
        var response = await AhmetClient().PatchAsJsonAsync($"/api/tasks/{taskId}/status", new { status = "InProgress" });
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        Spy.SentEmails.Should().HaveCount(2);
        Spy.SentEmails.Select(e => e.To).Should()
            .Contain("burak@demo.com")
            .And.Contain("selin@demo.com");
        Spy.SentEmails.Should().AllSatisfy(e => e.Subject.Should().Contain("Status"));
    }

    [Fact]
    public async Task PatchTaskStatus_SameStatus_NoEmailSent()
    {
        var taskId = await CreateTaskAsync("Same Status Task", P1Id, SelinId);
        Spy.Clear();

        // Task is Todo → patch to Todo (no change)
        var response = await AhmetClient().PatchAsJsonAsync($"/api/tasks/{taskId}/status", new { status = "Todo" });
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        Spy.SentEmails.Should().BeEmpty();
    }

    // ── Added to project ───────────────────────────────────────────────────────

    [Fact]
    public async Task AddProjectMember_SendsEmailToNewMember()
    {
        Spy.Clear();

        // ZeynepClient() = P1 owner; AhmetId is not a member of P1
        var body = new { userId = AhmetId, role = "Member" };
        var response = await ZeynepClient().PostAsJsonAsync($"/api/projects/{P1Id}/members", body);
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        Spy.SentEmails.Should().ContainSingle();
        var email = Spy.SentEmails[0];
        email.To.Should().Be("ahmet@demo.com");
        email.Subject.Should().Contain("added to project");
        email.Body.Should().Contain("Ahmet");
    }

    [Fact]
    public async Task AddProjectMember_EmailBodyContainsProjectName()
    {
        Spy.Clear();

        // AhmetClient() = P2 owner; BurakId is not a member of P2
        var body = new { userId = BurakId, role = "Member" };
        var response = await AhmetClient().PostAsJsonAsync($"/api/projects/{P2Id}/members", body);
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var email = Spy.SentEmails.Should().ContainSingle().Subject;
        email.To.Should().Be("burak@demo.com");
        email.Body.Should().Contain("Mobil Uygulama");
    }
}
