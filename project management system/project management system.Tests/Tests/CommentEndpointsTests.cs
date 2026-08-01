using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Xunit;
using project_management_system.Tests.Infrastructure;

namespace project_management_system.Tests.Tests;

public class CommentEndpointsTests : TestBase, IClassFixture<CustomWebApplicationFactory>
{
    public CommentEndpointsTests(CustomWebApplicationFactory factory) : base(factory) { }

    // --- PUT /api/comments/{id} ---

    [Fact]
    public async Task UpdateComment_NoAuth_Returns401()
    {
        var body = new { content = "updated" };
        var response = await AnonymousClient().PutAsJsonAsync($"/api/comments/{Comment1Id}", body);
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task UpdateComment_EmptyContent_Returns400()
    {
        // UpdateCommentRequest has positional param 'Content' — use matching case
        var body = new { Content = "" };
        var response = await BurakClient().PutAsJsonAsync($"/api/comments/{Comment1Id}", body);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UpdateComment_NotFound_Returns404()
    {
        var body = new { Content = "updated" };
        var response = await AdminClient().PutAsJsonAsync("/api/comments/9999", body);
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task UpdateComment_NotAuthorNotAdmin_Returns403()
    {
        // Create a comment as Burak, then try to edit as Zeynep (not author, not admin)
        var createBody = new { content = "Burak's comment" };
        var created = await BurakClient().PostAsJsonAsync($"/api/tasks/{Task1Id}/comments", createBody);
        created.StatusCode.Should().Be(HttpStatusCode.Created);
        var createdJson = await created.Content.ReadFromJsonAsync<JsonElement>();
        var commentId = createdJson.GetProperty("id").GetInt32();

        var body = new { Content = "hacked by zeynep" };
        var response = await ZeynepClient().PutAsJsonAsync($"/api/comments/{commentId}", body);
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task UpdateComment_Author_Returns200()
    {
        // Create a fresh comment so deletion order doesn't matter
        var createBody = new { content = "Original content" };
        var created = await BurakClient().PostAsJsonAsync($"/api/tasks/{Task1Id}/comments", createBody);
        created.StatusCode.Should().Be(HttpStatusCode.Created);
        var createdJson = await created.Content.ReadFromJsonAsync<JsonElement>();
        var commentId = createdJson.GetProperty("id").GetInt32();

        var updateBody = new { Content = "Updated by author" };
        var response = await BurakClient().PutAsJsonAsync($"/api/comments/{commentId}", updateBody);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        json.GetProperty("content").GetString().Should().Be("Updated by author");
    }

    [Fact]
    public async Task UpdateComment_Admin_Returns200()
    {
        // Comment9 is by Ahmet; Admin can edit any
        var body = new { Content = "Admin override" };
        var response = await AdminClient().PutAsJsonAsync($"/api/comments/{Comment9Id}", body);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    // --- DELETE /api/comments/{id} ---

    [Fact]
    public async Task DeleteComment_NoAuth_Returns401()
    {
        var response = await AnonymousClient().DeleteAsync($"/api/comments/{Comment1Id}");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task DeleteComment_NotFound_Returns404()
    {
        var response = await AdminClient().DeleteAsync("/api/comments/9999");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DeleteComment_NotAuthorNotAdmin_Returns403()
    {
        // Comment9 is by Ahmet; Burak is not the author
        var response = await BurakClient().DeleteAsync($"/api/comments/{Comment9Id}");
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task DeleteComment_Author_Returns200()
    {
        // Create a comment, then delete it as the author
        var createBody = new { content = "Will be deleted" };
        var created = await ZeynepClient().PostAsJsonAsync($"/api/projects/{P1Id}/comments", createBody);
        created.StatusCode.Should().Be(HttpStatusCode.Created);
        var createdJson = await created.Content.ReadFromJsonAsync<JsonElement>();
        var id = createdJson.GetProperty("id").GetInt32();

        var response = await ZeynepClient().DeleteAsync($"/api/comments/{id}");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task DeleteComment_Admin_Returns200()
    {
        // Admin deletes comment1 (by Burak)
        var response = await AdminClient().DeleteAsync($"/api/comments/{Comment1Id}");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
