using System;
namespace project_management_system.Models
{
    public class ProjectMemberModel
    {
        public int Id { get; set; }
        public int ProjectId { get; set; }
        public ProjectModel Project { get; set; } = null!;
        public int UserId { get; set; }
        public UserModel User { get; set; } = null!;
        public ProjectMemberRole Role { get; set; }
        public DateTime JoinedAt { get; set; }
        public bool IsActive { get; set; }
    }
    public enum ProjectMemberRole
    {
        Member,
        Contributor,
        Viewer,
        ProjectManager
    }
}
