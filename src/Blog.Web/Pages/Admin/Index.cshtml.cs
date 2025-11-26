using Blog.Application.DTOs.Posts;
using Blog.Application.Interfaces;
using Blog.Domain.Entities;
using Blog.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Blog.Web.Pages.Admin;

[Authorize(Roles = "Admin")]
public class IndexModel : PageModel
{
    private readonly ApplicationDbContext _context;
    private readonly IPostService _postService;

    public IndexModel(ApplicationDbContext context, IPostService postService)
    {
        _context = context;
        _postService = postService;
    }

    public int TotalPosts { get; set; }
    public int PublishedPosts { get; set; }
    public int PendingComments { get; set; }
    public int TotalUsers { get; set; }
    public List<PostListDto> RecentPosts { get; set; } = new();

    public async Task OnGetAsync()
    {
        TotalPosts = await _context.Posts.CountAsync();
        PublishedPosts = await _context.Posts.CountAsync(p => p.Status == Domain.Enums.PostStatus.Published);
        PendingComments = await _context.Comments.CountAsync(c => !c.IsApproved);
        TotalUsers = await _context.Users.CountAsync();

        var result = await _postService.GetPostsAsync(1, 5, null, null, null, null, null);
        RecentPosts = result.Items;
    }
}
