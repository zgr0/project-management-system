namespace project_management_system.Models
{
    public class TaskHistoriesModel
    {
        public int Id { get; set; }
        public int TaskId { get; set; }
        public TaskModel Task { get; set; } = null!;
        public int ChangedByUserId { get; set; }
        public UserModel ChangedByUser { get; set; } = null!;
        public TaskChangeType ChangeType { get; set; }
        public string? OldValue { get; set; }
        public string? NewValue { get; set; }
        public string? Description { get; set; }
        public DateTime CreatedAt { get; set; }
    }
    public enum TaskChangeType
    {
        StatusChanged,
        AssignedUserChanged,
        PriorityChanged,
        Updated
    }
}
