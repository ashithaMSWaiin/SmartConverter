namespace NonSearchableFileToSearchableFileConverter.Models
{

        /// <summary>
        /// Result model for conversion operation
        /// </summary>
        public class ConversionResult
        {
            public bool Success { get; set; }
            public string Message { get; set; } = string.Empty;
            public int ConvertedFilesCount { get; set; }
            public List<string> ProcessedFiles { get; set; } = new List<string>();
            public List<string> FailedFiles { get; set; } = new List<string>();
        }

        /// <summary>
        /// Request model for folder validation
        /// </summary>
        public class FolderValidationRequest
        {
            public string FolderPath { get; set; } = string.Empty;
        }

        /// <summary>
        /// Result model for folder validation
        /// </summary>
        public class FolderValidationResult
        {
            public bool Exists { get; set; }
            public bool Accessible { get; set; }
            public string Message { get; set; } = string.Empty;
        }
    }