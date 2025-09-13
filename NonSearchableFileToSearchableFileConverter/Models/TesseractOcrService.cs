using iText.IO.Font.Constants;
using iText.IO.Image;
using iText.Kernel.Font;
using iText.Kernel.Geom;
using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas;
using iText.Layout;
using iText.Layout.Element;
using Tesseract;

namespace NonSearchableFileToSearchableFileConverter.Models
{
    public class TesseractOcrService : IOcrService
    {
        private readonly ILogger<TesseractOcrService> _logger;
        private readonly string _tessDataPath;

        public TesseractOcrService(ILogger<TesseractOcrService> logger, IConfiguration configuration)
        {
            _logger = logger;
            _tessDataPath = configuration["FileConversion:TesseractDataPath"] ?? "./tessdata";
        }

        public async Task<bool> ConvertImageToSearchablePdfAsync(string imagePath, string outputPdfPath)
        {
            try
            {
                _logger.LogInformation($"Converting image to searchable PDF: {imagePath}");

                // Extract text using OCR
                var ocrResult = await ExtractTextWithCoordinatesAsync(imagePath);

                if (string.IsNullOrEmpty(ocrResult.Text))
                {
                    _logger.LogWarning($"No text extracted from image: {imagePath}");
                    // Still create PDF with just the image
                    return await CreatePdfWithImageOnly(imagePath, outputPdfPath);
                }

                // Create searchable PDF with image and invisible text overlay
                return await CreateSearchablePdf(imagePath, outputPdfPath, ocrResult);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error in OCR conversion: {imagePath}");
                return false;
            }
        }

        public async Task<string> ExtractTextFromImageAsync(string imagePath)
        {
            try
            {
                var result = await ExtractTextWithCoordinatesAsync(imagePath);
                return result.Text;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error extracting text from image: {imagePath}");
                return string.Empty;
            }
        }

        /// <summary>
        /// Extracts text with coordinate information for precise PDF overlay
        /// </summary>
        private async Task<OcrResult> ExtractTextWithCoordinatesAsync(string imagePath)
        {
            return await Task.Run(() =>
            {
                try
                {
                    using var engine = new TesseractEngine(_tessDataPath, "eng", EngineMode.Default);

                    // Configure OCR settings for better accuracy
                    engine.SetVariable("tessedit_char_whitelist",
                        "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz.,!?@#$%^&*()-_=+[]{}|;:'\",.<>/? ");

                    using var img = Pix.LoadFromFile(imagePath);
                    using var page = engine.Process(img);

                    var text = page.GetText();
                    var confidence = page.GetMeanConfidence();

                    _logger.LogInformation($"OCR confidence: {confidence:F2} for {imagePath}");

                    // Get word-level information for precise positioning
                    var words = new List<WordInfo>();
                    using (var iterator = page.GetIterator())
                    {
                        iterator.Begin();
                        do
                        {
                            if (iterator.TryGetBoundingBox(PageIteratorLevel.Word, out var bounds))
                            {
                                var word = iterator.GetText(PageIteratorLevel.Word);
                                if (!string.IsNullOrWhiteSpace(word))
                                {
                                    words.Add(new WordInfo
                                    {
                                        Text = word.Trim(),
                                        Left = bounds.X1,
                                        Top = bounds.Y1,
                                        Width = bounds.X2 - bounds.X1,
                                        Height = bounds.Y2 - bounds.Y1
                                    });
                                }
                            }
                        } while (iterator.Next(PageIteratorLevel.Word));
                    }

                    return new OcrResult
                    {
                        Text = text,
                        Confidence = confidence,
                        Words = words,
                        ImageWidth = img.Width,
                        ImageHeight = img.Height
                    };
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error in Tesseract OCR processing: {imagePath}");
                    return new OcrResult { Text = string.Empty, Words = new List<WordInfo>() };
                }
            });
        }
        /// <summary>
        /// Creates a searchable PDF with invisible text overlay (search + highlight works)
        /// </summary>
        private async Task<bool> CreateSearchablePdf(string imagePath, string outputPdfPath, OcrResult ocrResult)
        {
            return await Task.Run(() =>
            {
                try
                {
                    using var writer = new PdfWriter(outputPdfPath);
                    using var pdf = new PdfDocument(writer);

                    // Match page size to image
                    var imageData = ImageDataFactory.Create(imagePath);
                    var pageSize = new PageSize(imageData.GetWidth(), imageData.GetHeight());
                    var page = pdf.AddNewPage(pageSize);

                    var canvas = new PdfCanvas(page);
                    var docCanvas = new Document(pdf); // used only for adding the background image

                    // Add image as background
                    var image = new iText.Layout.Element.Image(imageData)
                        .ScaleToFit(pageSize.GetWidth(), pageSize.GetHeight())
                        .SetFixedPosition(0, 0);
                    docCanvas.Add(image);

                    // Prepare font for OCR text
                    PdfFont font = PdfFontFactory.CreateFont(StandardFonts.HELVETICA);

                    // Overlay invisible text for searchability
                    foreach (var word in ocrResult.Words)
                    {
                        if (string.IsNullOrWhiteSpace(word.Text))
                            continue;

                        // Flip Y axis to PDF coordinates
                        float x = word.Left;
                        float y = pageSize.GetHeight() - word.Top - word.Height;
                        float fontSize = Math.Max(word.Height * 0.8f, 1);

                        canvas.BeginText()
                              .SetFontAndSize(font, fontSize)
                              .SetTextRenderingMode(PdfCanvasConstants.TextRenderingMode.INVISIBLE) // Invisible but selectable
                              .MoveText(x, y)
                              .ShowText(word.Text)
                              .EndText();
                    }

                    docCanvas.Close();
                    _logger.LogInformation($"Created searchable PDF: {outputPdfPath}");
                    return true;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error creating searchable PDF: {outputPdfPath}");
                    return false;
                }
            });
        }

