using Microsoft.AspNetCore.Mvc;
using File_Upload_API.Services;

namespace File_Upload_API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class FilesController : ControllerBase
    {
        private readonly BlobStorageService _blobStorageService;
        private readonly QueueStorageService _queueStorageService;

        public FilesController(
            BlobStorageService blobStorageService,
            QueueStorageService queueStorageService)
        {
            _blobStorageService = blobStorageService;
            _queueStorageService = queueStorageService;
        }

        [HttpPost("upload")]
        [RequestSizeLimit(100 * 1024 * 1024)]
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

            var blobName = Path.GetFileName(new Uri(blobUrl).AbsolutePath);

            var message = new
            {
                BlobName = blobName,
                ContainerName = "documents",
                ContentType = file.ContentType,
                Size = file.Length
            };

            await _queueStorageService.SendMessageAsync(
                message,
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