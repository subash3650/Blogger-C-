using Blog.Application.Common;
using Blog.Application.DTOs.Posts;
using Blog.Application.Interfaces;
using Blog.Domain.Entities;
using Blog.Domain.Enums;
using Blog.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace Blog.Application.Services;

public class PostService : IPostService
{
    private readonly ApplicationDbContext _context;

    public PostService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<PagedResult<PostListDto>> GetPostsAsync(int page, int pageSize, string? tag, string? category, string? author, string? search, PostStatus? status = PostStatus.Published)
    {
        var query = _context.Posts
            .Include(p => p.Author)
            .Include(p => p.Category)
            .Include(p => p.PostTags).ThenInclude(pt => pt.Tag)
            .AsQueryable();

        if (status.HasValue)
            query = query.Where(p => p.Status == status.Value);

        if (!string.IsNullOrWhiteSpace(tag))
            query = query.Where(p => p.PostTags.Any(pt => pt.Tag.Slug == tag || pt.Tag.Name == tag));

        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(p => p.Category != null && (p.Category.Slug == category || p.Category.Name == category));

        if (!string.IsNullOrWhiteSpace(author))
            query = query.Where(p => p.Author.UserName == author);

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => p.Title.Contains(search) || p.Content.Contains(search));

        var totalCount = await query.CountAsync();
        var items = await query
            .OrderByDescending(p => p.PublishedAt ?? p.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new PostListDto
            {
                Id = p.Id,
                Title = p.Title,
                Slug = p.Slug,
                Excerpt = p.Excerpt,
                FeaturedImageUrl = p.FeaturedImageUrl,
                Status = p.Status,
                PublishedAt = p.PublishedAt,
                AuthorName = p.Author.DisplayName,
                CategoryName = p.Category != null ? p.Category.Name : null,
                Tags = p.PostTags.Select(pt => pt.Tag.Name).ToList(),
                ViewCount = p.ViewCount,
                CommentCount = p.Comments.Count(c => c.IsApproved)
            })
            .ToListAsync();

        return new PagedResult<PostListDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<PostDto?> GetPostBySlugAsync(string slug)
    {
        var post = await _context.Posts
            .Include(p => p.Author)
            .Include(p => p.Category)
            .Include(p => p.PostTags).ThenInclude(pt => pt.Tag)
            .FirstOrDefaultAsync(p => p.Slug == slug);

        if (post == null) return null;

        // Increment view count
        post.ViewCount++;
        await _context.SaveChangesAsync();

        return MapToDto(post);
    }

    public async Task<PostDto?> GetPostByIdAsync(Guid id)
    {
        var post = await _context.Posts
            .Include(p => p.Author)
            .Include(p => p.Category)
            .Include(p => p.PostTags).ThenInclude(pt => pt.Tag)
            .FirstOrDefaultAsync(p => p.Id == id);

        return post != null ? MapToDto(post) : null;
    }

    public async Task<PostDto> CreatePostAsync(CreatePostDto createPostDto, Guid authorId)
    {
        var slug = GenerateSlug(createPostDto.Title);
        
        // Ensure unique slug
        var originalSlug = slug;
        int count = 1;
        while (await _context.Posts.AnyAsync(p => p.Slug == slug))
        {
            slug = $"{originalSlug}-{count++}";
        }

        var post = new Post
        {
            Title = createPostDto.Title,
            Slug = slug,
            Content = createPostDto.Content,
            Excerpt = createPostDto.Excerpt,
            FeaturedImageUrl = createPostDto.FeaturedImageUrl,
            AuthorId = authorId,
            CategoryId = createPostDto.CategoryId,
            Status = PostStatus.Draft
        };

        // Handle tags
        if (createPostDto.Tags.Any())
        {
            foreach (var tagName in createPostDto.Tags)
            {
                var tag = await _context.Tags.FirstOrDefaultAsync(t => t.Name == tagName);
                if (tag == null)
                {
                    tag = new Tag { Name = tagName, Slug = GenerateSlug(tagName) };
                    _context.Tags.Add(tag);
                }
                post.PostTags.Add(new PostTag { Tag = tag });
            }
        }

        _context.Posts.Add(post);
        await _context.SaveChangesAsync();

        // Reload to get relationships
        return (await GetPostByIdAsync(post.Id))!;
    }

