namespace project_management_system.Models
{
    public class TaskModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int ProjectId { get; set; }
        public ProjectModel Project { get; set; } = null!;
        public int? AssignedToUserId { get; set; }
        public UserModel? AssignedToUser { get; set; }
        public int CreatedByUserId { get; set; }
        public UserModel CreatedByUser { get; set; } = null!;
        public TaskStatus Status { get; set; }
        public TaskPriority Priority { get; set; }
        public DateTime? DueDate { get; set; }
        public decimal? EstimatedHours { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public bool IsDeleted { get; set; }
    }

    public enum TaskStatus
    {
        Todo,
        InProgress,
        InReview,
        Done
    }

    public enum TaskPriority
    {
        Low,
        Medium,
        High,
        Critical
    }
}
