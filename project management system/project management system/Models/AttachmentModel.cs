namespace project_management_system.Models
{
    public class AttachmentModel
    {
        public int Id { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string StoredFileName { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        public long FileSize { get; set; }
        public int? TaskId { get; set; }
        public TaskModel? Task { get; set; }
        public int? ProjectId { get; set; }
        public ProjectModel? Project { get; set; }
        public int UploadedByUserId { get; set; }
        public UserModel UploadedByUser { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
        public bool IsDeleted { get; set; }
    }
}
