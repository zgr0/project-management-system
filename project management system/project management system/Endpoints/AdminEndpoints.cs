using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using project_management_system.Data;
using project_management_system.DTOs.Responses.Auth;
using project_management_system.Models;
using project_management_system.Services;
using ModelTaskStatus = project_management_system.Models.TaskStatus;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace project_management_system.Endpoints
{
    public class AdminEndpoints
    {
        public static void MapAdminEndpoints(WebApplication app)
        {
            // Dedicated admin login — regular /api/auth/login rejects Admin accounts
            app.MapPost("/api/admin/auth/login", async (LoginRequest req, AppDbContext db, JwtService jwt) =>
            {
                var user = await db.Users.FirstOrDefaultAsync(u => u.Email == req.Email && !u.IsDeleted);
                if (user == null || !BCrypt.Net.BCrypt.Verify(req.Password, user.PasswordHash))
                    return Results.BadRequest(new { message = "Invalid email or password." });
                if (!user.IsActive)
                    return Results.BadRequest(new { message = "Account is deactivated." });
                if (user.Role != RoleEnum.Admin)
                    return Results.Json(new { message = "Access denied. Admin role required." }, statusCode: 403);

                var token = jwt.GenerateToken(user);
                return Results.Ok(new
                {
                    message = "Login successful.",
                    user = new LoginResponse(user.Id, user.FirstName, user.LastName, user.Email, user.Role.ToString(), token)
                });
            }).WithName("AdminLogin").WithTags("Admin");

            app.MapPost("/api/admin/session", async (HttpContext ctx, IConfiguration config, AdminSessionRequest req) =>
            {
                var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!));
                var handler = new JwtSecurityTokenHandler();
                try
                {
                    var principal = handler.ValidateToken(req.Token, new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ValidIssuer = config["Jwt:Issuer"],
                        ValidAudience = config["Jwt:Audience"],
                        IssuerSigningKey = key
                    }, out _);

                    if (principal.FindFirstValue(ClaimTypes.Role) != "Admin")
                        return Results.Json(new { message = "Access denied. Admin only." }, statusCode: 403);

                    var identity = new ClaimsIdentity(principal.Claims, "AdminCookie");
                    await ctx.SignInAsync("AdminCookie", new ClaimsPrincipal(identity),
                        new AuthenticationProperties { IsPersistent = true, ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8) });

                    return Results.Ok(new { message = "ok" });
                }
                catch
                {
                    return Results.Unauthorized();
                }
            }).WithName("AdminCreateSession").WithTags("Admin");

            app.MapDelete("/api/admin/session", async (HttpContext ctx) =>
            {
                await ctx.SignOutAsync("AdminCookie");
                return Results.Ok();
            }).WithName("AdminDeleteSession").WithTags("Admin");

            app.MapGet("/api/admin/stats", async (AppDbContext db, ClaimsPrincipal claimUser) =>
            {
                var callerId = int.Parse(claimUser.FindFirstValue(ClaimTypes.NameIdentifier)!);
                if (!await AuthHelper.IsAdmin(db, callerId))
                    return Results.Json(new { message = "Access denied." }, statusCode: 403);

                var now = DateTime.UtcNow;
                var totalProjects = await db.Projects.CountAsync(p => !p.IsDeleted);
                var totalTasks = await db.Tasks.CountAsync(t => !t.IsDeleted);
                var openTasks = await db.Tasks.CountAsync(t => !t.IsDeleted && t.Status != ModelTaskStatus.Done);
                var overdueTasks = await db.Tasks.CountAsync(t =>
                    !t.IsDeleted && t.DueDate != null && t.DueDate < now && t.Status != ModelTaskStatus.Done);

                return Results.Ok(new { totalProjects, totalTasks, openTasks, overdueTasks });
            }).RequireAuthorization().WithName("AdminStats").WithTags("Admin");
        }
    }

    public record AdminSessionRequest(string Token);
}
