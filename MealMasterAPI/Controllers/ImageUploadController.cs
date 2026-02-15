using Microsoft.AspNetCore.Mvc;

namespace MealMasterAPI.Controllers
{
    [ApiController]
    [Route("api/uploads")]
    public class ImageUploadController : ControllerBase
    {
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<ImageUploadController> _logger;

        public ImageUploadController(IWebHostEnvironment environment, ILogger<ImageUploadController> logger)
        {
            _environment = environment;
            _logger = logger;
        }

        [HttpPost]
        public async Task<IActionResult> UploadImage(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                _logger.LogError("Upload failed: File is empty");
                return BadRequest("File is empty");
            }

            try
            {
                _logger.LogInformation($"Processing upload for file: {file.FileName}");
                
                string uploadDir = Path.Combine(_environment.ContentRootPath, "uploads");
                if (!Directory.Exists(uploadDir))
                {
                    Directory.CreateDirectory(uploadDir);
                    _logger.LogInformation($"Created directory: {uploadDir}");
                }

                string fileName = Guid.NewGuid().ToString() + "_" + file.FileName;
                string filePath = Path.Combine(uploadDir, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                string fileUrl = "/uploads/" + fileName;
                _logger.LogInformation($"File saved successfully to: {filePath}");
                return Ok(new { url = fileUrl });
            }
            catch (IOException ex)
            {
                _logger.LogError(ex, "Upload error");
                return StatusCode(500, $"Could not upload file: {ex.Message}");
            }
        }
    }
}
