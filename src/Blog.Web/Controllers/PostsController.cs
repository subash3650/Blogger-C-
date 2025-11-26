using Blog.Application.Common;
using Blog.Application.DTOs.Posts;
using Blog.Application.Interfaces;
using Blog.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Blog.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PostsController : ControllerBase
{
    private readonly IPostService _postService;
    private readonly ILogger<PostsController> _logger;

    public PostsController(IPostService postService, ILogger<PostsController> logger)
    {
        _postService = postService;
        _logger = logger;
    }

    /// <summary>
    /// Get list of posts with pagination and filters
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<PostListDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPosts(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? tag = null,
        [FromQuery] string? category = null,
        [FromQuery] string? author = null,
        [FromQuery] string? search = null)
    {
        var result = await _postService.GetPostsAsync(page, pageSize, tag, category, author, search);
        return Ok(result);
    }

    /// <summary>
    /// Get single post by slug
    /// </summary>
    [HttpGet("{slug}")]
    [ProducesResponseType(typeof(PostDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPost(string slug)
    {
        var post = await _postService.GetPostBySlugAsync(slug);
        if (post == null) return NotFound();
        return Ok(post);
    }

    /// <summary>
    /// Create a new post
    /// </summary>
    [HttpPost]
    [Authorize]
    [ProducesResponseType(typeof(PostDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> CreatePost([FromBody] CreatePostDto createPostDto)
    {
        var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var post = await _postService.CreatePostAsync(createPostDto, userId);
        return CreatedAtAction(nameof(GetPost), new { slug = post.Slug }, post);
    }

    /// <summary>
    /// Update an existing post
    /// </summary>
    [HttpPut("{id}")]
    [Authorize]
    [ProducesResponseType(typeof(PostDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdatePost(Guid id, [FromBody] UpdatePostDto updatePostDto)
    {
        try
        {
            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var post = await _postService.UpdatePostAsync(id, updatePostDto, userId);
            return Ok(post);
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>
    /// Delete a post
    /// </summary>
    [HttpDelete("{id}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeletePost(Guid id)
    {
        var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var result = await _postService.DeletePostAsync(id, userId);
        if (!result) return NotFound();
        return NoContent();
    }

    /// <summary>
    /// Publish a post
    /// </summary>
    [HttpPatch("{id}/publish")]
    [Authorize]
    public async Task<IActionResult> PublishPost(Guid id)
    {
        var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var post = await _postService.PublishPostAsync(id, userId);
        return Ok(post);
    }

    /// <summary>
    /// Unpublish a post (revert to draft)
    /// </summary>
    [HttpPatch("{id}/unpublish")]
    [Authorize]
    public async Task<IActionResult> UnpublishPost(Guid id)
    {
        var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var post = await _postService.UnpublishPostAsync(id, userId);
        return Ok(post);
    }
}
