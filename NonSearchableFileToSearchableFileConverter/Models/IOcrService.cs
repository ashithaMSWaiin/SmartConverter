namespace NonSearchableFileToSearchableFileConverter.Models
{
    public interface IOcrService
    {
        Task<bool> ConvertImageToSearchablePdfAsync(string imagePath, string outputPdfPath);
        Task<string> ExtractTextFromImageAsync(string imagePath);
    }
}
