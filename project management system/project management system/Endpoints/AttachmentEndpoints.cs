using Microsoft.EntityFrameworkCore;
using project_management_system.Data;
using project_management_system.DTOs.Responses.Attachment;
using project_management_system.Models;
using project_management_system.Services;
using System.Security.Claims;

namespace project_management_system.Endpoints
{
    public class AttachmentEndpoints
    {
        public static void MapAttachmentEndpoints(WebApplication app)
        {
            var group = app.MapGroup("/api/attachments").WithTags("Attachments").RequireAuthorization();

            group.MapGet("/limits", async (ClaimsPrincipal claimUser, AppDbContext db, IFileStorageService storage) =>
            {
                var callerId = int.Parse(claimUser.FindFirstValue(ClaimTypes.NameIdentifier)!);
                var caller = await db.Users
                    .Where(u => u.Id == callerId)
                    .Select(u => new { u.Department, u.MaxUploadSizeBytes })
                    .FirstOrDefaultAsync();

                var maxSizeBytes = storage.MaxSizeBytesFor(caller?.Department, caller?.MaxUploadSizeBytes);
                return Results.Ok(new
                {
                    department = caller?.Department,
                    maxSizeBytes,                       // null => unlimited
                    unlimited = maxSizeBytes == null,
                    accountOverrideBytes = caller?.MaxUploadSizeBytes,
                    defaultMaxSizeBytes = storage.MaxSizeBytes,
                    allowedExtensions = storage.AllowedExtensions
                });
            }).WithName("GetAttachmentLimits");

            group.MapGet("/{id}/download", async (int id, ClaimsPrincipal claimUser, AppDbContext db, IFileStorageService storage) =>
            {
                var callerId = int.Parse(claimUser.FindFirstValue(ClaimTypes.NameIdentifier)!);

                var attachment = await db.Attachments
                    .Include(a => a.Task)
                    .FirstOrDefaultAsync(a => a.Id == id && !a.IsDeleted);
                if (attachment == null) return Results.NotFound(new { message = "Attachment not found." });

                var projectId = attachment.ProjectId ?? attachment.Task?.ProjectId;
                if (projectId == null) return Results.NotFound(new { message = "Attachment not found." });

                bool canView = await AuthHelper.IsProjectMemberOrOwner(db, projectId.Value, callerId)
                               || await AuthHelper.IsAdmin(db, callerId);
                if (!canView)
                    return Results.Json(new { message = "Access denied. You must be a project member or owner to download this file." }, statusCode: 403);

                var stream = storage.OpenRead(attachment.StoredFileName);
                if (stream == null) return Results.NotFound(new { message = "File is missing from storage." });

                // Always served as a download — echoing the stored content type would let an
                // uploaded .svg/.html render in the user's session.
                return Results.File(stream, "application/octet-stream", attachment.FileName);
            }).WithName("DownloadAttachment");

            group.MapDelete("/{id}", async (int id, ClaimsPrincipal claimUser, AppDbContext db, IFileStorageService storage) =>
            {
                var callerId = int.Parse(claimUser.FindFirstValue(ClaimTypes.NameIdentifier)!);

                var attachment = await db.Attachments.FirstOrDefaultAsync(a => a.Id == id && !a.IsDeleted);
                if (attachment == null) return Results.NotFound(new { message = "Attachment not found." });

                bool isUploader = attachment.UploadedByUserId == callerId;
                bool isAdmin = await AuthHelper.IsAdmin(db, callerId);
                if (!isUploader && !isAdmin)
                    return Results.Json(new { message = "Access denied. Only the uploader or an Admin can delete attachments." }, statusCode: 403);

                attachment.IsDeleted = true;
                await db.SaveChangesAsync();

                // Nothing in the app restores soft-deleted rows, so the bytes go too.
                storage.Delete(attachment.StoredFileName);

                return Results.Ok(new { message = "Attachment deleted." });
            }).WithName("DeleteAttachment");
        }

        /// <summary>Shared list handler for both /api/tasks/{id}/attachments and /api/projects/{id}/attachments.</summary>
        internal static async Task<IResult> ListAsync(AppDbContext db, int? taskId, int? projectId)
        {
            var items = await db.Attachments
                .Include(a => a.UploadedByUser)
                .Where(a => !a.IsDeleted && a.TaskId == taskId && a.ProjectId == projectId)
                .OrderBy(a => a.CreatedAt)
                .Select(a => new AttachmentResponse(
                    a.Id, a.FileName, a.ContentType, a.FileSize,
                    a.UploadedByUserId,
                    a.UploadedByUser.FirstName + " " + a.UploadedByUser.LastName,
                    a.CreatedAt))
                .ToListAsync();

            return Results.Ok(items);
        }

        /// <summary>
        /// Shared upload handler. The caller has already resolved and authorized the parent;
        /// exactly one of taskId/projectId is set.
        /// </summary>
        internal static async Task<IResult> UploadAsync(
            AppDbContext db, IFileStorageService storage, IFormFile? file,
            int callerId, int? taskId, int? projectId, string createdLocationPrefix)
        {
            if (file == null || file.Length == 0)
                return Results.BadRequest(new { message = "File is required." });

            // Per-account override first, then the department rule, then the default.
            var uploader = await db.Users
                .Where(u => u.Id == callerId)
                .Select(u => new { u.Department, u.MaxUploadSizeBytes })
                .FirstOrDefaultAsync();
            var maxSizeBytes = storage.MaxSizeBytesFor(uploader?.Department, uploader?.MaxUploadSizeBytes);

            if (maxSizeBytes.HasValue && file.Length > maxSizeBytes.Value)
                return Results.BadRequest(new
                {
                    message = $"File exceeds the {maxSizeBytes.Value / (1024 * 1024)} MB limit."
                });

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!storage.IsExtensionAllowed(extension))
                return Results.BadRequest(new { message = "File type not allowed." });

            string storedFileName;
            await using (var upload = file.OpenReadStream())
            {
                storedFileName = await storage.SaveAsync(upload, extension);
            }

            var attachment = new AttachmentModel
            {
                FileName = Path.GetFileName(file.FileName),
                StoredFileName = storedFileName,
                ContentType = string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType,
                FileSize = file.Length,
                TaskId = taskId,
                ProjectId = projectId,
                UploadedByUserId = callerId,
                CreatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            db.Attachments.Add(attachment);
            await db.SaveChangesAsync();

            return Results.Created($"{createdLocationPrefix}/{attachment.Id}", new
            {
                attachment.Id,
                attachment.FileName,
                attachment.ContentType,
                attachment.FileSize,
                attachment.CreatedAt
            });
        }
    }
}
