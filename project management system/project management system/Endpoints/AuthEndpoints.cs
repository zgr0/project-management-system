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

            // Feeds the register page dropdown; also the whitelist /register validates against.
            group.MapGet("/departments", (IConfiguration cfg) => Results.Ok(ReadDepartments(cfg)))
                .WithName("GetDepartments");

            group.MapPost("/register", async (RegisterRequest request, AppDbContext db, IConfiguration cfg) =>
            {
                if (request.Password.Length < 8)
                    return Results.BadRequest(new { message = "Password must be at least 8 characters." });
                if (await db.Users.AnyAsync(u => u.Email == request.Email))
                    return Results.BadRequest(new { message = "Email already exists." });

                // Only accept a department from the configured list, and store it in that list's
                // casing so per-department settings keyed on the name match reliably.
                string? department = null;
                if (!string.IsNullOrWhiteSpace(request.Department))
                {
                    department = ReadDepartments(cfg)
                        .FirstOrDefault(d => string.Equals(d, request.Department.Trim(), StringComparison.OrdinalIgnoreCase));
                    if (department == null)
                        return Results.BadRequest(new { message = "Invalid department." });
                }

                var user = new UserModel
                {
                    FirstName = request.FirstName,
                    LastName = request.LastName,
                    Email = request.Email,
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
                    Role = RoleEnum.TeamMember,
                    Department = department,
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

                // Oldest login wins: while a session is still live, refuse to start a second one.
                if (user.ActiveSessionExpiresAt.HasValue && user.ActiveSessionExpiresAt.Value > DateTime.UtcNow)
                    return Results.Json(new
                    {
                        message = "This account is already signed in on another device. Log out there first, or wait for that session to expire.",
                        activeSessionExpiresAt = user.ActiveSessionExpiresAt.Value
                    }, statusCode: 409);

                user.ActiveSessionExpiresAt = DateTime.UtcNow.Add(JwtService.TokenLifetime);
                await db.SaveChangesAsync();

                var token = jwt.GenerateToken(user);
                return Results.Ok(new
                {
                    message = "Giriş Başarılı",
                    user = new LoginResponse(user.Id, user.FirstName, user.LastName, user.Email, user.Role.ToString(), token)
                });
            }).WithName("LoginUser");

            group.MapPost("/logout", async (ClaimsPrincipal claimUser, AppDbContext db) =>
            {
                var callerId = int.Parse(claimUser.FindFirstValue(ClaimTypes.NameIdentifier)!);
                var user = await db.Users.FirstOrDefaultAsync(u => u.Id == callerId && !u.IsDeleted);
                if (user == null) return Results.NotFound(new { message = "User not found." });

                // Releases the session so the account can sign in again, and kills this token.
                user.TokenVersion++;
                user.ActiveSessionExpiresAt = null;
                await db.SaveChangesAsync();

                return Results.Ok(new { message = "Logged out." });
            }).RequireAuthorization().WithName("LogoutUser");

            group.MapPost("/change-password", async (ChangePasswordRequest req, ClaimsPrincipal claimUser, AppDbContext db) =>
            {
                var callerId = int.Parse(claimUser.FindFirstValue(ClaimTypes.NameIdentifier)!);
                var user = await db.Users.FirstOrDefaultAsync(u => u.Id == callerId && !u.IsDeleted);
                if (user == null)
                    return Results.NotFound(new { message = "User not found." });
                if (!BCrypt.Net.BCrypt.Verify(req.CurrentPassword, user.PasswordHash))
                    return Results.BadRequest(new { message = "Current password is incorrect." });
                if (req.NewPassword.Length < 8)
                    return Results.BadRequest(new { message = "New password must be at least 8 characters." });
                user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.NewPassword);
                user.UpdatedAt = DateTime.UtcNow;
                // A password change must not leave the old token usable — end the session too.
                user.TokenVersion++;
                user.ActiveSessionExpiresAt = null;
                await db.SaveChangesAsync();
                return Results.Ok(new { message = "Password changed successfully. Please log in again." });
            }).RequireAuthorization().WithName("ChangePassword");
        }

        private static readonly string[] DefaultDepartments =
            { "Yönetim", "Ürün", "Yazılım", "Tasarım", "Diğer" };

        private static string[] ReadDepartments(IConfiguration cfg)
        {
            var configured = cfg.GetSection("Departments").Get<string[]>();
            return configured == null || configured.Length == 0
                ? DefaultDepartments
                : configured.Where(d => !string.IsNullOrWhiteSpace(d)).Select(d => d.Trim()).ToArray();
        }
    }
}
