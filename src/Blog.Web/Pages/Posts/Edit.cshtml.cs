using Blog.Application.DTOs.Posts;
using Blog.Application.Interfaces;
using Blog.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Security.Claims;

namespace Blog.Web.Pages.Posts;

[Authorize]
public class EditModel : PageModel
{
    private readonly IPostService _postService;
    private readonly ICategoryService _categoryService;

    public EditModel(IPostService postService, ICategoryService categoryService)
    {
        _postService = postService;
        _categoryService = categoryService;
    }

    [BindProperty]
    public UpdatePostDto Input { get; set; } = new();

    [BindProperty]
    public string Tags { get; set; } = string.Empty;

    public PostStatus PostStatus { get; set; }
    public SelectList Categories { get; set; } = null!;

    public async Task<IActionResult> OnGetAsync(Guid id)
    {
        var post = await _postService.GetPostByIdAsync(id);
        if (post == null) return NotFound();

        var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        if (post.AuthorId != userId && !User.IsInRole("Admin"))
        {
            return Forbid();
        }

        Input = new UpdatePostDto
        {
            Title = post.Title,
            Content = post.Content,
            Excerpt = post.Excerpt,
            FeaturedImageUrl = post.FeaturedImageUrl,
            CategoryId = post.CategoryName != null ? (await _categoryService.GetAllCategoriesAsync()).FirstOrDefault(c => c.Name == post.CategoryName)?.Id : null,
            Tags = post.Tags
        };

        Tags = string.Join(", ", post.Tags);
        PostStatus = post.Status;

        var categories = await _categoryService.GetAllCategoriesAsync();
        Categories = new SelectList(categories, "Id", "Name");

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(Guid id)
    {
        if (!ModelState.IsValid)
        {
            var categories = await _categoryService.GetAllCategoriesAsync();
            Categories = new SelectList(categories, "Id", "Name");
            return Page();
        }

        if (!string.IsNullOrWhiteSpace(Tags))
        {
            Input.Tags = Tags.Split(',', StringSplitOptions.RemoveEmptyEntries)
                             .Select(t => t.Trim())
                             .ToList();
        }

        var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        await _postService.UpdatePostAsync(id, Input, userId);

        return RedirectToPage("/Dashboard/Index");
    }

    public async Task<IActionResult> OnPostPublishAsync(Guid id)
    {
        var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        await _postService.PublishPostAsync(id, userId);
        return RedirectToPage("/Dashboard/Index");
    }

    public async Task<IActionResult> OnPostUnpublishAsync(Guid id)
    {
        var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        await _postService.UnpublishPostAsync(id, userId);
        return RedirectToPage("/Dashboard/Index");
    }
}
