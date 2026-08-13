using Microsoft.EntityFrameworkCore;
using project_management_system.Data;
using project_management_system.Models;
using project_management_system.DTOs.Requests.Auth;
using project_management_system.DTOs.Requests.Admin;
using project_management_system.DTOs.Responses.User;
using project_management_system.Services;
using System.Security.Claims;

namespace project_management_system.Endpoints
{
    public class UserEndpoint
    {
        public static void MapUserEndpoints(WebApplication app)
        {
            app.MapGet("/api/users", async (AppDbContext db, IFileStorageService storage) =>
            {
                var users = await db.Users
                    .Where(u => !u.IsDeleted)
                    .Select(u => new { u.Id, u.FirstName, u.LastName, u.Email, u.Role, u.Department, u.IsActive, u.MaxUploadSizeBytes })
                    .ToListAsync();

                return Results.Ok(users.Select(u => new UserResponse(
                    u.Id, u.FirstName, u.LastName, u.Email, u.Role.ToString(), u.Department, u.IsActive,
                    u.MaxUploadSizeBytes,
                    storage.MaxSizeBytesFor(u.Department, u.MaxUploadSizeBytes))));
            }).RequireAuthorization().WithName("GetAllUsers").WithTags("Users");

            app.MapPatch("/api/users/{id}/upload-limit", async (int id, UpdateUploadLimitRequest req, ClaimsPrincipal claimUser, AppDbContext db, IFileStorageService storage) =>
            {
                var callerId = int.Parse(claimUser.FindFirstValue(ClaimTypes.NameIdentifier)!);
                if (!await AuthHelper.IsAdmin(db, callerId))
                    return Results.Json(new { message = "Access denied. Admin only." }, statusCode: 403);

                // Null clears the override; -1 is unlimited; anything else must be a positive size.
                if (req.MaxUploadSizeBytes is { } value && value != -1 && value <= 0)
                    return Results.BadRequest(new { message = "Limit must be a positive byte count, -1 for unlimited, or null to inherit." });

                var user = await db.Users.FirstOrDefaultAsync(u => u.Id == id && !u.IsDeleted);
                if (user == null)
                    return Results.NotFound(new { message = "User not found." });

                user.MaxUploadSizeBytes = req.MaxUploadSizeBytes;
                user.UpdatedAt = DateTime.UtcNow;
                await db.SaveChangesAsync();

                var effective = storage.MaxSizeBytesFor(user.Department, user.MaxUploadSizeBytes);
                return Results.Ok(new
                {
                    message = $"Upload limit updated for {user.FirstName} {user.LastName}.",
                    maxUploadSizeBytes = user.MaxUploadSizeBytes,
                    effectiveMaxUploadSizeBytes = effective,
                    unlimited = effective == null
                });
            }).RequireAuthorization().WithName("UpdateUserUploadLimit").WithTags("Users");

            app.MapPost("/api/users/{id}/reset-password", async (int id, AdminResetPasswordRequest req, ClaimsPrincipal claimUser, AppDbContext db) =>
            {
                var callerId = int.Parse(claimUser.FindFirstValue(ClaimTypes.NameIdentifier)!);
                bool isAdmin = await AuthHelper.IsAdmin(db, callerId);
                if (!isAdmin)
                    return Results.Json(new { message = "Access denied. Admin only." }, statusCode: 403);
                if (req.NewPassword.Length < 8)
                    return Results.BadRequest(new { message = "Password must be at least 8 characters." });
                var user = await db.Users.FirstOrDefaultAsync(u => u.Id == id && !u.IsDeleted);
                if (user == null)
                    return Results.NotFound(new { message = "User not found." });
                user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.NewPassword);
                user.UpdatedAt = DateTime.UtcNow;
                // An admin reset must drop the user's live session, not just change the password.
                user.TokenVersion++;
                user.ActiveSessionExpiresAt = null;
                await db.SaveChangesAsync();
                return Results.Ok(new { message = $"Password reset for {user.FirstName} {user.LastName}." });
            }).RequireAuthorization().WithName("AdminResetPassword").WithTags("Users");

