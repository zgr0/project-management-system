using System.ComponentModel.DataAnnotations;

namespace project_management_system.Models
{
    public class TaskTimeLogModel
    {
        public int Id { get; set; }
        public int TaskId { get; set; }
        public TaskModel Task { get; set; } = null!;
        public int UserId { get; set; }
        public UserModel User { get; set; } = null!;

        [Range(0, double.MaxValue, ErrorMessage = "Hours cannot be negative.")]
        public decimal Hours { get; set; }

        [MaxLength(500)]
        public string? Description { get; set; }

        public DateTime WorkDate { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
