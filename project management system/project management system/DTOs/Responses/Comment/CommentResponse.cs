namespace project_management_system.DTOs.Responses.Comment
{
    public record CommentResponse(
        int Id,
        string Content,
        int UserId,
        string UserName,
        string UserEmail,
        DateTime CreatedAt
    );
}
