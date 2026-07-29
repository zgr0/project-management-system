using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using project_management_system.Data;
using project_management_system.Models;

namespace project_management_system.Endpoints
{
    internal static class AuthHelper
    {
        internal static async Task<bool> IsProjectMemberOrOwner(AppDbContext db, int projectId, int userId)
        {
            var project = await db.Projects
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == projectId && !p.IsDeleted);
            var userRole = await db.Users
                .AsNoTracking()
                .Where(u => u.Id == userId && !u.IsDeleted)
                .Select(u => u.Role)
                .FirstOrDefaultAsync();
            if (userRole == Models.RoleEnum.Admin) return true;
            if (userRole == Models.RoleEnum.ProjectManager && project != null && project.OwnerId == userId) return true;
           
            return await db.ProjectMembers
                .AnyAsync(m => m.ProjectId == projectId && m.UserId == userId && m.IsActive);
        }

        internal static async Task<bool> IsAdmin(AppDbContext db, int userId)
        { 

            return await db.Users
                .AsNoTracking()
                .AnyAsync(u => u.Id == userId
                            && !u.IsDeleted
                            && u.Role == RoleEnum.Admin);
        }

        internal static async Task<bool> IsProjectOwnerOrAdmin(AppDbContext db, int projectId, int userId)
        {
            if (await IsAdmin(db, userId)) return true;
            var project = await db.Projects
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == projectId && !p.IsDeleted);
            var userRole = await db.Users
                .AsNoTracking()
                .Where(u => u.Id == userId && !u.IsDeleted)
                .Select(u => u.Role)
                .FirstOrDefaultAsync();
            if (userRole == Models.RoleEnum.ProjectManager && project != null && project.OwnerId == userId) return true;
            return false;
        }
        
    }
}
