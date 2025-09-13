using iText.IO.Image;
using iText.Kernel.Geom;
using iText.Kernel.Pdf.Canvas.Parser.Listener;
using iText.Kernel.Pdf.Canvas.Parser;
using iText.Kernel.Pdf;
using iText.Layout.Element;
using System.Text;
using iText.Layout;
using iText.Forms.Xfdf;
using iText.IO.Font.Constants;
using iText.Kernel.Font;
using iText.Kernel.Pdf.Canvas;
using static NonSearchableFileToSearchableFileConverter.Models.TesseractOcrService;
using iText.Kernel.Colors;
using Tesseract;
using iText.Kernel.Pdf.Xobject;

namespace NonSearchableFileToSearchableFileConverter.Models
{
    public class PdfService : IPdfService
    {
        private readonly IOcrService _ocrService;
        private readonly ILogger<PdfService> _logger;

        public PdfService(IOcrService ocrService, ILogger<PdfService> logger)
        {
            _ocrService = ocrService;
            _logger = logger;
        }

        public async Task<bool> ConvertPdfToSearchableAsync(string inputPdfPath, string outputPdfPath)
        {
            try
            {
                _logger.LogInformation($"Processing PDF: {inputPdfPath}");

                // Check if PDF already has searchable text
                var hasText = await HasSearchableTextAsync(inputPdfPath);

                if (hasText)
                {
                    // Simply copy the file as it's already searchable
                    File.Copy(inputPdfPath, outputPdfPath, true);
                    _logger.LogInformation($"PDF already searchable, copied: {inputPdfPath}");
                    return true;
                }

                // Extract pages as images and apply OCR
                return await ConvertScannedPdfToSearchable(inputPdfPath, outputPdfPath);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error converting PDF: {inputPdfPath}");
                return false;
            }
        }

        public async Task<bool> HasSearchableTextAsync(string pdfPath)
        {
            return await Task.Run(() =>
            {
                try
                {
                    using var reader = new PdfReader(pdfPath);
                    using var document = new PdfDocument(reader);

                    var textBuilder = new StringBuilder();
                    var totalPages = document.GetNumberOfPages();

                    // Check first few pages for text content
                    var pagesToCheck = Math.Min(3, totalPages);

                    for (int pageNum = 1; pageNum <= pagesToCheck; pageNum++)
                    {
                        var page = document.GetPage(pageNum);
                        var strategy = new SimpleTextExtractionStrategy();
                        var pageText = PdfTextExtractor.GetTextFromPage(page, strategy);
                        textBuilder.Append(pageText);

                        // If we found substantial text, no need to check more pages
                        if (textBuilder.Length > 100)
                        {
                            break;
                        }
                    }

                    var extractedText = textBuilder.ToString().Trim();
                    var hasText = !string.IsNullOrWhiteSpace(extractedText) && extractedText.Length > 10;

                    _logger.LogInformation($"PDF text check - Has text: {hasText}, Text length: {extractedText.Length}, File: {pdfPath}");

                    return hasText;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error checking PDF text: {pdfPath}");
                    return false;
                }
            });
        }
        public class OcrWord
        {
            public string Text { get; set; }
            // Coordinates in image pixels, origin = top-left
            public int Left { get; set; }
            public int Top { get; set; }
            public int Width { get; set; }
            public int Height { get; set; }
        }
        public async Task<List<OcrWord>> ExtractWordsWithBoundingBoxesAsync(string imagePath)
        {
            return await Task.Run(() =>
            {
                var words = new List<OcrWord>();

                // ensure tessdata is present and lang is correct
                using var engine = new TesseractEngine(@"./tessdata", "eng", EngineMode.Default);
                using var img = Pix.LoadFromFile(imagePath);
                using var page = engine.Process(img);
                using var iter = page.GetIterator();

                iter.Begin();
                do
                {
                    var word = iter.GetText(PageIteratorLevel.Word);
                    if (string.IsNullOrWhiteSpace(word))
                        continue;

                    if (iter.TryGetBoundingBox(PageIteratorLevel.Word, out var rect))
                    {
                        words.Add(new OcrWord
                        {
                            Text = word.Trim(),
                            Left = rect.X1,
                            Top = rect.Y1,
                            Width = rect.Width,
                            Height = rect.Height
                        });
                    }
                } while (iter.Next(PageIteratorLevel.Word));

                return words;
            });
        }
        /// <summary>
        /// Converts a scanned (non-searchable) PDF to searchable by applying OCR to each page
        /// </summary>
        private async Task<bool> ConvertScannedPdfToSearchable(string inputPdfPath, string outputPdfPath)
        {
            try
            {
                _logger.LogInformation($"Converting scanned PDF to searchable: {inputPdfPath}");

                using var reader = new PdfReader(inputPdfPath);
                using var inputDocument = new PdfDocument(reader);

                using var writer = new PdfWriter(outputPdfPath);
                using var outputDocument = new PdfDocument(writer);
                using var document = new Document(outputDocument);

                var totalPages = inputDocument.GetNumberOfPages();
                _logger.LogInformation($"Processing {totalPages} pages");

                for (int pageNum = 1; pageNum <= totalPages; pageNum++)
                {
                    _logger.LogInformation($"Processing page {pageNum} of {totalPages}");

                    try
                    {
                        // Extract page as image
                        var pageImagePath = await ExtractPageAsImage(inputDocument, pageNum);

                        if (pageImagePath != null)
                        {
                            // Apply OCR to the page image
                            var ocrText = await _ocrService.ExtractTextFromImageAsync(pageImagePath);
                            var ocrWords = await ExtractWordsWithBoundingBoxesAsync(pageImagePath);
                            // Create new page with image and searchable text
                            //await AddSearchablePageToPdf(outputDocument, document, pageImagePath, ocrWords);
                             AddSearchablePageToPdf(outputDocument, pageImagePath, ocrWords);

                            // Clean up temporary image
                            File.Delete(pageImagePath);
                        }
                        else
                        {
                            // Fallback: copy original page if image extraction fails
                            var originalPage = inputDocument.GetPage(pageNum);
                            originalPage.CopyTo(outputDocument);
                        }
                    }
                    catch (Exception pageEx)
                    {
                        _logger.LogError(pageEx, $"Error processing page {pageNum}");
                        // Continue with next page
                    }
                }

                _logger.LogInformation($"Successfully created searchable PDF: {outputPdfPath}");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error converting scanned PDF: {inputPdfPath}");
                return false;
            }
        }

