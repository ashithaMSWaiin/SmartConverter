using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NonSearchableFileToSearchableFileConverter.Models;

namespace NonSearchableFileToSearchableFileConverter.Controllers
{
    
    [ApiController]
    [Route("api/[controller]")]
    public class FileConversionController : ControllerBase
    {
        private readonly IFileConversionService _fileConversionService;
        private readonly ILogger<FileConversionController> _logger;

        public FileConversionController(IFileConversionService fileConversionService,
                                      ILogger<FileConversionController> logger)
        {
            _fileConversionService = fileConversionService;
            _logger = logger;
        }
        private bool IsValidFolderPath(List<string> folderPaths)
        {
            foreach (var folderPath in folderPaths)
            {
                return !string.IsNullOrWhiteSpace(folderPath) && Directory.Exists(folderPath);

            }
            return false;
        }   
        /// <summary>
        /// Converts all non-text-searchable files in the specified folder
        /// </summary>
        /// <param name="request">Conversion request containing folder path</param>
        /// <returns>Conversion result with count and status</returns>
        [HttpPost("convert")]
        public async Task<IActionResult> ConvertFiles([FromBody] ConversionRequest request)
        {
            try
            {
                _logger.LogInformation($"Starting conversion for folder: {request.FolderPaths}");

                // Validate folder path
                if (request.FolderPaths.Count == 0

                    || !IsValidFolderPath(request.FolderPaths))
                {
                    return BadRequest(new ConversionResult
                    {
                        Success = false,
                        Message = "Invalid folder path",
                        ConvertedFilesCount = 0
                    });
                }

                var result = await _fileConversionService.ConvertFilesInFolderAsync(request.FolderPaths);

                _logger.LogInformation($"Conversion completed. Files converted: {result.ConvertedFilesCount}");

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred during file conversion");
                return StatusCode(500, new ConversionResult
                {
                    Success = false,
                    Message = $"Internal server error: {ex.Message}",
                    ConvertedFilesCount = 0
                });
            }
        }

        /// <summary>
        /// Validates if the provided folder path exists and is accessible
        /// </summary>
        /// <param name="request">Folder validation request</param>
        /// <returns>Validation result</returns>
        [HttpPost("validate-folder")]
        public IActionResult ValidateFolder([FromBody] FolderValidationRequest request)
        {
            try
            {
                var exists = Directory.Exists(request.FolderPath);
                var accessible = exists && Directory.EnumerateFiles(request.FolderPath).Any();

                return Ok(new FolderValidationResult
                {
                    Exists = exists,
                    Accessible = accessible,
                    Message = exists ? (accessible ? "Folder is valid" : "Folder exists but may be empty") : "Folder does not exist"
                });
            }
            catch (UnauthorizedAccessException)
            {
                return Ok(new FolderValidationResult
                {
                    Exists = true,
                    Accessible = false,
                    Message = "Access denied to folder"
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new FolderValidationResult
                {
                    Exists = false,
                    Accessible = false,
                    Message = ex.Message
                });
            }
        }
    }
}
