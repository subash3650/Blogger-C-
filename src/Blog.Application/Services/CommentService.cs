using Blog.Application.DTOs.Comments;
using Blog.Application.Interfaces;
using Blog.Domain.Entities;
using Blog.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Blog.Application.Services;

public class CommentService : ICommentService
{
    private readonly ApplicationDbContext _context;

    public CommentService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<CommentDto>> GetCommentsByPostIdAsync(Guid postId)
    {
        var comments = await _context.Comments
            .Include(c => c.Author)
            .Include(c => c.Replies).ThenInclude(r => r.Author)
            .Where(c => c.PostId == postId && c.ParentCommentId == null && c.IsApproved)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();

        return comments.Select(MapToDto).ToList();
    }

    public async Task<CommentDto> CreateCommentAsync(Guid postId, CreateCommentDto createCommentDto, Guid? userId)
    {
        var comment = new Comment
        {
            PostId = postId,
            Content = createCommentDto.Content,
            ParentCommentId = createCommentDto.ParentCommentId,
            AuthorId = userId,
            GuestName = userId == null ? createCommentDto.GuestName : null,
            IsApproved = false // Requires approval by default
        };

        _context.Comments.Add(comment);
        await _context.SaveChangesAsync();

        // Reload to get author info if needed
        if (userId != null)
        {
            await _context.Entry(comment).Reference(c => c.Author).LoadAsync();
        }

        return MapToDto(comment);
    }

    public async Task<CommentDto> UpdateCommentAsync(Guid id, UpdateCommentDto updateCommentDto, Guid userId)
    {
        var comment = await _context.Comments.FindAsync(id);
        if (comment == null) throw new Exception("Comment not found");

        if (comment.AuthorId != userId)
            throw new UnauthorizedAccessException("Not authorized to update this comment");

        comment.Content = updateCommentDto.Content;
        await _context.SaveChangesAsync();

        return MapToDto(comment);
    }

    public async Task<bool> DeleteCommentAsync(Guid id, Guid userId, bool isAdmin)
    {
        var comment = await _context.Comments.FindAsync(id);
        if (comment == null) return false;

        if (!isAdmin && comment.AuthorId != userId)
            throw new UnauthorizedAccessException("Not authorized to delete this comment");

        _context.Comments.Remove(comment);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ApproveCommentAsync(Guid id)
    {
        var comment = await _context.Comments.FindAsync(id);
        if (comment == null) return false;

        comment.IsApproved = true;
        await _context.SaveChangesAsync();
        return true;
    }

    private CommentDto MapToDto(Comment c)
    {
        return new CommentDto
        {
            Id = c.Id,
            PostId = c.PostId,
            Content = c.Content,
            AuthorName = c.Author?.DisplayName ?? c.GuestName ?? "Guest",
            AuthorId = c.AuthorId,
            ParentCommentId = c.ParentCommentId,
            IsApproved = c.IsApproved,
            CreatedAt = c.CreatedAt,
            Replies = c.Replies
                .Where(r => r.IsApproved)
                .OrderBy(r => r.CreatedAt)
                .Select(MapToDto)
                .ToList()
        };
    }
}
