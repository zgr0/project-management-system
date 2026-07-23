namespace project_management_system.Models
{
    public class CommentModel
    {
        public int Id { get; set; }
        public string Content { get; set; } = string.Empty;
        public int? TaskId { get; set; }
        public TaskModel? Task { get; set; }
        public int? ProjectId { get; set; }
        public ProjectModel? Project { get; set; }
        public int UserId { get; set; }
        public UserModel User { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public bool IsDeleted { get; set; }
    }
}
