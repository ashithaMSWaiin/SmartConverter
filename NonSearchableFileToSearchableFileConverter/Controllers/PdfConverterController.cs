using Microsoft.AspNetCore.Mvc;
using NonSearchableFileToSearchableFileConverter.Models;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
// The file name is PdfConverterController.cs, so the class should match for clarity and convention
namespace NonSearchableFileToSearchableFileConverter.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PdfConverterController : ControllerBase
    {
        private readonly IConversionService _conversionService;
        public PdfConverterController(IConversionService conversionService)
        {
            _conversionService = conversionService;
        }
        /// <summary>
        /// Convert non-text-searchable files in a folder to text-searchable PDFs
        /// </summary>
        /// <param name="request">Contains the folder path to process</param>
        /// <returns>Conversion result with success status and file count</returns>
        //[HttpPost("convert-files")]
        //public async Task<IActionResult> ConvertFiles([FromForm] IFormFile file)
        //{
        //    if (file == null || file.Length == 0)
        //        return BadRequest("No file uploaded.");

        //    var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "UploadedFiles");
        //    if (!Directory.Exists(uploadsFolder))
        //        Directory.CreateDirectory(uploadsFolder);

        //    var filePath = Path.Combine(uploadsFolder, file.FileName);
        //    using (var stream = new FileStream(filePath, FileMode.Create))
        //    {
        //        await file.CopyToAsync(stream);
        //    }

        //    var convertedfile = await _conversionService.ConvertFilesAsync(filePath);

        //    // Return the saved file path or any result you need
        //    return Ok(new { path = filePath, message = "File uploaded successfully." });
        //}

        [HttpPost("convert-files")]
        public async Task<IActionResult> ConvertFiles([FromForm] List<IFormFile> files)
        {
            if (files == null || !files.Any())
                return BadRequest("No files uploaded.");

            var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "UploadedFiles");
            if (!Directory.Exists(uploadsFolder))
                Directory.CreateDirectory(uploadsFolder);

            var results = new List<object>();
            int count = 0;
            foreach (var file in files)
            {
                try
                {
                    var filePath = Path.Combine(uploadsFolder, file.FileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await file.CopyToAsync(stream);
                    }

                    // Call your conversion service for each file
                    var convertedFile = await _conversionService.ConvertFilesAsync(filePath, count);

                    results.Add(new
                    {
                        fileName = file.FileName,
                        originalPath = filePath,
                        convertedResult = convertedFile,
                        message = "File uploaded and converted successfully."
                    });
                }
                catch (Exception ex)
                {
                    results.Add(new
                    {
                        fileName = file.FileName,
                        message = $"Error processing file: {ex.Message}"
                    });
                }
            }

            return Ok(results);
        }

        /// <summary>
        /// Validate if a folder path exists and is accessible
        /// </summary>
        /// <param name="folderPath">The folder path to validate</param>
        /// <returns>Validation result</returns>
        [HttpGet("validate-path")]
        public ActionResult<object> ValidatePath([FromQuery] string folderPath)
        {
            if (string.IsNullOrWhiteSpace(folderPath))
            {
                return BadRequest(new { valid = false, message = "Folder path is required." });
            }
            try
            {
                bool exists = Directory.Exists(folderPath);

                if (!exists)
                {
                    return Ok(new { valid = false, message = "Folder path does not exist." });
                }
                // Check if we have read access
                var files = Directory.GetFiles(folderPath);

                return Ok(new
                {
                    valid = true,
                    message = "Folder path is valid and accessible.",
                    fileCount = files.Length
                });
            }
            catch (UnauthorizedAccessException)
            {
                return Ok(new { valid = false, message = "Access denied to the specified folder." });
            }
            catch (Exception ex)
            {
                return Ok(new { valid = false, message = $"Error accessing folder: {ex.Message}" });
            }
        }
        /// <summary>
        /// Get supported file types for conversion
        /// </summary>
        /// <returns>List of supported file extensions</returns>
        [HttpGet("supported-types")]
        public ActionResult<object> GetSupportedTypes()
        {
            return Ok(new
            {
                imageTypes = new[] { ".jpg", ".jpeg", ".png", ".bmp", ".tiff", ".tif", ".gif" },
                documentTypes = new[] { ".pdf" },
                description = "Images will be converted to searchable PDFs using OCR. PDFs will be processed to ensure they are text-searchable."
            });
        }
    }
}