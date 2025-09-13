using static NonSearchableFileToSearchableFileConverter.Models.ConversionService;

namespace NonSearchableFileToSearchableFileConverter.Models
{
    public interface IConversionService
    {
        Task<ConversionResponse> ConvertFilesAsync(string filePath, int count = 0);
    }
}
