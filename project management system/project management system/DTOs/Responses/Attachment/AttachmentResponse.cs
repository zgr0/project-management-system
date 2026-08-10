namespace project_management_system.DTOs.Responses.Attachment
{
    public record AttachmentResponse(
        int Id,
        string FileName,
        string ContentType,
        long FileSize,
        int UploadedByUserId,
        string UploadedByUserName,
        DateTime CreatedAt
    );
}
