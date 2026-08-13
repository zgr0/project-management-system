using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using Microsoft.OpenApi;
using project_management_system.Data;
using project_management_system.Endpoints;
using project_management_system.Services;
using Swashbuckle.AspNetCore.SwaggerUI;
using System.Text;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!))
        };

        // A valid signature is not enough: the token must also match the user's current
        // TokenVersion, so logout / password change / deactivation take effect immediately
        // instead of waiting out the token lifetime.
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                var principal = context.Principal!;

                var userId = int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
                var tokenVersion = int.TryParse(principal.FindFirstValue(JwtService.TokenVersionClaim), out var v) ? v : -1;

                var user = await db.Users
                    .AsNoTracking()
                    .Where(u => u.Id == userId && !u.IsDeleted)
                    .Select(u => new { u.TokenVersion, u.IsActive })
                    .FirstOrDefaultAsync();

                if (user == null || !user.IsActive || user.TokenVersion != tokenVersion)
                    context.Fail("Session is no longer valid.");
            }
        };
    })
    .AddCookie("AdminCookie", options =>
    {
        options.LoginPath = "/admin/login";
        options.AccessDeniedPath = "/admin/login";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
    });

builder.Services.AddAuthorization();
builder.Services.AddScoped<JwtService>();
builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();
builder.Services.AddScoped<IEmailNotificationService, EmailNotificationService>();
builder.Services.AddScoped<IFileStorageService, FileStorageService>();

// Attachment size is enforced per department in the upload handler, so the 128 MB multipart
// limit must not reject the request first. The upload routes additionally opt out of Kestrel's
// 30 MB body limit; every other endpoint keeps it.
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(o =>
{
    o.MultipartBodyLengthLimit = long.MaxValue;
});
builder.Services.AddHostedService<DueDateReminderService>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, ct) =>
    {
        document.Info = new()
        {
            Title = "Project Management API",
            Version = "v1",
            Description = "JWT-authenticated REST API. Regular users: POST /api/auth/login. Admins: POST /api/admin/auth/login. Paste the returned token into the Authorize button."
        };
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "Paste the JWT token from POST /api/auth/login (users) or POST /api/admin/auth/login (admins)"
        };
        return Task.CompletedTask;
    });

    options.AddOperationTransformer((operation, context, ct) =>
    {
        var requiresAuth = context.Description.ActionDescriptor.EndpointMetadata
            .OfType<Microsoft.AspNetCore.Authorization.IAuthorizeData>()
            .Any();
        if (requiresAuth)
        {
            operation.Security =
            [
                new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference("Bearer", context.Document, null)] = []
                }
            ];
        }
        return Task.CompletedTask;
    });
});

builder.Services.AddControllersWithViews();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
else
{
    app.UseHttpsRedirection();
}

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapOpenApi();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi/v1.json", "Project Management API v1");
    options.RoutePrefix = "swagger";
});

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

AuthEndpoints.MapAuthEndpoints(app);
UserEndpoint.MapUserEndpoints(app);
ProjectEndpoints.MapProjectEndpoints(app);
TaskEndpoints.MapTaskEndpoints(app);
CommentEndpoints.MapCommentEndpoints(app);
AttachmentEndpoints.MapAttachmentEndpoints(app);
ActivityEndpoints.MapActivityEndpoints(app);
AdminEndpoints.MapAdminEndpoints(app);

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (app.Environment.IsEnvironment("Testing"))
        db.Database.EnsureCreated();
    else
        db.Database.Migrate();
    await project_management_system.Data.DbSeeder.SeedAsync(db);
}

app.Run();

public partial class Program { }
