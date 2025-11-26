using Blog.Application.DTOs.Posts;
using Blog.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Security.Claims;

namespace Blog.Web.Pages.Posts;

[Authorize]
public class CreateModel : PageModel
{
    private readonly IPostService _postService;
    private readonly ICategoryService _categoryService;

    public CreateModel(IPostService postService, ICategoryService categoryService)
    {
        _postService = postService;
        _categoryService = categoryService;
    }

    [BindProperty]
    public CreatePostDto Input { get; set; } = new();

    [BindProperty]
    public string Tags { get; set; } = string.Empty;

    public SelectList Categories { get; set; } = null!;

    public async Task OnGetAsync()
    {
        var categories = await _categoryService.GetAllCategoriesAsync();
        Categories = new SelectList(categories, "Id", "Name");
    }

    public async Task<IActionResult> OnPostAsync()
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
        await _postService.CreatePostAsync(Input, userId);

        return RedirectToPage("/Dashboard/Index");
    }
}