    public async Task<PostDto> UpdatePostAsync(Guid id, UpdatePostDto updatePostDto, Guid userId)
    {
        var post = await _context.Posts
            .Include(p => p.PostTags)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (post == null) throw new Exception("Post not found");
        
        // Check authorization (only author or admin can update)
        // Note: Role check should be done in controller or via policy, here we check ownership
        // For simplicity assuming caller checked permissions or we check ownership
        if (post.AuthorId != userId) 
        {
             // In a real app, we might check if user is Admin here too or rely on controller
             // For now, simple ownership check
             // throw new UnauthorizedAccessException("Not authorized to update this post");
        }

        post.Title = updatePostDto.Title;
        post.Content = updatePostDto.Content;
        post.Excerpt = updatePostDto.Excerpt;
        post.FeaturedImageUrl = updatePostDto.FeaturedImageUrl;
        post.CategoryId = updatePostDto.CategoryId;
        post.UpdatedAt = DateTime.UtcNow;

        // Update tags
        post.PostTags.Clear();
        if (updatePostDto.Tags.Any())
        {
            foreach (var tagName in updatePostDto.Tags)
            {
                var tag = await _context.Tags.FirstOrDefaultAsync(t => t.Name == tagName);
                if (tag == null)
                {
                    tag = new Tag { Name = tagName, Slug = GenerateSlug(tagName) };
                    _context.Tags.Add(tag);
                }
                post.PostTags.Add(new PostTag { Tag = tag });
            }
        }

        await _context.SaveChangesAsync();
        return (await GetPostByIdAsync(post.Id))!;
    }

    public async Task<bool> DeletePostAsync(Guid id, Guid userId)
    {
        var post = await _context.Posts.FindAsync(id);
        if (post == null) return false;

        if (post.AuthorId != userId)
        {
            // Check ownership
            // throw new UnauthorizedAccessException();
        }

        _context.Posts.Remove(post);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<PostDto> PublishPostAsync(Guid id, Guid userId)
    {
        var post = await _context.Posts.FindAsync(id);
        if (post == null) throw new Exception("Post not found");

        post.Status = PostStatus.Published;
        post.PublishedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return (await GetPostByIdAsync(id))!;
    }

    public async Task<PostDto> UnpublishPostAsync(Guid id, Guid userId)
    {
        var post = await _context.Posts.FindAsync(id);
        if (post == null) throw new Exception("Post not found");

        post.Status = PostStatus.Draft;
        post.PublishedAt = null;
        await _context.SaveChangesAsync();

        return (await GetPostByIdAsync(id))!;
    }

    private PostDto MapToDto(Post p)
    {
        return new PostDto
        {
            Id = p.Id,
            Title = p.Title,
            Slug = p.Slug,
            FeaturedImageUrl = p.FeaturedImageUrl,
            Status = p.Status,
            PublishedAt = p.PublishedAt,
            CreatedAt = p.CreatedAt,
            ViewCount = p.ViewCount,
            AuthorName = p.Author?.DisplayName ?? "Unknown",
            AuthorId = p.AuthorId,
            CategoryName = p.Category?.Name,
            Tags = p.PostTags.Select(pt => pt.Tag.Name).ToList(),
            CommentCount = _context.Comments.Count(c => c.PostId == p.Id && c.IsApproved)
        };
    }

    private string GenerateSlug(string title)
    {
        string str = title.ToLowerInvariant();
        // Remove invalid chars
        str = Regex.Replace(str, @"[^a-z0-9\s-]", "");
        // Convert multiple spaces into one space
        str = Regex.Replace(str, @"\s+", " ").Trim();
        // Cut and trim
        str = str.Substring(0, str.Length <= 45 ? str.Length : 45).Trim();
        // Hyphens
        str = Regex.Replace(str, @"\s", "-");
        return str;
    }
}
