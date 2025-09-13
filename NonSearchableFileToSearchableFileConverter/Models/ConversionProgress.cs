using System.Collections.Generic;

namespace NonSearchableFileToSearchableFileConverter.Models
{
    public class ConversionProgress
    {
        public int TotalFiles { get; set; }
        public int ProcessedFiles { get; set; }
        public string CurrentFile { get; set; } = string.Empty;
        public bool IsCompleted { get; set; }
        public List<string> Errors { get; set; } = new();
    }
}
