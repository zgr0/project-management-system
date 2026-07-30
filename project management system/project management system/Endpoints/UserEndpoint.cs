using Microsoft.EntityFrameworkCore;
using project_management_system.Data;
using project_management_system.Models;
using project_management_system.DTOs.Requests.Auth;
using project_management_system.DTOs.Responses.User;

namespace project_management_system.Endpoints
{
    public class UserEndpoint
    {
        public static void MapUserEndpoints(WebApplication app)
        {
            app.MapGet("/api/users", async (AppDbContext db) =>
            {
                var users = await db.Users
                    .Where(u => !u.IsDeleted)
                    .Select(u => new UserResponse(u.Id, u.FirstName, u.LastName, u.Email, u.Role.ToString(), u.Department))
                    .ToListAsync();
                return Results.Ok(users);
            }).WithName("GetAllUsers");

            app.MapPost("/api/users/{id}/reset-password", async (int id, AdminResetPasswordRequest req, AppDbContext db) =>
            {
                bool isAdmin = await AuthHelper.IsAdmin(db, req.RequesterId);
                if (!isAdmin)
                    return Results.Json(new { message = "Access denied. Admin only." }, statusCode: 403);
                if (req.NewPassword.Length < 6)
                    return Results.BadRequest(new { message = "Password must be at least 6 characters." });
                var user = await db.Users.FirstOrDefaultAsync(u => u.Id == id && !u.IsDeleted);
                if (user == null)
                    return Results.NotFound(new { message = "User not found." });
                user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.NewPassword);
                user.UpdatedAt = DateTime.UtcNow;
                await db.SaveChangesAsync();
                return Results.Ok(new { message = $"Password reset for {user.FirstName} {user.LastName}." });
            }).WithName("AdminResetPassword");
            app.MapPatch("/api/users/{id}/role", async (int id, int requesterId, RoleEnum newRole, AppDbContext db) =>
            {
                bool isAdmin = await AuthHelper.IsAdmin(db, requesterId);
                if (!isAdmin)
                    return Results.Json(new { message = "Access denied. Admin only." }, statusCode: 403);
                var user = await db.Users.FirstOrDefaultAsync(u => u.Id == id && !u.IsDeleted);
                if (user == null)
                    return Results.NotFound(new { message = "User not found." });
                user.Role = newRole;
                user.UpdatedAt = DateTime.UtcNow;
                await db.SaveChangesAsync();
                return Results.Ok(new { message = $"User {user.FirstName} {user.LastName} role updated to {newRole}." });
            }).WithName("UpdateUserRole");
        
        
                
}
    }
}
