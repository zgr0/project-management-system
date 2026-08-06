using Microsoft.AspNetCore.Identity.Data;
using Microsoft.EntityFrameworkCore;
using project_management_system.Data;
using project_management_system.Models;
using project_management_system.DTOs.Responses.Auth;
using project_management_system.Services;
using RegisterRequest = project_management_system.DTOs.Requests.Auth.RegisterRequest;
using ChangePasswordRequest = project_management_system.DTOs.Requests.Auth.ChangePasswordRequest;
using System.Security.Claims;

namespace project_management_system.Endpoints
{
    public class AuthEndpoints
    {
        public static void MapAuthEndpoints(WebApplication app)
        {
            var group = app.MapGroup("/api/auth").WithTags("Auth");

            group.MapPost("/register", async (RegisterRequest request, AppDbContext db) =>
            {
                if (request.Password.Length < 8)
                    return Results.BadRequest(new { message = "Password must be at least 8 characters." });
                if (await db.Users.AnyAsync(u => u.Email == request.Email))
                    return Results.BadRequest(new { message = "Email already exists." });

                var user = new UserModel
                {
                    FirstName = request.FirstName,
                    LastName = request.LastName,
                    Email = request.Email,
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
                    Role = RoleEnum.TeamMember,
                    CreatedAt = DateTime.UtcNow,
                    IsActive = true,
                    IsDeleted = false
                };
                db.Users.Add(user);
                await db.SaveChangesAsync();
                return Results.Ok(new { message = "Kayıt Başarılı" });
            }).WithName("RegisterUser");

            group.MapPost("/login", async (LoginRequest request, AppDbContext db, JwtService jwt) =>
            {
                var user = await db.Users.FirstOrDefaultAsync(u => u.Email == request.Email && !u.IsDeleted);
                if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
                    return Results.BadRequest(new { message = "Yanlış parola veya eposta" });
                if (!user.IsActive)
                    return Results.BadRequest(new { message = "Account is deactivated. Contact your administrator." });
                if (user.Role == RoleEnum.Admin)
                    return Results.BadRequest(new { message = "Admin accounts must log in via /admin/login." });

                var token = jwt.GenerateToken(user);
                return Results.Ok(new
                {
                    message = "Giriş Başarılı",
                    user = new LoginResponse(user.Id, user.FirstName, user.LastName, user.Email, user.Role.ToString(), token)
                });
            }).WithName("LoginUser");

            group.MapPost("/change-password", async (ChangePasswordRequest req, ClaimsPrincipal claimUser, AppDbContext db) =>
            {
                var callerId = int.Parse(claimUser.FindFirstValue(ClaimTypes.NameIdentifier)!);
                if (!await AuthHelper.IsAdmin(db, callerId))
                    return Results.Json(new { message = "Access denied. Admin only." }, statusCode: 403);
                var user = await db.Users.FirstOrDefaultAsync(u => u.Id == callerId && !u.IsDeleted);
                if (user == null)
                    return Results.NotFound(new { message = "User not found." });
                if (!BCrypt.Net.BCrypt.Verify(req.CurrentPassword, user.PasswordHash))
                    return Results.BadRequest(new { message = "Current password is incorrect." });
                if (req.NewPassword.Length < 8)
                    return Results.BadRequest(new { message = "New password must be at least 8 characters." });
                user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.NewPassword);
                user.UpdatedAt = DateTime.UtcNow;
                await db.SaveChangesAsync();
                return Results.Ok(new { message = "Password changed successfully." });
            }).RequireAuthorization().WithName("ChangePassword");
        }
    }
}
