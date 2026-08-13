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

        /// <summary>
        /// Per-account upload size override, set by an admin. Null inherits the department
        /// limit (and then the global default); -1 means unlimited; any other value is bytes.
        /// </summary>
        public long? MaxUploadSizeBytes { get; set; }

        /// <summary>
        /// Bumped whenever every existing token for this user must stop working
        /// (logout, password change, deactivation). Tokens carry this as a claim and are
        /// rejected when it no longer matches.
        /// </summary>
        public int TokenVersion { get; set; }

        /// <summary>
        /// Expiry of the currently active session, or null when the user has none.
        /// A second login is refused while this is in the future — oldest login wins.
        /// </summary>
        public DateTime? ActiveSessionExpiresAt { get; set; }

    }
}
