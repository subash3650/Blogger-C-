using Blog.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Blog.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MediaController : ControllerBase
{
    private readonly IFileService _fileService;
    private readonly IConfiguration _configuration;

    public MediaController(IFileService fileService, IConfiguration configuration)
    {
        _fileService = fileService;
        _configuration = configuration;
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Upload(IFormFile file)
    {
        try
        {
            var allowedExtensions = _configuration.GetSection("FileUpload:AllowedExtensions").Get<string[]>() ?? new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
            var maxFileSize = _configuration.GetValue<long>("FileUpload:MaxFileSizeBytes", 5242880);

            var fileUrl = await _fileService.SaveFileAsync(file, allowedExtensions, maxFileSize);
            return Ok(new { url = fileUrl });
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
