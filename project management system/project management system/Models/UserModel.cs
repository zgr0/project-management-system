using System.ComponentModel.DataAnnotations;

namespace project_management_system.Models
{
    public enum RoleEnum
    {
        Admin,
        ProjectManager,
        TeamMember,
        Viewer,
    }
    public class UserModel
    {
        public int Id { get; set; }
        [StringLength(50,ErrorMessage =("50 karakterden fazla olamaz"))]
        public required string FirstName { get; set; }
        [StringLength(50, ErrorMessage = ("50 karakterden fazla olamaz"))]
        public required string LastName { get; set; }
        
        public required string PasswordHash{ get; set; }
        public required string Email { get; set; }
        public required RoleEnum Role { get; set; }

        [StringLength(100, ErrorMessage = ("100 karakterden fazla olamaz"))]
        public string? Department { get; set; }
        public required DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public bool IsActive { get; set; }
        public bool IsDeleted { get; set; }

    }
}
