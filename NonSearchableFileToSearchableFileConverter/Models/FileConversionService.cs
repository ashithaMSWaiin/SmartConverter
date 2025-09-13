using Microsoft.AspNetCore.Cors.Infrastructure;

namespace NonSearchableFileToSearchableFileConverter.Models
{
    public class FileConversionService : IFileConversionService
    {
        private readonly IOcrService _ocrService;
        private readonly IPdfService _pdfService;
        private readonly ILogger<FileConversionService> _logger;

        // Supported file extensions for conversion
        private readonly string[] _supportedExtensions = { ".pdf", ".jpg", ".jpeg", ".png", ".bmp", ".tiff", ".doc", ".docx" };

        public FileConversionService(IOcrService ocrService, IPdfService pdfService, ILogger<FileConversionService> logger)
        {
            _ocrService = ocrService;
            _pdfService = pdfService;
            _logger = logger;
        }

        public async Task<ConversionResult> ConvertFilesInFolderAsync(List<string> folderPaths)
        {
            var result = new ConversionResult();
            var processedFiles = new List<string>();
            var failedFiles = new List<string>();

            try
            {
                foreach (var folderPath in folderPaths)
                {
                    if (string.IsNullOrWhiteSpace(folderPath) || !Directory.Exists(folderPath))
                    {
                        _logger.LogWarning($"Skipping invalid folder path: {folderPath}");
                        continue;
                    }

                    // Create output folder for text-searchable files
                    var outputFolder = Path.Combine(folderPath, "Text-searchable files");
                    if (!Directory.Exists(outputFolder))
                    {
                        Directory.CreateDirectory(outputFolder);
                        _logger.LogInformation($"Created output folder: {outputFolder}");
                    }

                    // Get all files with supported extensions
                    var filesToProcess = Directory.GetFiles(folderPath)
                        .Where(file => _supportedExtensions.Contains(Path.GetExtension(file).ToLower()))
                        .ToList();

                    _logger.LogInformation($"Found {filesToProcess.Count} files to process in {folderPath}");

                    // Process files sequentially
                    foreach (var filePath in filesToProcess)
                    {
                        try
                        {
                            _logger.LogInformation($"Processing file: {Path.GetFileName(filePath)}");

                            var success = await ProcessSingleFileAsync(filePath, outputFolder);

                            if (success)
                            {
                                processedFiles.Add(Path.GetFileName(filePath));
                                _logger.LogInformation($"Successfully processed: {Path.GetFileName(filePath)}");
                            }
                            else
                            {
                                failedFiles.Add(Path.GetFileName(filePath));
                                _logger.LogWarning($"Failed to process: {Path.GetFileName(filePath)}");
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, $"Error processing file: {filePath}");
                            failedFiles.Add(Path.GetFileName(filePath));
                        }
                    }
                }

                result.Success = true;
                result.ConvertedFilesCount = processedFiles.Count;
                result.ProcessedFiles = processedFiles;
                result.FailedFiles = failedFiles;
                result.Message = $"Conversion completed successfully. {processedFiles.Count} files converted.";

                if (failedFiles.Count > 0)
                {
                    result.Message += $" {failedFiles.Count} files failed to convert.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in ConvertFilesInFolderAsync");
                result.Success = false;
                result.Message = $"Error during conversion: {ex.Message}";
            }

            return result;
        }

        /// <summary>
        /// Processes a single file based on its type
        /// </summary>
        private async Task<bool> ProcessSingleFileAsync(string inputFilePath, string outputFolder)
        {
            var extension = Path.GetExtension(inputFilePath).ToLower();
            var fileName = Path.GetFileNameWithoutExtension(inputFilePath);
            var outputFilePath = Path.Combine(outputFolder, $"{fileName}_searchable.pdf");

            switch (extension)
            {
                case ".pdf":
                    // Check if PDF already has text, if not, apply OCR
                    return await _pdfService.ConvertPdfToSearchableAsync(inputFilePath, outputFilePath);

                case ".jpg":
                case ".jpeg":
                case ".png":
                case ".bmp":
                case ".tiff":
                    // Convert image to searchable PDF using OCR
                    return await _ocrService.ConvertImageToSearchablePdfAsync(inputFilePath, outputFilePath);

                case ".doc":
                case ".docx":
                    // Convert Word document to searchable PDF
                    return await ConvertWordToPdfAsync(inputFilePath, outputFilePath);

                default:
                    return false;
            }
        }

        /// <summary>
        /// Converts Word document to PDF (simplified - in real implementation use libraries like Aspose or Office Interop)
        /// </summary>
        private async Task<bool> ConvertWordToPdfAsync(string inputPath, string outputPath)
        {
            try
            {
                // This is a placeholder - implement using libraries like:
                // - Aspose.Words
                // - Microsoft.Office.Interop.Word
                // - GroupDocs.Conversion

                _logger.LogWarning("Word to PDF conversion not implemented - placeholder method");
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error converting Word document: {inputPath}");
                return false;
            }
        }
    }
}
