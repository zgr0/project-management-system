using Microsoft.EntityFrameworkCore;
using project_management_system.Data;

namespace project_management_system.Endpoints
{
    internal static class AuthHelper
    {
        internal static async Task<bool> IsProjectMemberOrOwner(AppDbContext db, int projectId, int userId)
        {
            var project = await db.Projects
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == projectId && !p.IsDeleted);
            if (project == null) return false;
            if (project.OwnerId == userId) return true;
            return await db.ProjectMembers
                .AnyAsync(m => m.ProjectId == projectId && m.UserId == userId && m.IsActive);
        }

        internal static async Task<bool> IsAdmin(AppDbContext db, int userId)
        {
            var user = await db.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == userId && !u.IsDeleted);
            return user?.Role == "Admin";
        }

        internal static async Task<bool> IsProjectOwnerOrAdmin(AppDbContext db, int projectId, int userId)
        {
            if (await IsAdmin(db, userId)) return true;
            var project = await db.Projects
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == projectId && !p.IsDeleted);
            return project?.OwnerId == userId;
        }
    }
}
