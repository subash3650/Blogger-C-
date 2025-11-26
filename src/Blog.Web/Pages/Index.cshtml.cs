using Blog.Application.Common;
using Blog.Application.DTOs;
using Blog.Application.DTOs.Posts;
using Blog.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Blog.Web.Pages;

public class IndexModel : PageModel
{
    private readonly IPostService _postService;
    private readonly ICategoryService _categoryService;
    private readonly ITagService _tagService;

    public IndexModel(IPostService postService, ICategoryService categoryService, ITagService tagService)
    {
        _postService = postService;
        _categoryService = categoryService;
        _tagService = tagService;
    }

    public PagedResult<PostListDto> Posts { get; set; } = new();
    public List<CategoryDto> Categories { get; set; } = new();
    public List<TagDto> Tags { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public string? SearchTerm { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Category { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Tag { get; set; }

    [BindProperty(SupportsGet = true)]
    public int PageNum { get; set; } = 1;

    public async Task OnGetAsync()
    {
        Posts = await _postService.GetPostsAsync(PageNum, 5, Tag, Category, null, SearchTerm);
        Categories = await _categoryService.GetAllCategoriesAsync();
        Tags = await _tagService.GetAllTagsAsync();
    }
}
