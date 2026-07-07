using Microsoft.EntityFrameworkCore;
using project_management_system.Data;
namespace project_management_system.Endpoints
{
    public class UserEndpoint
    {
        public static void MapUserEndpoints(WebApplication app)
        {
            app.MapGet("/api/users", async (AppDbContext db) =>
            {
                var users = await db.Users.ToListAsync();
                return  Results.Ok(users);
            }).WithName("GetAllUsers");     
        }
    }
}
