using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace project_management_system.Models
{
    public class ProjectModel
    {
        
        public int Id { get; set; } // Guid kullanmak isterseniz: public Guid Id { get; set; }

        
        public string Name { get; set; } = string.Empty; // Max 200 karakter, Required

        
        public string? Description { get; set; } // Nullable

        
        public DateTime StartDate { get; set; } // Required

       
        public DateTime? EndDate { get; set; } // Nullable

        
        public ProjectStatus Status { get; set; }

        
        public int OwnerId { get; set; }

        
        public UserModel Owner { get; set; } = null!;

       
        public bool IsArchived { get; set; }

      
        public DateTime? ArchivedAt { get; set; } // Nullable

        
        public DateTime CreatedAt { get; set; }

      
        public DateTime? UpdatedAt { get; set; } // Nullable

       
        public bool IsDeleted { get; set; }
    }

    
    public enum ProjectStatus
    {
        Planning,
        Active,
        OnHold,
        Completed,
        Cancelled
    }

}
