namespace NonSearchableFileToSearchableFileConverter.Models
{
    public interface IFileConversionService
    {
        Task<ConversionResult> ConvertFilesInFolderAsync(List<string> folderPaths);
    }
}
