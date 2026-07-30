using Microsoft.AspNetCore.Identity.Data;
using Microsoft.EntityFrameworkCore;
using project_management_system.Data;
using project_management_system.Models;
using project_management_system.DTOs.Responses.Auth;
using RegisterRequest = project_management_system.DTOs.Requests.Auth.RegisterRequest;
using ChangePasswordRequest = project_management_system.DTOs.Requests.Auth.ChangePasswordRequest;

namespace project_management_system.Endpoints
{
    public class AuthEndpoints
    {
        public static void MapAuthEndpoints(WebApplication app)
        {
            var group = app.MapGroup("/api/auth").WithTags("Auth");

            group.MapPost("/register", async (RegisterRequest request, AppDbContext db) =>
            {
                if (await db.Users.AnyAsync(u => u.Email == request.Email))
                {
                    return Results.BadRequest(new { message = "Email already exists." });
                }
                var user = new UserModel
                {
                    FirstName = request.FirstName,
                    LastName = request.LastName,
                    Email = request.Email,
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
                    Role = request.Role,
                    CreatedAt = DateTime.UtcNow,
                    IsActive = true,
                    IsDeleted = false
                };
                db.Users.Add(user);
                await db.SaveChangesAsync();
                return Results.Ok(new { message = "Kayıt Başarılı" });
            }).WithName("RegisterUser");

            group.MapPost("/login", async (LoginRequest request, AppDbContext db) =>
            {
                var user = await db.Users.FirstOrDefaultAsync(u => u.Email == request.Email);
                if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
                {
                    return Results.BadRequest(new { message = "Yanlış parola veya eposta" });
                }
                return Results.Ok(new { message = "Giriş Başarılı", user = new LoginResponse(user.Id, user.FirstName, user.LastName, user.Email, user.Role.ToString()) });
            }).WithName("LoginUser");
            group.MapPost("/change-password", async (ChangePasswordRequest req, AppDbContext db) =>
            {
                var user = await db.Users.FirstOrDefaultAsync(u => u.Id == req.UserId && !u.IsDeleted);
                if (user == null)
                    return Results.NotFound(new { message = "User not found." });
                if (!BCrypt.Net.BCrypt.Verify(req.CurrentPassword, user.PasswordHash))
                    return Results.BadRequest(new { message = "Current password is incorrect." });
                if (req.NewPassword.Length < 6)
                    return Results.BadRequest(new { message = "New password must be at least 6 characters." });
                user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.NewPassword);
                user.UpdatedAt = DateTime.UtcNow;
                await db.SaveChangesAsync();
                return Results.Ok(new { message = "Password changed successfully." });
            }).WithName("ChangePassword");
        }
    }
}
