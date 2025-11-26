using Blog.Application.Interfaces;
using Blog.Domain.Entities;
using Blog.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Blog.Web.Pages.Admin;

[Authorize(Roles = "Admin")]
public class CommentsModel : PageModel
{
    private readonly ApplicationDbContext _context;
    private readonly ICommentService _commentService;

    public CommentsModel(ApplicationDbContext context, ICommentService commentService)
    {
        _context = context;
        _commentService = commentService;
    }

    public List<Comment> PendingComments { get; set; } = new();

    public async Task OnGetAsync()
    {
        PendingComments = await _context.Comments
            .Include(c => c.Post)
            .Include(c => c.Author)
            .Where(c => !c.IsApproved)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();
    }

    public async Task<IActionResult> OnPostApproveAsync(Guid id)
    {
        await _commentService.ApproveCommentAsync(id);
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(Guid id)
    {
        // Admin can delete any comment
        // We need to pass a userId, but since it's admin, we can pass admin's ID and set isAdmin=true
        // Or we can just use the context directly here for simplicity since we are in Admin page
        // But better to use service
        var comment = await _context.Comments.FindAsync(id);
        if (comment != null)
        {
            _context.Comments.Remove(comment);
            await _context.SaveChangesAsync();
        }
        return RedirectToPage();
    }
}
