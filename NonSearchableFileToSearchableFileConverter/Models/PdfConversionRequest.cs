using System.ComponentModel.DataAnnotations;

namespace NonSearchableFileToSearchableFileConverter.Models
{
    public class PdfConversionRequest
    {
        [Required]
        public string FilePath { get; set; }
    }
}
