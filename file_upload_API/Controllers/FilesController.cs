using Microsoft.AspNetCore.Mvc;
using File_Upload_API.Services;

namespace File_Upload_API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class FilesController : ControllerBase
    {
        private readonly BlobStorageService _blobStorageService;

        public FilesController(BlobStorageService blobStorageService)
        {
            _blobStorageService = blobStorageService;
        }

        [HttpPost("upload")]
        [RequestSizeLimit(100 * 1024 * 1024)] // 100 MB
        public async Task<IActionResult> Upload(
            IFormFile file,
            CancellationToken cancellationToken)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest(new
                {
                    message = "Please provide a file."
                });
            }

            var blobUrl = await _blobStorageService.UploadAsync(
                file,
                cancellationToken);

            return Ok(new
            {
                message = "File uploaded successfully.",
                fileName = file.FileName,
                contentType = file.ContentType,
                size = file.Length,
                url = blobUrl
            });
        }
    }
}