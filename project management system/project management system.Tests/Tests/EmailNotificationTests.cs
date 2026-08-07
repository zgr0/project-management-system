using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Xunit;
using project_management_system.Tests.Infrastructure;

namespace project_management_system.Tests.Tests;

// NOTE: viewer@demo.com is inserted FIRST by DbSeeder, shifting all user IDs by +1.
//   DB Id → actual user:
//     1 = viewer     (TestBase AdminId=1  → viewer token)
//     2 = admin      (TestBase AhmetId=2  → admin token)
//     3 = ahmet      (TestBase ZeynepId=3 → ahmet token, P3 owner)
//     4 = zeynep     (TestBase BurakId=4  → zeynep token, P1 owner)
//     5 = burak      (TestBase SelinId=5  → burak token,  P1 member)
//     6 = selin      (TestBase MuratId=6  → selin token,  P1 member)
//     7 = murat      (no constant)
//
//   Client helpers used in this class:
//     BurakClient()  = token userId=4 = DB Zeynep (P1 owner) → "zeynep@demo.com"
//     ZeynepClient() = token userId=3 = DB Ahmet  (P3 owner) → "ahmet@demo.com"
//     AhmetClient()  = token userId=2 = DB Admin             → "admin@demo.com"
//     SelinId=5     → DB Burak  → "burak@demo.com"
//     MuratId=6     → DB Selin  → "selin@demo.com"
//     AhmetId=2     → DB Admin  → "admin@demo.com"

public class EmailNotificationTests : TestBase, IClassFixture<CustomWebApplicationFactory>
{
    public EmailNotificationTests(CustomWebApplicationFactory factory) : base(factory) { }

    private SpyEmailSender Spy => Factory.EmailSpy;

    /// <summary>
    /// Creates a task as DB Zeynep (P1 owner) via BurakClient().
    /// Creator email = zeynep@demo.com.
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

        // SelinId=5 → DB Burak → burak@demo.com
        await CreateTaskAsync("Assigned Task", P1Id, SelinId);

        Spy.SentEmails.Should().ContainSingle();
        var email = Spy.SentEmails[0];
        email.To.Should().Be("burak@demo.com");
        email.Subject.Should().Contain("assigned");
        email.Body.Should().Contain("Burak");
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
        // Creator = BurakClient() = DB Zeynep → zeynep@demo.com
        // Assignee = SelinId=5 = DB Burak   → burak@demo.com
        var taskId = await CreateTaskAsync("Status Change Task", P1Id, SelinId);
        Spy.Clear();

        var body = new { title = "Status Change Task", status = "InProgress", priority = "Medium", assignedToUserId = SelinId };
        var response = await BurakClient().PutAsJsonAsync($"/api/tasks/{taskId}", body);
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        Spy.SentEmails.Should().HaveCount(2);
        Spy.SentEmails.Select(e => e.To).Should()
            .Contain("burak@demo.com")
            .And.Contain("zeynep@demo.com");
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
        var taskId = await CreateTaskAsync("Reassign Task", P1Id, SelinId); // assignee = DB Burak
        Spy.Clear();

        // Reassign to MuratId=6 (= DB Selin → selin@demo.com), keep status
        var body = new { title = "Reassign Task", status = "Todo", priority = "Medium", assignedToUserId = MuratId };
        var response = await BurakClient().PutAsJsonAsync($"/api/tasks/{taskId}", body);
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        Spy.SentEmails.Should().ContainSingle(e =>
            e.To == "selin@demo.com" && e.Subject.Contains("assigned"));
    }

    [Fact]
    public async Task UpdateTask_StatusAndAssigneeChanged_SendsAllEmails()
    {
        var taskId = await CreateTaskAsync("Both Change Task", P1Id); // no assignee
        Spy.Clear();

        // Change status + assign to SelinId=5 (= DB Burak → burak@demo.com)
        var body = new { title = "Both Change Task", status = "InProgress", priority = "Medium", assignedToUserId = SelinId };
        var response = await BurakClient().PutAsJsonAsync($"/api/tasks/{taskId}", body);
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        // Status email: zeynep(creator) + burak(assignee) = 2
        // Assignment email: burak = 1
        // Total: 3 (zeynep×1, burak×2)
        Spy.SentEmails.Should().HaveCount(3);
        Spy.SentEmails.Select(e => e.To).Should().Contain("burak@demo.com");
        Spy.SentEmails.Select(e => e.To).Should().Contain("zeynep@demo.com");
    }

    // ── PATCH /status ──────────────────────────────────────────────────────────

    [Fact]
    public async Task PatchTaskStatus_StatusChanged_SendsEmailToAssigneeAndCreator()
    {
        // Creator = BurakClient() = DB Zeynep → zeynep@demo.com
        // Assignee = SelinId=5   = DB Burak  → burak@demo.com
        var taskId = await CreateTaskAsync("Patch Status Task", P1Id, SelinId);
        Spy.Clear();

        // AhmetClient() = token userId=2 = DB Admin → can patch any task
        var response = await AhmetClient().PatchAsJsonAsync($"/api/tasks/{taskId}/status", new { status = "InProgress" });
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        Spy.SentEmails.Should().HaveCount(2);
        Spy.SentEmails.Select(e => e.To).Should()
            .Contain("burak@demo.com")
            .And.Contain("zeynep@demo.com");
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

        // ZeynepClient() = token userId=3 = DB Ahmet = P3 owner
        // AhmetId=2 → DB Admin (admin@demo.com) — NOT in P3
        var body = new { userId = AhmetId, role = "Member" };
        var response = await ZeynepClient().PostAsJsonAsync($"/api/projects/{P3Id}/members", body);
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        Spy.SentEmails.Should().ContainSingle();
        var email = Spy.SentEmails[0];
        email.To.Should().Be("admin@demo.com");
        email.Subject.Should().Contain("added to project");
        email.Body.Should().Contain("Admin"); // Admin.FirstName = "Admin"
    }

    [Fact]
    public async Task AddProjectMember_EmailBodyContainsProjectName()
    {
        Spy.Clear();

        // BurakClient() = token userId=4 = DB Zeynep = P1 owner
        // ZeynepId=3 → DB Ahmet (ahmet@demo.com) — NOT in P1
        var body = new { userId = ZeynepId, role = "Member" };
        var response = await BurakClient().PostAsJsonAsync($"/api/projects/{P1Id}/members", body);
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var email = Spy.SentEmails.Should().ContainSingle().Subject;
        email.To.Should().Be("ahmet@demo.com");
        email.Body.Should().Contain("E-Ticaret");
    }
}
