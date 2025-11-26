using Blog.Application.DTOs.Comments;

namespace Blog.Application.Interfaces;

public interface ICommentService
{
    Task<List<CommentDto>> GetCommentsByPostIdAsync(Guid postId);
    Task<CommentDto> CreateCommentAsync(Guid postId, CreateCommentDto createCommentDto, Guid? userId);
    Task<CommentDto> UpdateCommentAsync(Guid id, UpdateCommentDto updateCommentDto, Guid userId);
    Task<bool> DeleteCommentAsync(Guid id, Guid userId, bool isAdmin);
    Task<bool> ApproveCommentAsync(Guid id);
}