        /// <summary>
        /// Extracts a PDF page as an image file
        /// </summary>
        private async Task<string?> ExtractPageAsImage(PdfDocument document, int pageNum)
        {
            return await Task.Run(() =>
            {
                try
                {
                    // This is a simplified approach - for production, you might want to use
                    // a more robust PDF to image conversion library like PdfiumViewer

                    var tempImagePath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"page_{pageNum}_{Guid.NewGuid()}.png");

                   
                    var page = document.GetPage(pageNum);
                    var pageSize = page.GetPageSize();

                    // Try to extract existing images from the page first
                    var images = ExtractImagesFromPage(page);
                    if (images.Count > 0)
                    {
                        // Use the first/largest image found
                        var largestImage = images.OrderByDescending(img => img.Width * img.Height).First();
                        File.WriteAllBytes(tempImagePath, largestImage.ImageBytes);
                        return tempImagePath;
                    }

                    _logger.LogWarning($"Could not extract image from page {pageNum}");
                    return null;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error extracting page {pageNum} as image");
                    return null;
                }
            });
        }
        private List<ExtractedImage> ExtractImagesFromPage(PdfPage page)
        {
            var images = new List<ExtractedImage>();

            try
            {
                PdfDictionary resources = page.GetResources()?.GetPdfObject();
                if (resources == null) return images;

                PdfDictionary xObjects = resources.GetAsDictionary(PdfName.XObject);
                if (xObjects == null) return images;

                foreach (PdfName xObjectName in xObjects.KeySet())
                {
                    try
                    {
                        PdfStream xObjectStream = xObjects.GetAsStream(xObjectName);
                        if (xObjectStream == null) continue;

                        PdfName subtype = xObjectStream.GetAsName(PdfName.Subtype);

                        // ✅ Handle direct image XObjects
                        if (PdfName.Image.Equals(subtype))
                        {
                            var imgObject = new iText.Kernel.Pdf.Xobject.PdfImageXObject(xObjectStream);
                            // Get raw image bytes
                            byte[] decodedBytes = imgObject.GetImageBytes(true);
                            using (var ms = new MemoryStream(decodedBytes))
                            {
                                using (var sysImg = new Bitmap(ms))
                                {
                                    using (var outStream = new MemoryStream())
                                    {
                                        sysImg.Save(outStream, System.Drawing.Imaging.ImageFormat.Png);

                                        images.Add(new ExtractedImage
                                        {
                                            ImageBytes = outStream.ToArray(),
                                            Width = sysImg.Width,
                                            Height = sysImg.Height
                                        });
                                    }
                                }
                                //var sysImg = imgObject.GetBufferedImage();
                                // sysImg.Save(ms, System.Drawing.Imaging.ImageFormat.Png);

                                //images.Add(new ExtractedImage
                                //{
                                //    ImageBytes = ms.ToArray(),
                                //    Width = sysImg.Width,
                                //    Height = sysImg.Height
                                //});
                            }
                        }
                        // ✅ Handle nested Form XObjects (may contain images)
                        else if (PdfName.Form.Equals(subtype))
                        {
                            PdfDictionary formResources = xObjectStream.GetAsDictionary(PdfName.Resources);
                            if (formResources == null) continue;

                            PdfDictionary nestedXObjects = formResources.GetAsDictionary(PdfName.XObject);
                            if (nestedXObjects == null) continue;

                            foreach (PdfName nestedName in nestedXObjects.KeySet())
                            {
                                try
                                {
                                    PdfStream nestedStream = nestedXObjects.GetAsStream(nestedName);
                                    if (nestedStream == null) continue;

                                    if (PdfName.Image.Equals(nestedStream.GetAsName(PdfName.Subtype)))
                                    {
                                        var nestedImgObject = new iText.Kernel.Pdf.Xobject.PdfImageXObject(nestedStream);
                                        byte[] decodedBytes = nestedImgObject.GetImageBytes(true);
                                        //using (var ms = new MemoryStream())
                                        //{
                                        //    var sysImg = nestedImgObject.GetBufferedImage();
                                        //    sysImg.Save(ms, System.Drawing.Imaging.ImageFormat.Png);

                                        //    images.Add(new ExtractedImage
                                        //    {
                                        //        ImageBytes = ms.ToArray(),
                                        //        Width = sysImg.Width,
                                        //        Height = sysImg.Height
                                        //    });
                                        //}
                                        using (var ms = new MemoryStream(decodedBytes))
                                        {
                                            using (var sysImg = new Bitmap(ms))
                                            {
                                                using (var outStream = new MemoryStream())
                                                {
                                                    sysImg.Save(outStream, System.Drawing.Imaging.ImageFormat.Png);

                                                    images.Add(new ExtractedImage
                                                    {
                                                        ImageBytes = outStream.ToArray(),
                                                        Width = sysImg.Width,
                                                        Height = sysImg.Height
                                                    });
                                                }
                                            }
                                        }
                                     }
                                }
                                catch (Exception ex)
                                {
                                    _logger?.LogWarning(ex, "Error extracting nested XObject image");
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger?.LogWarning(ex, "Error extracting XObject from page");
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error extracting images from PDF page");
            }

            return images;
        }


        //private List<ExtractedImage> ExtractImagesFromPage(PdfPage page)
        //{
        //    var images = new List<ExtractedImage>();

        //    try
        //    {
        //        // Get the raw page dictionary and its Resources dictionary
        //        PdfDictionary pageDict = page.GetPdfObject();
        //        PdfDictionary resources = pageDict.GetAsDictionary(PdfName.Resources);
        //        if (resources == null) return images;

        //        // Get the XObject dictionary from Resources
        //        PdfDictionary xObjects = resources.GetAsDictionary(PdfName.XObject);
        //        if (xObjects == null) return images;

        //        // Iterate over XObject entries
        //        foreach (PdfName xObjectName in xObjects.KeySet())
        //        {
        //            try
        //            {
        //                PdfStream xObjectStream = xObjects.GetAsStream(xObjectName);
        //                if (xObjectStream == null) continue;

        //                PdfName subtype = xObjectStream.GetAsName(PdfName.Subtype);

        //                // Typical image XObject
        //                if (PdfName.Image.Equals(subtype))
        //                {
        //                    byte[] imageBytes = xObjectStream.GetBytes();
        //                    if (imageBytes != null && imageBytes.Length > 100) // small threshold
        //                    {
        //                        images.Add(new ExtractedImage
        //                        {
        //                            ImageBytes = imageBytes,
        //                            Width = xObjectStream.GetAsNumber(PdfName.Width)?.IntValue() ?? 0,
        //                            Height = xObjectStream.GetAsNumber(PdfName.Height)?.IntValue() ?? 0
        //                        });
        //                    }
        //                }
        //                // Form XObject may contain nested XObjects (including images) -> check its resources
        //                else if (PdfName.Form.Equals(subtype))
        //                {
        //                    PdfDictionary formResources = xObjectStream.GetAsDictionary(PdfName.Resources);
        //                    if (formResources == null) continue;

        //                    PdfDictionary nestedXObjects = formResources.GetAsDictionary(PdfName.XObject);
        //                    if (nestedXObjects == null) continue;

        //                    foreach (PdfName nestedName in nestedXObjects.KeySet())
        //                    {
        //                        try
        //                        {
        //                            PdfStream nestedStream = nestedXObjects.GetAsStream(nestedName);
        //                            if (nestedStream == null) continue;

        //                            if (PdfName.Image.Equals(nestedStream.GetAsName(PdfName.Subtype)))
        //                            {
        //                                byte[] nestedBytes = nestedStream.GetBytes();
        //                                if (nestedBytes != null && nestedBytes.Length > 100)
        //                                {
        //                                    images.Add(new ExtractedImage
        //                                    {
        //                                        ImageBytes = nestedBytes,
        //                                        Width = nestedStream.GetAsNumber(PdfName.Width)?.IntValue() ?? 0,
        //                                        Height = nestedStream.GetAsNumber(PdfName.Height)?.IntValue() ?? 0
        //                                    });
        //                                }
        //                            }
        //                        }
        //                        catch (Exception ex)
        //                        {
        //                            _logger?.LogWarning(ex, "Error extracting nested XObject image");
        //                        }
        //                    }
        //                }
        //            }
        //            catch (Exception ex)
        //            {
        //                _logger?.LogWarning(ex, "Error extracting individual xobject from page");
        //            }
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger?.LogError(ex, "Error extracting images from PDF page");
        //    }

        //    return images;
        //}

        ///// <summary>
        ///// Extracts images from a PDF page
        ///// </summary>
        //private List<ExtractedImage> ExtractImagesFromPage(PdfPage page)
        //{
        //    var images = new List<ExtractedImage>();

        //    try
        //    {
        //        var resources = page.GetResources();
        //        var xObjects = resources.GetResourceNames(PdfName.XObject);

        //        foreach (var name in xObjects)
        //        {
        //            var xObject = resources.GetResource(name);
        //           // var xObject = resources.GetResource(PdfName.XObject, name);
        //            if (xObject.IsStream() && PdfName.Image.Equals(xObject.GetAsName(PdfName.Subtype)))
        //            {
        //                try
        //                {
        //                    var imageBytes = xObject.GetAsStream(name).GetBytes();    
        //                    //var imageBytes = xObject.GetAsStream().GetBytes();
        //                    if (imageBytes != null && imageBytes.Length > 1000) // Filter out very small images
        //                    {
        //                        images.Add(new ExtractedImage
        //                        {
        //                            ImageBytes = imageBytes,
        //                            Width = xObject.GetAsNumber(PdfName.Width)?.IntValue() ?? 0,
        //                            Height = xObject.GetAsNumber(PdfName.Height)?.IntValue() ?? 0
        //                        });
        //                    }
        //                }
        //                catch (Exception ex)
        //                {
        //                    _logger.LogWarning(ex, "Error extracting individual image from PDF page");
        //                }
        //            }
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, "Error extracting images from PDF page");
        //    }

        //    return images;
        //}
        private void AddSearchablePageToPdf(PdfDocument outputDocument, string imagePath, List<OcrWord> ocrWords)
        {
            // Create image data and page size exactly matching image pixels.
            var imageData = ImageDataFactory.Create(imagePath);
            float imgW = imageData.GetWidth();
            float imgH = imageData.GetHeight();

            var pageSize = new PageSize(imgW, imgH);
            var page = outputDocument.AddNewPage(pageSize);

            // Draw the image as a background XObject at (0,0).
            var pdfCanvas = new PdfCanvas(page);
            var imageXObject = new PdfImageXObject(imageData);
            pdfCanvas.AddXObjectAt(imageXObject, 0, 0);

            // Prepare a font. Use a font that contains characters you expect (embed if necessary).
            PdfFont font = PdfFontFactory.CreateFont(StandardFonts.HELVETICA);

            // Sort words top-to-bottom, left-to-right (improves reading order).
            var orderedWords = ocrWords
                .OrderByDescending(w => w.Top)   // higher top = visually higher (because OCR top is top-left)
                .ThenBy(w => w.Left)
                .ToList();

            // Map image pixel coords (origin top-left) to PDF coords (origin bottom-left).
            // If we sized the page to image pixels, the scale is 1; keep scale calculation for safety.
            float scaleX = pageSize.GetWidth() / imgW;
            float scaleY = pageSize.GetHeight() / imgH;

            foreach (var w in orderedWords)
            {
                string text = NormalizePdfText(w.Text);
                if (string.IsNullOrEmpty(text))
                    continue;

                // x: left (scaled), y: convert top-left to bottom-left origin
                float x = w.Left * scaleX;
                float y = pageSize.GetHeight() - ((w.Top + w.Height) * scaleY);

                // Choose font size to fit inside bounding box height (give a small margin)
                float fontSize = Math.Max(4f, w.Height * Math.Min(scaleX, scaleY) * 0.85f);

                // Write invisible text at exact position using PdfCanvas low-level API
                pdfCanvas.BeginText();
                pdfCanvas.SetFontAndSize(font, fontSize);
                // IMPORTANT: use text rendering mode INVISIBLE (3). Do NOT use opacity 0.
                pdfCanvas.SetTextRenderingMode(iText.Kernel.Pdf.Canvas.PdfCanvasConstants.TextRenderingMode.INVISIBLE);
                // Move text matrix to x,y
                pdfCanvas.MoveText(x, y);
                // Show text (don't add layout Paragraphs or margins here)
                pdfCanvas.ShowText(text);
                pdfCanvas.EndText();
            }
        }

        // Minimal escaping for parentheses/backslashes etc.
        private string NormalizePdfText(string input)
        {
            if (string.IsNullOrEmpty(input)) return input;
            // Replace newlines with single space so words don't break unexpectedly
            var s = System.Text.RegularExpressions.Regex.Replace(input, @"\s+", " ").Trim();
            return s;
        }
        ///// <summary>
        ///// Adds a searchable page to the output PDF
        ///// </summary>
        //private async Task AddSearchablePageToPdf(PdfDocument outputDocument, Document document,
        //    string imagePath, string ocrText)
        //{
        //    await Task.Run(() =>
        //    {
        //        try
        //        {
        //            var imageData = ImageDataFactory.Create(imagePath);
        //            var image = new iText.Layout.Element.Image(imageData);

        //            // Create new page with appropriate size
        //            var pageSize = new PageSize(imageData.GetWidth(), imageData.GetHeight());
        //            var page = outputDocument.AddNewPage(pageSize);

        //            // Add the image
        //            image.SetFixedPosition(0, 0);
        //            image.ScaleToFit(pageSize.GetWidth(), pageSize.GetHeight());
        //            document.Add(image);

        //            // Add invisible searchable text overlay
        //            if (!string.IsNullOrWhiteSpace(ocrText))
        //            {
        //                var textElement = new Text(ocrText)
        //                    .SetFontSize(1) // Very small font
        //                    .SetOpacity(0f); // Invisible

        //                var paragraph = new Paragraph()
        //                    .Add(textElement)
        //                    .SetFixedPosition(0, 0, pageSize.GetWidth())
        //                    .SetMargin(0);

        //                document.Add(paragraph);
        //            }
        //        }
        //        catch (Exception ex)
        //        {
        //            _logger.LogError(ex, "Error adding searchable page to PDF");
        //        }
        //    });
        //}
    }

    // Helper class for extracted images
    public class ExtractedImage
    {
        public byte[] ImageBytes { get; set; } = Array.Empty<byte>();
        public int Width { get; set; }
        public int Height { get; set; }
    }
}