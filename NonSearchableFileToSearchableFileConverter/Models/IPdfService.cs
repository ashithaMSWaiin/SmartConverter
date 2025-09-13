namespace NonSearchableFileToSearchableFileConverter.Models
{
    public interface IPdfService
    {
        Task<bool> ConvertPdfToSearchableAsync(string inputPdfPath, string outputPdfPath);
        Task<bool> HasSearchableTextAsync(string pdfPath);
    }
}
