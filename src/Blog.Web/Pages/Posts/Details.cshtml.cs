using Blog.Application.DTOs.Comments;
using Blog.Application.DTOs.Posts;
using Blog.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;

namespace Blog.Web.Pages.Posts;

public class DetailsModel : PageModel
{
    private readonly IPostService _postService;
    private readonly ICommentService _commentService;

    public DetailsModel(IPostService postService, ICommentService commentService)
    {
        _postService = postService;
        _commentService = commentService;
    }

    public PostDto Post { get; set; } = null!;
    public List<CommentDto> Comments { get; set; } = new();

    [BindProperty]
    public string Content { get; set; } = string.Empty;

    [BindProperty]
    public string? GuestName { get; set; }

    public async Task<IActionResult> OnGetAsync(string slug)
    {
        var post = await _postService.GetPostBySlugAsync(slug);
        if (post == null)
        {
            return NotFound();
        }

        Post = post;
        Comments = await _commentService.GetCommentsByPostIdAsync(post.Id);

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(string slug)
    {
        var post = await _postService.GetPostBySlugAsync(slug);
        if (post == null) return NotFound();

        if (!ModelState.IsValid)
        {
            Post = post;
            Comments = await _commentService.GetCommentsByPostIdAsync(post.Id);
            return Page();
        }

        var createCommentDto = new CreateCommentDto
        {
            Content = Content,
            GuestName = GuestName
        };

        Guid? userId = null;
        if (User.Identity?.IsAuthenticated == true)
        {
            userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        }

        await _commentService.CreateCommentAsync(post.Id, createCommentDto, userId);

        return RedirectToPage(new { slug });
    }
}
