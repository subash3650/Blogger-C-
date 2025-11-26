using Microsoft.AspNetCore.Http;

namespace Blog.Application.Interfaces;

public interface IFileService
{
    Task<string> SaveFileAsync(IFormFile file, string[] allowedExtensions, long maxFileSize);
    void DeleteFile(string filePath);
}
