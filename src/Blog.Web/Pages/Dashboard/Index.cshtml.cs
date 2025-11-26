using Blog.Application.DTOs.Posts;
using Blog.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;

namespace Blog.Web.Pages.Dashboard;

[Authorize]
public class IndexModel : PageModel
{
    private readonly IPostService _postService;

    public IndexModel(IPostService postService)
    {
        _postService = postService;
    }

    public List<PostListDto> Posts { get; set; } = new();

    public async Task OnGetAsync()
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userId != null)
        {
            // We need a method to get all posts for an author (including drafts)
            // Currently GetPostsAsync filters by status unless we modify it or add a new method
            // For now, let's use GetPostsAsync with author filter and status null (all)
            var result = await _postService.GetPostsAsync(1, 100, null, null, User.Identity!.Name, null, null);
            Posts = result.Items;
        }
    }

    public async Task<IActionResult> OnPostDeleteAsync(Guid id)
    {
        var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        await _postService.DeletePostAsync(id, userId);
        return RedirectToPage();
    }
}
