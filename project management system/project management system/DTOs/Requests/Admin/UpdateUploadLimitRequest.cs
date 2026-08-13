namespace project_management_system.DTOs.Requests.Admin
{
    /// <summary>
    /// Per-account upload size override. Null clears it (inherit department/default),
    /// -1 means unlimited, any other value is a byte count.
    /// </summary>
    public record UpdateUploadLimitRequest(long? MaxUploadSizeBytes);
}
