namespace project_management_system.DTOs.Responses.User
{
    public record UserResponse(
        int Id,
        string FirstName,
        string LastName,
        string Email,
        string Role,
        string? Department,
        bool IsActive,
        /// <summary>Per-account upload override: null inherits, -1 unlimited, else bytes.</summary>
        long? MaxUploadSizeBytes = null,
        /// <summary>The limit actually in force once department/default fallbacks are applied; null means unlimited.</summary>
        long? EffectiveMaxUploadSizeBytes = null
    );
}
