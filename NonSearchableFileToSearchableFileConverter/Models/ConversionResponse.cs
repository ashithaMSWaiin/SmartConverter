using System.Collections.Generic;

namespace NonSearchableFileToSearchableFileConverter.Models
{
    public class ConversionResponse
    {
        public bool Success { get; set; } = false;
        public string Message { get; set; }
        public int ConvertedFilesCount { get; set; } = 0;
        public List<string> Errors { get; set; } = new List<string>();
        public string OutputPath { get; set; }
    }
}
