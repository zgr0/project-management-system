using Microsoft.EntityFrameworkCore;
using project_management_system.Data;

namespace project_management_system.Endpoints
{
    public record UpdateCommentRequest(string Content, int RequesterId);

    public class CommentEndpoints
    {
        public static void MapCommentEndpoints(WebApplication app)
        {
            var group = app.MapGroup("/api/comments").WithTags("Comments");

            group.MapPut("/{id}", async (int id, UpdateCommentRequest req, AppDbContext db) =>
            {
                if (string.IsNullOrWhiteSpace(req.Content))
                    return Results.BadRequest(new { message = "Content required." });

                var comment = await db.Comments.FirstOrDefaultAsync(c => c.Id == id && !c.IsDeleted);
                if (comment == null) return Results.NotFound(new { message = "Comment not found." });

                bool isAuthor = comment.UserId == req.RequesterId;
                bool isAdmin = await AuthHelper.IsAdmin(db, req.RequesterId);
                if (!isAuthor && !isAdmin)
                    return Results.Json(new { message = "Access denied. Only the author or an Admin can edit comments." }, statusCode: 403);

                comment.Content = req.Content;
                comment.UpdatedAt = DateTime.UtcNow;
                await db.SaveChangesAsync();
                return Results.Ok(new { comment.Id, comment.Content, comment.UpdatedAt });
            }).WithName("UpdateComment");

            group.MapDelete("/{id}", async (int id, int requesterId, AppDbContext db) =>
            {
                var comment = await db.Comments.FirstOrDefaultAsync(c => c.Id == id && !c.IsDeleted);
                if (comment == null) return Results.NotFound(new { message = "Comment not found." });

                bool isAuthor = comment.UserId == requesterId;
                bool isAdmin = await AuthHelper.IsAdmin(db, requesterId);
                if (!isAuthor && !isAdmin)
                    return Results.Json(new { message = "Access denied. Only the author or an Admin can delete comments." }, statusCode: 403);

                comment.IsDeleted = true;
                comment.UpdatedAt = DateTime.UtcNow;
                await db.SaveChangesAsync();
                return Results.Ok(new { message = "Comment deleted." });
            }).WithName("DeleteComment");
        }
    }
}
