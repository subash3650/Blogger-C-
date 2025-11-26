using Blog.Application.DTOs.Comments;
using Blog.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Blog.Web.Controllers;

[ApiController]
[Route("api")]
public class CommentsController : ControllerBase
{
    private readonly ICommentService _commentService;

    public CommentsController(ICommentService commentService)
    {
        _commentService = commentService;
    }

    /// <summary>
    /// Get comments for a post
    /// </summary>
    [HttpGet("posts/{postId}/comments")]
    public async Task<IActionResult> GetComments(Guid postId)
    {
        var comments = await _commentService.GetCommentsByPostIdAsync(postId);
        return Ok(comments);
    }

    /// <summary>
    /// Create a comment
    /// </summary>
    [HttpPost("posts/{postId}/comments")]
    public async Task<IActionResult> CreateComment(Guid postId, [FromBody] CreateCommentDto createCommentDto)
    {
        Guid? userId = null;
        if (User.Identity?.IsAuthenticated == true)
        {
            userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        }

        var comment = await _commentService.CreateCommentAsync(postId, createCommentDto, userId);
        return Ok(comment);
    }

    /// <summary>
    /// Update a comment
    /// </summary>
    [HttpPut("comments/{id}")]
    [Authorize]
    public async Task<IActionResult> UpdateComment(Guid id, [FromBody] UpdateCommentDto updateCommentDto)
    {
        try
        {
            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var comment = await _commentService.UpdateCommentAsync(id, updateCommentDto, userId);
            return Ok(comment);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>
    /// Delete a comment
    /// </summary>
    [HttpDelete("comments/{id}")]
    [Authorize]
    public async Task<IActionResult> DeleteComment(Guid id)
    {
        try
        {
            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var isAdmin = User.IsInRole("Admin");
            var result = await _commentService.DeleteCommentAsync(id, userId, isAdmin);
            if (!result) return NotFound();
            return NoContent();
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    /// <summary>
    /// Approve a comment (Admin only)
    /// </summary>
    [HttpPatch("comments/{id}/approve")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ApproveComment(Guid id)
    {
        var result = await _commentService.ApproveCommentAsync(id);
        if (!result) return NotFound();
        return Ok(new { success = true });
    }
}
