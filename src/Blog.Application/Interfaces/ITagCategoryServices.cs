using Blog.Application.DTOs;

namespace Blog.Application.Interfaces;

public interface ITagService
{
    Task<List<TagDto>> GetAllTagsAsync();
    Task<TagDto> CreateTagAsync(CreateTagDto createTagDto);
    Task<bool> DeleteTagAsync(Guid id);
}

public interface ICategoryService
{
    Task<List<CategoryDto>> GetAllCategoriesAsync();
    Task<CategoryDto> CreateCategoryAsync(CreateCategoryDto createCategoryDto);
    Task<bool> DeleteCategoryAsync(Guid id);
}
