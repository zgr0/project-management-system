using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Xunit;
using project_management_system.Tests.Infrastructure;

namespace project_management_system.Tests.Tests;

public class ActivityEndpointsTests : TestBase, IClassFixture<CustomWebApplicationFactory>
{
    public ActivityEndpointsTests(CustomWebApplicationFactory factory) : base(factory) { }

    [Fact]
    public async Task GetActivity_NoAuth_Returns401()
    {
        var response = await AnonymousClient().GetAsync("/api/activity");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetActivity_ReturnsDefaultLimit10()
    {
        var response = await AdminClient().GetAsync("/api/activity");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var feed = await response.Content.ReadFromJsonAsync<JsonElement>();
        feed.GetArrayLength().Should().BeLessThanOrEqualTo(10);
    }

    [Fact]
    public async Task GetActivity_CustomLimit_Respected()
    {
        var response = await AdminClient().GetAsync("/api/activity?limit=3");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var feed = await response.Content.ReadFromJsonAsync<JsonElement>();
        feed.GetArrayLength().Should().BeLessThanOrEqualTo(3);
    }

    [Fact]
    public async Task GetActivity_ContainsBothCommentAndHistoryTypes()
    {
        var response = await AdminClient().GetAsync("/api/activity?limit=20");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var feed = await response.Content.ReadFromJsonAsync<JsonElement>();

        var types = feed.EnumerateArray()
            .Select(item => item.GetProperty("type").GetString())
            .Distinct()
            .ToList();

        types.Should().Contain("comment");
        types.Should().Contain("history");
    }
}
