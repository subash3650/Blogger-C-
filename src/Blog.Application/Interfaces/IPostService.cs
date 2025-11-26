using Blog.Application.Common;
using Blog.Application.DTOs.Posts;
using Blog.Domain.Enums;

namespace Blog.Application.Interfaces;

public interface IPostService
{
    Task<PagedResult<PostListDto>> GetPostsAsync(int page, int pageSize, string? tag, string? category, string? author, string? search, PostStatus? status = PostStatus.Published);
    Task<PostDto?> GetPostBySlugAsync(string slug);
    Task<PostDto?> GetPostByIdAsync(Guid id);
    Task<PostDto> CreatePostAsync(CreatePostDto createPostDto, Guid authorId);
    Task<PostDto> UpdatePostAsync(Guid id, UpdatePostDto updatePostDto, Guid userId);
    Task<bool> DeletePostAsync(Guid id, Guid userId);
    Task<PostDto> PublishPostAsync(Guid id, Guid userId);
    Task<PostDto> UnpublishPostAsync(Guid id, Guid userId);
}
