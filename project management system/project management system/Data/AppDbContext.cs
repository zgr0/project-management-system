using Microsoft.EntityFrameworkCore;
using project_management_system.Models;

namespace project_management_system.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<UserModel> Users { get; set; }
        public DbSet<ProjectModel> Projects { get; set; }
        public DbSet<TaskModel> Tasks { get; set; }
        public DbSet<CommentModel> Comments { get; set; }
        public DbSet<ProjectMemberModel> ProjectMembers { get; set; }
        public DbSet<TaskHistoriesModel> TaskHistories { get; set; }
        public DbSet<TaskTimeLogModel> TaskTimeLogs { get; set; }
        public DbSet<AttachmentModel> Attachments { get; set; }
    }
}