        ///// <summary>
        ///// Creates a searchable PDF with invisible text overlay
        ///// </summary>
        //private async Task<bool> CreateSearchablePdf(string imagePath, string outputPdfPath, OcrResult ocrResult)
        //{
        //    return await Task.Run(() =>
        //    {
        //        try
        //        {
        //            using var writer = new PdfWriter(outputPdfPath);
        //            using var pdf = new PdfDocument(writer);
        //            using var document = new Document(pdf);

        //            // Load and add the image
        //            var imageData = ImageDataFactory.Create(imagePath);
        //            var image = new iText.Layout.Element.Image(imageData);

        //            // Set page size to match image
        //            var pageSize = new PageSize(imageData.GetWidth(), imageData.GetHeight());
        //            pdf.SetDefaultPageSize(pageSize);

        //            // Add image to fill the entire page
        //            image.SetFixedPosition(0, 0);
        //            image.ScaleToFit(pageSize.GetWidth(), pageSize.GetHeight());
        //            document.Add(image);

        //            // Add invisible text overlay for searchability
        //            foreach (var word in ocrResult.Words)
        //            {
        //                if (!string.IsNullOrWhiteSpace(word.Text))
        //                {
        //                    // Calculate position and size relative to PDF coordinates
        //                    float x = word.Left;
        //                    float y = pageSize.GetHeight() - word.Top - word.Height; // PDF coordinate system is bottom-up
        //                    float fontSize = Math.Max(word.Height * 0.8f, 1); // Estimate font size

        //                    var textElement = new Text(word.Text)
        //                        .SetFontSize(fontSize)
        //                        .SetOpacity(0f); // Make text invisible

        //                    var paragraph = new Paragraph()
        //                        .Add(textElement)
        //                        .SetFixedPosition(x, y, word.Width)
        //                        .SetMargin(0)
        //                        .SetMultipliedLeading(1);

        //                    document.Add(paragraph);
        //                }
        //            }

        //            _logger.LogInformation($"Created searchable PDF: {outputPdfPath}");
        //            return true;
        //        }
        //        catch (Exception ex)
        //        {
        //            _logger.LogError(ex, $"Error creating searchable PDF: {outputPdfPath}");
        //            return false;
        //        }
        //    });
        //}

        /// <summary>
        /// Creates a PDF with just the image (fallback when no text is found)
        /// </summary>
        private async Task<bool> CreatePdfWithImageOnly(string imagePath, string outputPdfPath)
        {
            return await Task.Run(() =>
            {
                try
                {
                    using var writer = new PdfWriter(outputPdfPath);
                    using var pdf = new PdfDocument(writer);
                    using var document = new Document(pdf);

                    var imageData = ImageDataFactory.Create(imagePath);
                    var image = new iText.Layout.Element.Image(imageData);

                    var pageSize = new PageSize(imageData.GetWidth(), imageData.GetHeight());
                    pdf.SetDefaultPageSize(pageSize);

                    image.SetFixedPosition(0, 0);
                    image.ScaleToFit(pageSize.GetWidth(), pageSize.GetHeight());
                    document.Add(image);

                    _logger.LogInformation($"Created PDF with image only: {outputPdfPath}");
                    return true;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error creating image-only PDF: {outputPdfPath}");
                    return false;
                }
            });
        }
        public class OcrResult
        {
            public string Text { get; set; } = string.Empty;
            public float Confidence { get; set; }
            public List<WordInfo> Words { get; set; } = new List<WordInfo>();
            public int ImageWidth { get; set; }
            public int ImageHeight { get; set; }
        }

        public class WordInfo
        {
            public string Text { get; set; } = string.Empty;
            public int Left { get; set; }
            public int Top { get; set; }
            public int Width { get; set; }
            public int Height { get; set; }
        }
    }
   }