            app.MapPatch("/api/users/{id}/role", async (int id, RoleEnum newRole, ClaimsPrincipal claimUser, AppDbContext db) =>
            {
                var callerId = int.Parse(claimUser.FindFirstValue(ClaimTypes.NameIdentifier)!);
                bool isAdmin = await AuthHelper.IsAdmin(db, callerId);
                if (!isAdmin)
                    return Results.Json(new { message = "Access denied. Admin only." }, statusCode: 403);
                var user = await db.Users.FirstOrDefaultAsync(u => u.Id == id && !u.IsDeleted);
                if (user == null)
                    return Results.NotFound(new { message = "User not found." });
                if (newRole != RoleEnum.Admin && user.Role == RoleEnum.Admin)
                {
                    var adminCount = await db.Users.CountAsync(u => !u.IsDeleted && u.IsActive && u.Role == RoleEnum.Admin);
                    if (adminCount <= 1)
                        return Results.BadRequest(new { message = "Cannot demote the last admin." });
                }
                user.Role = newRole;
                user.UpdatedAt = DateTime.UtcNow;
                await db.SaveChangesAsync();
                return Results.Ok(new { message = $"User {user.FirstName} {user.LastName} role updated to {newRole}." });
            }).RequireAuthorization().WithName("UpdateUserRole").WithTags("Users");
            app.MapPost("/api/admin/users", async (AdminCreateUserRequest req, ClaimsPrincipal claimUser, AppDbContext db) =>
            {
                var callerId = int.Parse(claimUser.FindFirstValue(ClaimTypes.NameIdentifier)!);
                if (!await AuthHelper.IsAdmin(db, callerId))
                    return Results.Json(new { message = "Access denied. Admin only." }, statusCode: 403);

                if (string.IsNullOrWhiteSpace(req.FirstName) || string.IsNullOrWhiteSpace(req.LastName))
                    return Results.BadRequest(new { message = "First and last name required." });
                if (string.IsNullOrWhiteSpace(req.Email))
                    return Results.BadRequest(new { message = "Email required." });
                if (req.Password.Length < 8)
                    return Results.BadRequest(new { message = "Password must be at least 8 characters." });
                if (await db.Users.AnyAsync(u => u.Email == req.Email))
                    return Results.BadRequest(new { message = "Email already exists." });

                var user = new UserModel
                {
                    FirstName = req.FirstName,
                    LastName = req.LastName,
                    Email = req.Email,
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password),
                    Role = req.Role,
                    Department = req.Department,
                    CreatedAt = DateTime.UtcNow,
                    IsActive = true,
                    IsDeleted = false
                };
                db.Users.Add(user);
                await db.SaveChangesAsync();
                return Results.Created($"/api/users/{user.Id}",
                    new { user.Id, user.FirstName, user.LastName, user.Email, Role = user.Role.ToString(), user.Department });
            }).RequireAuthorization().WithName("AdminCreateUser").WithTags("Users");

            app.MapPatch("/api/users/{id}/deactivate", async (int id, ClaimsPrincipal claimUser, AppDbContext db) =>
            {
                var callerId = int.Parse(claimUser.FindFirstValue(ClaimTypes.NameIdentifier)!);
                if (!await AuthHelper.IsAdmin(db, callerId))
                    return Results.Json(new { message = "Access denied. Admin only." }, statusCode: 403);
                if (id == callerId)
                    return Results.BadRequest(new { message = "Cannot deactivate your own account." });
                var user = await db.Users.FirstOrDefaultAsync(u => u.Id == id && !u.IsDeleted);
                if (user == null)
                    return Results.NotFound(new { message = "User not found." });
                user.IsActive = false;
                user.UpdatedAt = DateTime.UtcNow;
                // Deactivation has to end the session immediately, not at token expiry.
                user.TokenVersion++;
                user.ActiveSessionExpiresAt = null;
                await db.SaveChangesAsync();
                return Results.Ok(new { message = $"{user.FirstName} {user.LastName} deactivated." });
            }).RequireAuthorization().WithName("DeactivateUser").WithTags("Users");

            app.MapPatch("/api/users/{id}/activate", async (int id, ClaimsPrincipal claimUser, AppDbContext db) =>
            {
                var callerId = int.Parse(claimUser.FindFirstValue(ClaimTypes.NameIdentifier)!);
                if (!await AuthHelper.IsAdmin(db, callerId))
                    return Results.Json(new { message = "Access denied. Admin only." }, statusCode: 403);
                var user = await db.Users.FirstOrDefaultAsync(u => u.Id == id && !u.IsDeleted);
                if (user == null)
                    return Results.NotFound(new { message = "User not found." });
                user.IsActive = true;
                user.UpdatedAt = DateTime.UtcNow;
                await db.SaveChangesAsync();
                return Results.Ok(new { message = $"{user.FirstName} {user.LastName} activated." });
            }).RequireAuthorization().WithName("ActivateUser").WithTags("Users");
        }
    }
}
