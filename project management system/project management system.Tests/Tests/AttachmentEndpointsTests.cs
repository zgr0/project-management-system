using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Xunit;
using project_management_system.Tests.Infrastructure;

namespace project_management_system.Tests.Tests;

public class AttachmentEndpointsTests : TestBase, IClassFixture<CustomWebApplicationFactory>
{
    public AttachmentEndpointsTests(CustomWebApplicationFactory factory) : base(factory) { }

    private static MultipartFormDataContent FileForm(
        byte[] bytes, string fileName, string contentType = "text/plain")
    {
        var part = new ByteArrayContent(bytes);
        part.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        return new MultipartFormDataContent { { part, "file", fileName } };
    }

    private static MultipartFormDataContent TextForm(string content, string fileName = "notes.txt")
        => FileForm(Encoding.UTF8.GetBytes(content), fileName);

    /// <summary>Uploads a file to a task as a project member and returns the new attachment id.</summary>
    private async Task<int> UploadToTask1(HttpClient client, string content = "hello attachment")
    {
        var response = await client.PostAsync($"/api/tasks/{Task1Id}/attachments", TextForm(content));
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        return json.GetProperty("id").GetInt32();
    }

    // --- POST /api/tasks/{id}/attachments ---

    [Fact]
    public async Task UploadTaskAttachment_NoAuth_Returns401()
    {
        var response = await AnonymousClient().PostAsync($"/api/tasks/{Task1Id}/attachments", TextForm("x"));
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task UploadTaskAttachment_TaskNotFound_Returns404()
    {
        var response = await BurakClient().PostAsync("/api/tasks/9999/attachments", TextForm("x"));
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task UploadTaskAttachment_EmptyFile_Returns400()
    {
        var response = await BurakClient().PostAsync($"/api/tasks/{Task1Id}/attachments",
            FileForm(Array.Empty<byte>(), "empty.txt"));
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UploadTaskAttachment_DisallowedExtension_Returns400()
    {
        var response = await BurakClient().PostAsync($"/api/tasks/{Task1Id}/attachments",
            FileForm(new byte[] { 0x4D, 0x5A }, "payload.exe", "application/octet-stream"));
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        json.GetProperty("message").GetString().Should().Be("File type not allowed.");
    }

    [Fact]
    public async Task UploadTaskAttachment_OverSizeLimit_Returns400()
    {
        // Zeynep is in "Ürün", which has no override — the default 10 MB applies
        var tooBig = new byte[11 * 1024 * 1024];
        var response = await ZeynepClient().PostAsync($"/api/tasks/{Task1Id}/attachments",
            FileForm(tooBig, "big.zip", "application/zip"));
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        json.GetProperty("message").GetString().Should().Be("File exceeds the 10 MB limit.");
    }

    // --- Department-based size limits ---

    [Fact]
    public async Task UploadTaskAttachment_DepartmentWithBiggerCap_AllowsOverDefaultLimit()
    {
        // Admin is in "Yönetim" → 50 MB override, so 11 MB is fine
        var big = new byte[11 * 1024 * 1024];
        var response = await AdminClient().PostAsync($"/api/tasks/{Task1Id}/attachments",
            FileForm(big, "big-admin.zip", "application/zip"));
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        json.GetProperty("fileSize").GetInt64().Should().Be(big.Length);
    }

    [Fact]
    public async Task UploadTaskAttachment_LargestDepartmentCap_AllowsOverKestrelDefault()
    {
        // Murat is in "Tasarım" (200 MB); 40 MB clears the 30 MB Kestrel default and every other cap
        var big = new byte[40 * 1024 * 1024];
        var response = await MuratClient().PostAsync($"/api/tasks/{Task6Id}/attachments",
            FileForm(big, "huge-design.zip", "application/zip"));
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        json.GetProperty("fileSize").GetInt64().Should().Be(big.Length);
    }

    [Fact]
    public async Task GetLimits_DepartmentWithLargestCap_ReportsIt()
    {
        var murat = await (await MuratClient().GetAsync("/api/attachments/limits"))
            .Content.ReadFromJsonAsync<JsonElement>();
        murat.GetProperty("department").GetString().Should().Be("Tasarım");
        murat.GetProperty("unlimited").GetBoolean().Should().BeFalse();
        murat.GetProperty("maxSizeBytes").GetInt64().Should().Be(200L * 1024 * 1024);
    }

    [Fact]
    public async Task GetLimits_ReflectsCallerDepartment()
    {
        var admin = await (await AdminClient().GetAsync("/api/attachments/limits"))
            .Content.ReadFromJsonAsync<JsonElement>();
        admin.GetProperty("department").GetString().Should().Be("Yönetim");
        admin.GetProperty("maxSizeBytes").GetInt64().Should().Be(50 * 1024 * 1024);
        admin.GetProperty("unlimited").GetBoolean().Should().BeFalse();
        admin.GetProperty("defaultMaxSizeBytes").GetInt64().Should().Be(10 * 1024 * 1024);
        admin.GetProperty("allowedExtensions").EnumerateArray().Select(e => e.GetString())
            .Should().Contain(".pdf");

        var burak = await (await BurakClient().GetAsync("/api/attachments/limits"))
            .Content.ReadFromJsonAsync<JsonElement>();
        burak.GetProperty("department").GetString().Should().Be("Yazılım");
        burak.GetProperty("maxSizeBytes").GetInt64().Should().Be(25 * 1024 * 1024);

        // "Ürün" has no override — falls back to the default
        var zeynep = await (await ZeynepClient().GetAsync("/api/attachments/limits"))
            .Content.ReadFromJsonAsync<JsonElement>();
        zeynep.GetProperty("department").GetString().Should().Be("Ürün");
        zeynep.GetProperty("maxSizeBytes").GetInt64().Should().Be(10 * 1024 * 1024);
    }

    // --- Per-account upload limit override (admin panel) ---

    private async Task SetUploadLimit(int userId, long? bytes)
    {
        var response = await AdminClient().PatchAsJsonAsync($"/api/users/{userId}/upload-limit",
            new { maxUploadSizeBytes = bytes });
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task UploadLimit_AccountOverride_BeatsDepartmentLimit()
    {
        // Murat's department ("Tasarım") allows 200 MB; pin his account to 1 MB instead.
        await SetUploadLimit(MuratId, 1024 * 1024);
        try
        {
            var limits = await (await MuratClient().GetAsync("/api/attachments/limits"))
                .Content.ReadFromJsonAsync<JsonElement>();
            limits.GetProperty("maxSizeBytes").GetInt64().Should().Be(1024 * 1024);
            limits.GetProperty("unlimited").GetBoolean().Should().BeFalse();

            var tooBig = new byte[2 * 1024 * 1024];
            var upload = await MuratClient().PostAsync($"/api/tasks/{Task6Id}/attachments",
                FileForm(tooBig, "over-account-limit.zip", "application/zip"));
            upload.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            (await upload.Content.ReadFromJsonAsync<JsonElement>())
                .GetProperty("message").GetString().Should().Be("File exceeds the 1 MB limit.");
        }
        finally
        {
            await SetUploadLimit(MuratId, null);
        }
    }

    [Fact]
    public async Task UploadLimit_ClearingOverride_RestoresDepartmentLimit()
    {
        await SetUploadLimit(MuratId, 1024 * 1024);
        await SetUploadLimit(MuratId, null);

        var limits = await (await MuratClient().GetAsync("/api/attachments/limits"))
            .Content.ReadFromJsonAsync<JsonElement>();
        limits.GetProperty("maxSizeBytes").GetInt64().Should().Be(200L * 1024 * 1024);
        limits.GetProperty("accountOverrideBytes").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Fact]
    public async Task UploadLimit_UnlimitedOverride_LiftsDefaultCap()
    {
        // Zeynep is in "Ürün" (default 10 MB); grant her account unlimited.
        await SetUploadLimit(ZeynepId, -1);
        try
        {
            var big = new byte[11 * 1024 * 1024];
            var upload = await ZeynepClient().PostAsync($"/api/tasks/{Task1Id}/attachments",
                FileForm(big, "zeynep-big.zip", "application/zip"));
            upload.StatusCode.Should().Be(HttpStatusCode.Created);
        }
        finally
        {
            await SetUploadLimit(ZeynepId, null);
        }
    }

    [Fact]
    public async Task UploadLimit_NonAdmin_Returns403()
    {
        var response = await BurakClient().PatchAsJsonAsync($"/api/users/{MuratId}/upload-limit",
            new { maxUploadSizeBytes = 1024 });
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task UploadLimit_InvalidValue_Returns400()
    {
        var response = await AdminClient().PatchAsJsonAsync($"/api/users/{MuratId}/upload-limit",
            new { maxUploadSizeBytes = 0 });
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UploadLimit_UnknownUser_Returns404()
    {
        var response = await AdminClient().PatchAsJsonAsync("/api/users/9999/upload-limit",
            new { maxUploadSizeBytes = 1024 });
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetUsers_ExposesEffectiveUploadLimit()
    {
        var users = await (await AdminClient().GetAsync("/api/users"))
            .Content.ReadFromJsonAsync<JsonElement>();
        var murat = users.EnumerateArray().Single(u => u.GetProperty("id").GetInt32() == MuratId);

        // No account override, so Tasarım's 200 MB applies
        murat.GetProperty("maxUploadSizeBytes").ValueKind.Should().Be(JsonValueKind.Null);
        murat.GetProperty("effectiveMaxUploadSizeBytes").GetInt64().Should().Be(200L * 1024 * 1024);

        var zeynep = users.EnumerateArray().Single(u => u.GetProperty("id").GetInt32() == ZeynepId);
        zeynep.GetProperty("effectiveMaxUploadSizeBytes").GetInt64().Should().Be(10 * 1024 * 1024);
    }

    [Fact]
    public async Task GetLimits_NoAuth_Returns401()
    {
        var response = await AnonymousClient().GetAsync("/api/attachments/limits");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task UploadTaskAttachment_Viewer_Returns403()
    {
        // Viewer is a member of P1 but blocked by global role
        var response = await ViewerClient().PostAsync($"/api/tasks/{Task1Id}/attachments", TextForm("x"));
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task UploadTaskAttachment_NonMember_Returns403()
    {
        // Task6 lives in P2; Burak is neither member nor owner there
        var response = await BurakClient().PostAsync($"/api/tasks/{Task6Id}/attachments", TextForm("x"));
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task UploadTaskAttachment_Member_Returns201AndAppearsInList()
    {
        var id = await UploadToTask1(BurakClient(), "listed content");

        var list = await BurakClient().GetAsync($"/api/tasks/{Task1Id}/attachments");
        list.StatusCode.Should().Be(HttpStatusCode.OK);
        var items = await list.Content.ReadFromJsonAsync<JsonElement>();

        var match = items.EnumerateArray().Single(a => a.GetProperty("id").GetInt32() == id);
        match.GetProperty("fileName").GetString().Should().Be("notes.txt");
        match.GetProperty("fileSize").GetInt64().Should().Be(Encoding.UTF8.GetByteCount("listed content"));
        match.GetProperty("uploadedByUserId").GetInt32().Should().Be(BurakId);
    }

    // --- POST /api/projects/{id}/attachments ---

    [Fact]
    public async Task UploadProjectAttachment_Owner_Returns201AndAppearsInList()
    {
        var created = await ZeynepClient().PostAsync($"/api/projects/{P1Id}/attachments", TextForm("project doc", "spec.md"));
        created.StatusCode.Should().Be(HttpStatusCode.Created);
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();

        var list = await ZeynepClient().GetAsync($"/api/projects/{P1Id}/attachments");
        var items = await list.Content.ReadFromJsonAsync<JsonElement>();
        items.EnumerateArray().Should().Contain(a => a.GetProperty("id").GetInt32() == id);

        // A project attachment must not leak into a task's list
        var taskList = await ZeynepClient().GetAsync($"/api/tasks/{Task1Id}/attachments");
        var taskItems = await taskList.Content.ReadFromJsonAsync<JsonElement>();
        taskItems.EnumerateArray().Should().NotContain(a => a.GetProperty("id").GetInt32() == id);
    }

    [Fact]
    public async Task UploadProjectAttachment_NonMember_Returns403()
    {
        // Ahmet owns P2/P3 but is not a member or owner of P1
        var response = await AhmetClient().PostAsync($"/api/projects/{P1Id}/attachments", TextForm("x"));
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task GetTaskAttachments_NoAuth_Returns401()
    {
        var response = await AnonymousClient().GetAsync($"/api/tasks/{Task1Id}/attachments");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    // --- GET /api/attachments/{id}/download ---

    [Fact]
    public async Task DownloadAttachment_Member_ReturnsSameBytes()
    {
        const string content = "downloadable payload";
        var id = await UploadToTask1(BurakClient(), content);

        var response = await BurakClient().GetAsync($"/api/attachments/{id}/download");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).Should().Be(content);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/octet-stream");
        response.Content.Headers.ContentDisposition!.FileName.Should().Contain("notes.txt");
    }

    [Fact]
    public async Task DownloadAttachment_NotFound_Returns404()
    {
        var response = await AdminClient().GetAsync("/api/attachments/9999/download");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DownloadAttachment_NonMember_Returns403()
    {
        var id = await UploadToTask1(BurakClient());

        // Ahmet is not a member or owner of P1, where Task1 lives
        var response = await AhmetClient().GetAsync($"/api/attachments/{id}/download");
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    // --- DELETE /api/attachments/{id} ---

    [Fact]
    public async Task DeleteAttachment_Uploader_Returns200AndDownloadThen404()
    {
        var id = await UploadToTask1(BurakClient());

        var deleted = await BurakClient().DeleteAsync($"/api/attachments/{id}");
        deleted.StatusCode.Should().Be(HttpStatusCode.OK);

        var download = await BurakClient().GetAsync($"/api/attachments/{id}/download");
        download.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DeleteAttachment_Admin_Returns200()
    {
        var id = await UploadToTask1(BurakClient());

        var response = await AdminClient().DeleteAsync($"/api/attachments/{id}");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task DeleteAttachment_NotUploaderNotAdmin_Returns403()
    {
        var id = await UploadToTask1(BurakClient());

        var response = await SelinClient().DeleteAsync($"/api/attachments/{id}");
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task DeleteAttachment_NotFound_Returns404()
    {
        var response = await AdminClient().DeleteAsync("/api/attachments/9999");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DeleteAttachment_NoAuth_Returns401()
    {
        var response = await AnonymousClient().DeleteAsync("/api/attachments/1");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
