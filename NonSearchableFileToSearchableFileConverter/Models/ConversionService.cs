using iText.IO.Image;
using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas;
using iText.Kernel.Geom;
using iText.Layout;
using PdfiumViewer;
using System.Drawing;
using System.IO;
using Tesseract;
using iText.IO.Font.Constants;
using iText.Kernel.Font;
using iText.Kernel.Pdf.Xobject;
using iText.Kernel.Pdf.Extgstate;
using static NonSearchableFileToSearchableFileConverter.Models.ConversionService;
using System.Drawing.Imaging;
using System.Text.RegularExpressions;


namespace NonSearchableFileToSearchableFileConverter.Models
{
    public class ConversionService : IConversionService
    {
    //    public static List<Bitmap> RenderPdfToImages(string pdfPath)
    //    {
    //        var images = new List<Bitmap>();

    //        using var document = PdfiumViewer.PdfDocument.Load(pdfPath);
    //        for (int i = 0; i < document.PageCount; i++)
    //        {
    //            var image = document.Render(i, 300, 300, true); // 300 DPI
    //            images.Add((Bitmap)image);
    //        }

    //        return images;
    //    }

    //    public static Pix BitmapToPix(Bitmap bitmap)
    //    {
    //        using var ms = new MemoryStream();
    //        bitmap.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
    //        ms.Position = 0;
    //        return Pix.LoadFromMemory(ms.ToArray());
    //    }

        //public static List<OcrPageResult> RunOcrOnImages(List<Bitmap> images, string tessDataPath)
        //{
        //    var results = new List<OcrPageResult>();

        //    using var engine = new TesseractEngine(tessDataPath, "eng", EngineMode.Default);

        //    foreach (var img in images)
        //    {
        //        using var pix = BitmapToPix(img);
        //        using var page = engine.Process(pix);
        //        var words = GetWordsFromPage(page);

        //        results.Add(new OcrPageResult
        //        {
        //            Image = img,
        //            Words = words
        //        });
        //    }

        //    return results;
        //}

        //public class OcrPageResult
        //{
        //    public Bitmap Image { get; set; }
        //    public List<OcrWord> Words { get; set; } = new List<OcrWord>();
        //}

        //public class OcrWord
        //{
        //    public string Text { get; set; }
        //    public RectangleF BoundingBox { get; set; }
        //}

        //public static List<OcrWord> GetWordsFromPage(Page page)
        //{
        //    var words = new List<OcrWord>();
        //    using var iter = page.GetIterator();
        //    iter.Begin();

        //    do
        //    {
        //        string wordText = iter.GetText(PageIteratorLevel.Word);
        //        if (!string.IsNullOrWhiteSpace(wordText))
        //        {
        //            if (iter.TryGetBoundingBox(PageIteratorLevel.Word, out Rect rect))
        //            {
        //                words.Add(new OcrWord
        //                {
        //                    Text = wordText,
        //                    BoundingBox = new RectangleF(rect.X1, rect.Y1, rect.Width, rect.Height)
        //                });
        //            }
        //        }
        //    } while (iter.Next(PageIteratorLevel.Word));

        //    return words;
        //}
       
        
        //public void CreateSearchablePdf(string outputPath, List<ConversionService.OcrPageResult> pages)
        //{
        //    using var writer = new PdfWriter(outputPath);
        //    using var pdf = new iText.Kernel.Pdf.PdfDocument(writer);

        //    foreach (var pageResult in pages)
        //    {
        //        var pageSize = new PageSize(pageResult.Image.Width, pageResult.Image.Height);
        //        var page = pdf.AddNewPage(pageSize);
        //        var canvas = new PdfCanvas(page);

        //        // Add the background image
        //        using var ms = new MemoryStream();
        //        pageResult.Image.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
        //        var imgData = ImageDataFactory.Create(ms.ToArray());
        //        canvas.AddImageFittedIntoRectangle(imgData, new iText.Kernel.Geom.Rectangle(0, 0, pageResult.Image.Width, pageResult.Image.Height), false);

        //        // Add searchable text with transparency
        //        AddTransparentSearchableText(canvas, pageResult.Words, pageResult.Image.Height);
        //    }
        //}


        //private void AddTransparentSearchableText(PdfCanvas canvas, List<OcrWord> words, float pageHeight)
        //{
        //    if (words == null || words.Count == 0) return;
        //    PdfFont font = PdfFontFactory.CreateFont(StandardFonts.HELVETICA);
        //    var transparentState = new PdfExtGState();
        //    transparentState.SetFillOpacity(0.01f);

        //    canvas.SaveState();
        //    canvas.SetExtGState(transparentState);

        //    foreach (var word in words)
        //    {
        //        if (string.IsNullOrWhiteSpace(word.Text?.Trim())) continue;
        //        var bbox = word.BoundingBox;
        //        string cleanText = word.Text.Trim();
        //        if (bbox.Width <= 0 || bbox.Height <= 0) continue;

        //        // If this word is "PDF", add visible highlight
        //        //if (cleanText.Equals("PDF", StringComparison.OrdinalIgnoreCase))
        //        //{
        //        //    AddHighlightOverlay(canvas, bbox, pageHeight);
        //        //}

        //        // Always add the searchable text
        //        float x = bbox.X;
        //        float y = pageHeight - bbox.Y - bbox.Height;
        //        float fontSize = Math.Max(0.5f, Math.Min(bbox.Height * 0.85f, 100f));
        //        canvas.SaveState();
        //        canvas.BeginText();
        //        canvas.SetFontAndSize(font, fontSize);
        //        canvas.MoveText(x, y);

        //        float textWidth = font.GetWidth(cleanText, fontSize);
        //        float horizontalScale = textWidth > 0 ? bbox.Width / textWidth : 1.0f;
        //        horizontalScale = Math.Max(0.3f, Math.Min(5.0f, horizontalScale));
        //        if (Math.Abs(horizontalScale - 1.0f) > 0.1f)
        //        {
        //            canvas.SetHorizontalScaling(horizontalScale * 100f);
        //        }
        //        canvas.SetFillColorRgb(0f, 0f, 0f);
        //        canvas.SetTextRenderingMode(PdfCanvasConstants.TextRenderingMode.FILL);
        //        canvas.ShowText(cleanText);
        //        canvas.EndText();
        //        canvas.RestoreState();
        //    }
        //    canvas.RestoreState();
        //}

        // Draws yellow rectangle over "PDF"
        private void AddHighlightOverlay(PdfCanvas canvas, RectangleF bbox, float pageHeight)
        {
            canvas.SaveState();
            var highlightState = new PdfExtGState();
            highlightState.SetFillOpacity(0.5f);
            canvas.SetExtGState(highlightState);
            canvas.SetFillColorRgb(1f, 1f, 0.3f);
            float x = bbox.X;
            float y = pageHeight - bbox.Y - bbox.Height;
            canvas.Rectangle(x, y, bbox.Width, bbox.Height);
            canvas.Fill();
            canvas.RestoreState();
        }

        //private void AddTransparentSearchableText(PdfCanvas canvas, List<OcrWord> words, float pageHeight)
        //{
        //    if (words == null || words.Count == 0)
        //        return;

        //    PdfFont font = PdfFontFactory.CreateFont(StandardFonts.HELVETICA);

        //    canvas.SaveState();

        //    foreach (var word in words)
        //    {
        //        if (string.IsNullOrWhiteSpace(word.Text?.Trim()))
        //            continue;

        //        var bbox = word.BoundingBox;
        //        string cleanText = NormalizeWord(word.Text);

        //        if (string.IsNullOrWhiteSpace(cleanText) || bbox.Width <= 0 || bbox.Height <= 0)
        //            continue;

        //        try
        //        {
        //            // Position text based on OCR bounding box
        //            float x = bbox.X;
        //            float y = pageHeight - bbox.Y - bbox.Height;
        //            float fontSize = Math.Max(0.5f, Math.Min(bbox.Height * 0.8f, 100f));

        //            canvas.SaveState();
        //            canvas.BeginText();
        //            canvas.SetFontAndSize(font, fontSize);
        //            canvas.MoveText(x, y);

        //            // Do NOT apply horizontal scaling — let the font follow natural width
        //            canvas.SetFillColorRgb(0f, 0f, 0f);

        //            // Use invisible text (searchable but not visible)
        //            canvas.SetTextRenderingMode(PdfCanvasConstants.TextRenderingMode.INVISIBLE);

        //            canvas.ShowText(cleanText);
        //            canvas.EndText();
        //            canvas.RestoreState();
        //        }
        //        catch (Exception ex)
        //        {
        //            canvas.RestoreState();
        //            System.Diagnostics.Debug.WriteLine($"Error processing word '{cleanText}': {ex.Message}");
        //        }
        //    }

        //    canvas.RestoreState();
        //}

        // Normalizes OCR words so Ctrl+F highlights properly
        //private string NormalizeWord(string text)
        //{
        //    if (string.IsNullOrWhiteSpace(text)) return string.Empty;

        //    // Remove leading/trailing punctuation
        //    text = text.Trim().Trim('.', ',', ';', ':', '-', '_');

        //    //// Fix common OCR splits for "PDF"
        //    //if (text.Equals("PD", StringComparison.OrdinalIgnoreCase) ||
        //    //    text.Equals("F", StringComparison.OrdinalIgnoreCase) ||
        //    //    text.Equals("P", StringComparison.OrdinalIgnoreCase) ||
        //    //    text.Equals("DF", StringComparison.OrdinalIgnoreCase))
        //    //{
        //    //    return "PDF";
        //    //}

        //    return text;
        //}

        //private void AddTransparentSearchableText(PdfCanvas canvas, List<OcrWord> words, float pageHeight)
        //{
        //    if (words == null || words.Count == 0)
        //        return;

        //    PdfFont font = PdfFontFactory.CreateFont(StandardFonts.HELVETICA);

        //    // Create a graphics state with very low opacity
        //    var transparentState = new PdfExtGState();
        //    transparentState.SetFillOpacity(0.01f); // Almost transparent but still searchable

        //    canvas.SaveState();
        //    canvas.SetExtGState(transparentState);

        //    foreach (var word in words)
        //    {
        //        if (string.IsNullOrWhiteSpace(word.Text?.Trim()))
        //            continue;

        //        var bbox = word.BoundingBox;
        //        string cleanText = word.Text.Trim();

        //        if (bbox.Width <= 0 || bbox.Height <= 0)
        //            continue;

        //        try
        //        {
        //            // Use exact same positioning as debug version
        //            float x = bbox.X;
        //            float y = pageHeight - bbox.Y - bbox.Height;
        //            float fontSize = Math.Max(0.5f, Math.Min(bbox.Height * 0.85f, 100f));

        //            canvas.SaveState();
        //            canvas.BeginText();
        //            canvas.SetFontAndSize(font, fontSize);
        //            canvas.MoveText(x, y);

        //            // Calculate and apply horizontal scaling
        //            float textWidth = font.GetWidth(cleanText, fontSize);
        //            float horizontalScale = textWidth > 0 ? bbox.Width / textWidth : 1.0f;
        //            horizontalScale = Math.Max(0.3f, Math.Min(5.0f, horizontalScale));

        //            if (Math.Abs(horizontalScale - 1.0f) > 0.1f)
        //            {
        //                canvas.SetHorizontalScaling(horizontalScale * 100f);
        //            }

        //            // Use black text with transparency (more reliable for search)
        //            canvas.SetFillColorRgb(0f, 0f, 0f);
        //            canvas.SetTextRenderingMode(PdfCanvasConstants.TextRenderingMode.FILL);

        //            canvas.ShowText(cleanText);
        //            canvas.EndText();
        //            canvas.RestoreState();
        //        }
        //        catch (Exception ex)
        //        {
        //            canvas.RestoreState();
        //            System.Diagnostics.Debug.WriteLine($"Error processing word '{cleanText}': {ex.Message}");
        //        }
        //    }

        //    canvas.RestoreState();
        //}


        //public void CreateSearchablePdf(string outputPath, List<ConversionService.OcrPageResult> pages)
        //{
        //    using var writer = new PdfWriter(outputPath);
        //    using var pdf = new iText.Kernel.Pdf.PdfDocument(writer);

        //    foreach (var pageResult in pages)
        //    {
        //        var pageSize = new PageSize(pageResult.Image.Width, pageResult.Image.Height);
        //        var page = pdf.AddNewPage(pageSize);
        //        var canvas = new PdfCanvas(page);

        //        // Add the background image
        //        using var ms = new MemoryStream();
        //        pageResult.Image.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
        //        var imgData = ImageDataFactory.Create(ms.ToArray());
        //        canvas.AddImageFittedIntoRectangle(imgData, new iText.Kernel.Geom.Rectangle(0, 0, pageResult.Image.Width, pageResult.Image.Height), false);

        //        // Add transparent searchable text
        //        AddTransparentTextLayer(canvas, pageResult.Words, pageResult.Image.Height);
        //    }
        //}

        private void AddTransparentTextLayer(PdfCanvas canvas, List<OcrWord> words, float pageHeight)
        {
            if (words == null || words.Count == 0)
                return;

            PdfFont font = PdfFontFactory.CreateFont(StandardFonts.HELVETICA);

            // Set up transparency
            var transparencyGroup = new PdfTransparencyGroup();
            canvas.SaveState();

            foreach (var word in words)
            {
                if (string.IsNullOrWhiteSpace(word.Text?.Trim()))
                    continue;

                var bbox = word.BoundingBox;
                string cleanText = word.Text.Trim();

                // Skip invalid boxes
                if (bbox.Width <= 0 || bbox.Height <= 0)
                    continue;

                try
                {
                    // Convert coordinates
                    float x = bbox.X;
                    float y = pageHeight - bbox.Y - bbox.Height;

                    // Calculate appropriate font size
                    float fontSize = Math.Max(0.5f, Math.Min(bbox.Height * 0.85f, 100f));

                    canvas.SaveState();
                    canvas.BeginText();
                    canvas.SetFontAndSize(font, fontSize);

                    // Calculate horizontal scaling
                    float textWidth = font.GetWidth(cleanText, fontSize);
                    float horizontalScale = textWidth > 0 ? bbox.Width / textWidth : 1.0f;
                    horizontalScale = Math.Max(0.3f, Math.Min(5.0f, horizontalScale));

                    // Position text precisely
                    canvas.MoveText(x, y);
                    if (Math.Abs(horizontalScale - 1.0f) > 0.1f)
                    {
                        canvas.SetHorizontalScaling(horizontalScale * 100f); // iText expects percentage
                    }

                    // Try different approaches (uncomment one at a time):

                    // Approach 1: Nearly invisible gray (often works best for highlighting)
                    canvas.SetFillColorRgb(0.99f, 0.99f, 0.99f);
                    canvas.SetTextRenderingMode(PdfCanvasConstants.TextRenderingMode.FILL);

                    // Approach 2: White text (invisible on white background)
                    // canvas.SetFillColorRgb(1.0f, 1.0f, 1.0f);
                    // canvas.SetTextRenderingMode(PdfCanvasConstants.TextRenderingMode.FILL);

                    // Approach 3: Invisible rendering mode
                    // canvas.SetTextRenderingMode(PdfCanvasConstants.TextRenderingMode.INVISIBLE);

                    canvas.ShowText(cleanText);
                    canvas.EndText();
                    canvas.RestoreState();
                }
                catch (Exception ex)
                {
                    canvas.RestoreState();
                    System.Diagnostics.Debug.WriteLine($"Error with word '{cleanText}': {ex.Message}");
                }
            }

            canvas.RestoreState();
        }

        // Helper method to debug text positioning (temporarily make text visible)
        public void CreateDebugPdf(string outputPath, List<ConversionService.OcrPageResult> pages)
        {
            using var writer = new PdfWriter(outputPath.Replace(".pdf", "_debug.pdf"));
            using var pdf = new iText.Kernel.Pdf.PdfDocument(writer);

            foreach (var pageResult in pages)
            {
                var pageSize = new PageSize(pageResult.Image.Width, pageResult.Image.Height);
                var page = pdf.AddNewPage(pageSize);
                var canvas = new PdfCanvas(page);

                // Add the background image with reduced opacity
                using var ms = new MemoryStream();
                pageResult.Image.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                var imgData = ImageDataFactory.Create(ms.ToArray());
                canvas.AddImageFittedIntoRectangle(imgData, new iText.Kernel.Geom.Rectangle(0, 0, pageResult.Image.Width, pageResult.Image.Height), false);

                // Add visible text for debugging
                PdfFont font = PdfFontFactory.CreateFont(StandardFonts.HELVETICA);

                foreach (var word in pageResult.Words)
                {
                    if (string.IsNullOrWhiteSpace(word.Text?.Trim()))
                        continue;

                    var bbox = word.BoundingBox;
                    string cleanText = word.Text.Trim();

                    if (bbox.Width <= 0 || bbox.Height <= 0)
                        continue;

                    float x = bbox.X;
                    float y = pageResult.Image.Height - bbox.Y - bbox.Height;
                    float fontSize = Math.Max(0.5f, Math.Min(bbox.Height * 0.85f, 100f));

                    canvas.SaveState();
                    canvas.BeginText();
                    canvas.SetFontAndSize(font, fontSize);
                    canvas.MoveText(x, y);

                    // Make text visible in red for debugging
                    canvas.SetFillColorRgb(1.0f, 0f, 0f); // Red text
                    canvas.SetTextRenderingMode(PdfCanvasConstants.TextRenderingMode.FILL);

                    // Draw bounding box
                    canvas.SetStrokeColorRgb(0f, 0f, 1.0f); // Blue box
                    canvas.SetLineWidth(1f);
                    canvas.Rectangle(bbox.X, pageResult.Image.Height - bbox.Y - bbox.Height, bbox.Width, bbox.Height);
                    canvas.Stroke();

                    canvas.ShowText(cleanText);
                    canvas.EndText();
                    canvas.RestoreState();
                }
            }
        }

        // Enhanced OCR method that detects more text instances
        public static List<OcrPageResult> RunEnhancedOcrOnImages(List<Bitmap> images, string tessDataPath)
        {
            var results = new List<OcrPageResult>();

            using var engine = new TesseractEngine(tessDataPath, "eng", EngineMode.Default);

            // Configure Tesseract for better accuracy
            engine.SetVariable("tessedit_pageseg_mode", "6"); // Uniform block of text
            engine.SetVariable("preserve_interword_spaces", "1");
            engine.SetVariable("tessedit_char_whitelist", "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789.,!?@#$%^&*()_+-=[]{}|;':\",./<>? \t\n\r");

            foreach (var originalImg in images)
            {
                // Preprocess image for better OCR
                using var processedImg = PreprocessImageForOCR(originalImg);
                using var pix = BitmapToPix(processedImg);
                using var page = engine.Process(pix);

                // Get all words with multiple approaches
                var words = GetComprehensiveWords(page);

                // Apply word merging for better results
                words = MergeCloseWords(words);

                // Debug output
                Console.WriteLine($"=== Enhanced OCR Results ===");
                var pdfInstances = words.Where(w => w.Text.ToUpper().Contains("PDF")).ToList();
                Console.WriteLine($"Found {pdfInstances.Count} instances of 'PDF':");
                foreach (var pdf in pdfInstances)
                {
                    Console.WriteLine($"  - '{pdf.Text}' at ({pdf.BoundingBox.X:F1}, {pdf.BoundingBox.Y:F1})");
                }
                Console.WriteLine($"Total words: {words.Count}");
                Console.WriteLine("===============================");

                results.Add(new OcrPageResult
                {
                    Image = originalImg, // Keep original image for PDF
                    Words = words
                });
            }

            return results;
        }

        // Image preprocessing method for better OCR accuracy
        public static Bitmap PreprocessImageForOCR(Bitmap originalImage)
        {
            try
            {
                // Create a copy of the image
                var processedImage = new Bitmap(originalImage.Width, originalImage.Height, PixelFormat.Format24bppRgb);

                using (var g = Graphics.FromImage(processedImage))
                {
                    // High quality rendering
                    g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighQuality;
                    g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                    g.CompositingQuality = System.Drawing.Drawing2D.CompositingQuality.HighQuality;

                    g.DrawImage(originalImage, 0, 0, originalImage.Width, originalImage.Height);
                }

                // Apply contrast and brightness adjustments if needed
                processedImage = AdjustContrast(processedImage, 1.2f); // Increase contrast by 20%

                return processedImage;
            }
            catch
            {
                // If preprocessing fails, return original
                return new Bitmap(originalImage);
            }
        }

        // Adjust contrast for better OCR
        public static Bitmap AdjustContrast(Bitmap image, float contrast)
        {
            var adjustedImage = new Bitmap(image.Width, image.Height);
            float adjustedBrightness = 0.0f; // No brightness change
            float adjustedContrast = contrast;

            using (var g = Graphics.FromImage(adjustedImage))
            {
                var colorMatrix = new ColorMatrix(new float[][]
                {
            new float[] {adjustedContrast, 0, 0, 0, 0},
            new float[] {0, adjustedContrast, 0, 0, 0},
            new float[] {0, 0, adjustedContrast, 0, 0},
            new float[] {0, 0, 0, 1.0f, 0},
            new float[] {adjustedBrightness, adjustedBrightness, adjustedBrightness, 0, 1}
                });

                var imageAttributes = new ImageAttributes();
                imageAttributes.SetColorMatrix(colorMatrix);

                g.DrawImage(image, new System.Drawing.Rectangle(0, 0, image.Width, image.Height),
                    0, 0, image.Width, image.Height, GraphicsUnit.Pixel, imageAttributes);
            }

            return adjustedImage;
        }

        // Comprehensive word detection using multiple OCR approaches
        public static List<OcrWord> GetComprehensiveWords(Page page)
        {
            var allWords = new List<OcrWord>();

            // Method 1: Word-level detection
            using (var iter = page.GetIterator())
            {
                iter.Begin();
                do
                {
                    string wordText = iter.GetText(PageIteratorLevel.Word);
                    if (!string.IsNullOrWhiteSpace(wordText))
                    {
                        if (iter.TryGetBoundingBox(PageIteratorLevel.Word, out Rect rect))
                        {
                            if (rect.Width > 1 && rect.Height > 1)
                            {
                                allWords.Add(new OcrWord
                                {
                                    Text = wordText.Trim(),
                                    BoundingBox = new RectangleF(rect.X1, rect.Y1, rect.Width, rect.Height)
                                });
                            }
                        }
                    }
                } while (iter.Next(PageIteratorLevel.Word));
            }

            // Method 2: Text line detection (sometimes catches missed words)
            using (var iter = page.GetIterator())
            {
                iter.Begin();
                do
                {
                    string lineText = iter.GetText(PageIteratorLevel.TextLine);
                    if (!string.IsNullOrWhiteSpace(lineText))
                    {
                        if (iter.TryGetBoundingBox(PageIteratorLevel.TextLine, out Rect rect))
                        {
                            if (rect.Width > 1 && rect.Height > 1)
                            {
                                // Split line into words and estimate positions
                                var lineWords = lineText.Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                                float wordWidth = rect.Width / Math.Max(1, lineWords.Length);

                                for (int i = 0; i < lineWords.Length; i++)
                                {
                                    var word = lineWords[i].Trim();
                                    if (!string.IsNullOrEmpty(word))
                                    {
                                        float wordX = rect.X1 + (i * wordWidth);

                                        // Check if this word is already captured by word-level detection
                                        bool alreadyExists = allWords.Any(w =>
                                            w.Text.Equals(word, StringComparison.OrdinalIgnoreCase) &&
                                            Math.Abs(w.BoundingBox.X - wordX) < 20 &&
                                            Math.Abs(w.BoundingBox.Y - rect.Y1) < 10);

                                        if (!alreadyExists)
                                        {
                                            allWords.Add(new OcrWord
                                            {
                                                Text = word,
                                                BoundingBox = new RectangleF(wordX, rect.Y1, wordWidth * 0.9f, rect.Height)
                                            });
                                        }
                                    }
                                }
                            }
                        }
                    }
                } while (iter.Next(PageIteratorLevel.TextLine));
            }

            // Remove duplicates and sort
            var uniqueWords = new List<OcrWord>();
            foreach (var word in allWords)
            {
                bool isDuplicate = uniqueWords.Any(existing =>
                    existing.Text.Equals(word.Text, StringComparison.OrdinalIgnoreCase) &&
                    Math.Abs(existing.BoundingBox.X - word.BoundingBox.X) < 10 &&
                    Math.Abs(existing.BoundingBox.Y - word.BoundingBox.Y) < 10);

                if (!isDuplicate)
                {
                    uniqueWords.Add(word);
                }
            }

            return uniqueWords.OrderBy(w => w.BoundingBox.Y).ThenBy(w => w.BoundingBox.X).ToList();
        }

        // Enhanced word merging for better text recognition
        public static List<OcrWord> MergeCloseWords(List<OcrWord> words)
        {
            if (words == null || words.Count == 0)
                return words;

            var mergedWords = new List<OcrWord>();
            var processed = new HashSet<int>();

            for (int i = 0; i < words.Count; i++)
            {
                if (processed.Contains(i))
                    continue;

                var currentWord = words[i];
                var wordsToMerge = new List<OcrWord> { currentWord };
                processed.Add(i);

                // Look for nearby words that should be merged
                for (int j = i + 1; j < words.Count; j++)
                {
                    if (processed.Contains(j))
                        continue;

                    var otherWord = words[j];

                    // Check if words are on the same line and close together
                    bool sameLine = Math.Abs(currentWord.BoundingBox.Y - otherWord.BoundingBox.Y) < currentWord.BoundingBox.Height * 0.5f;
                    bool closeHorizontally = Math.Abs(currentWord.BoundingBox.Right - otherWord.BoundingBox.Left) < currentWord.BoundingBox.Width * 0.3f;

                    if (sameLine && closeHorizontally)
                    {
                        wordsToMerge.Add(otherWord);
                        processed.Add(j);
                    }
                }

                // Merge the words if we found multiple
                if (wordsToMerge.Count > 1)
                {
                    wordsToMerge = wordsToMerge.OrderBy(w => w.BoundingBox.X).ToList();

                    var mergedText = string.Join(" ", wordsToMerge.Select(w => w.Text));
                    var minX = wordsToMerge.Min(w => w.BoundingBox.X);
                    var minY = wordsToMerge.Min(w => w.BoundingBox.Y);
                    var maxRight = wordsToMerge.Max(w => w.BoundingBox.Right);
                    var maxBottom = wordsToMerge.Max(w => w.BoundingBox.Bottom);

                    mergedWords.Add(new OcrWord
                    {
                        Text = mergedText,
                        BoundingBox = new RectangleF(minX, minY, maxRight - minX, maxBottom - minY)
                    });
                }
                else
                {
                    mergedWords.Add(currentWord);
                }
            }
            
            return mergedWords;
        }
        //public async Task<ConversionResponse> ConvertFilesAsync(string filePath, int count = 0)
        //{
        //    var response = new ConversionResponse();

        //    try
        //    {
        //        if (!File.Exists(filePath))
        //        {
        //            response.Message = "File does not exist.";
        //            return response;
        //        }

        //        // Output folder
        //        var outputFolder = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(filePath), "Text-searchable files");
        //        if (!Directory.Exists(outputFolder))
        //            Directory.CreateDirectory(outputFolder);

        //        // Render PDF pages to images
        //        List<Bitmap> images = RenderPdfToImages(filePath);

        //        if (images.Count == 0)
        //        {
        //            response.Message = "No pages/images found in the PDF.";
        //            return response;
        //        }

        //        // Tesseract tessdata path
        //        var tessDataPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tessdata");
        //        if (!Directory.Exists(tessDataPath))
        //        {
        //            response.Message = $"Tesseract tessdata folder not found: {tessDataPath}";
        //            return response;
        //        }

        //        // Run enhanced OCR on images
        //        List<OcrPageResult> ocrResults = RunEnhancedOcrOnImages(images, tessDataPath);

        //        // Output PDF path
        //        var outputPdfPath = System.IO.Path.Combine(outputFolder, System.IO.Path.GetFileNameWithoutExtension(filePath) + "_searchable.pdf");
        //        foreach (var result in ocrResults)
        //        {
        //            // Split and clean words so every "PDF" is its own overlay
        //            result.Words = SplitAndCleanPdfWords(result.Words);
        //        }

        //        // Create searchable PDF
        //        CreateSearchablePdf(outputPdfPath, ocrResults);

        //        // Verify the results
        //        Console.WriteLine("\n=== Verification ===");
        //        int totalPdfInstances = 0;
        //        foreach (var result in ocrResults)
        //        {
        //            var pdfWords = result.Words.Where(w => w.Text.ToUpper().Contains("PDF")).ToList();
        //            totalPdfInstances += pdfWords.Count;
        //            Console.WriteLine($"Page has {pdfWords.Count} 'PDF' instances");
        //        }
        //        Console.WriteLine($"Total 'PDF' instances that should be searchable: {totalPdfInstances}");
        //        Console.WriteLine("=====================");
        //        count++;
        //        response.Success = true;
        //        response.ConvertedFilesCount = count;
        //        response.Message = $"PDF successfully converted to text-searchable format. Found {totalPdfInstances} 'PDF' instances.";
        //        response.OutputPath = outputPdfPath;
        //    }
        //    catch (Exception ex)
        //    {
        //        response.Message = $"Conversion failed: {ex.Message}";
        //        response.Errors.Add(ex.ToString());
        //    }

        //    return response;
        //}
     
        //private void AddTransparentSearchableText(PdfCanvas canvas, List<OcrWord> words, float pageHeight)
        //{
        //    if (words == null || words.Count == 0) return;
        //    PdfFont font = PdfFontFactory.CreateFont(StandardFonts.HELVETICA);

        //    canvas.SaveState();

        //    foreach (var word in words)
        //    {
        //        if (string.IsNullOrWhiteSpace(word.Text?.Trim())) continue;
        //        var bbox = word.BoundingBox;
        //        string cleanText = NormalizeWord(word.Text);

        //        if (string.IsNullOrWhiteSpace(cleanText) || bbox.Width <= 0 || bbox.Height <= 0)
        //            continue;

        //        try
        //        {
        //            float x = bbox.X;
        //            float y = pageHeight - bbox.Y - bbox.Height;
        //            float fontSize = Math.Max(0.5f, Math.Min(bbox.Height * 0.82f, 100f));

        //            canvas.SaveState();
        //            canvas.BeginText();
        //            canvas.SetFontAndSize(font, fontSize);
        //            canvas.MoveText(x, y);

        //            // Only scale horizontally if bounding box is very off
        //            float textWidth = font.GetWidth(cleanText, fontSize);
        //            float horizontalScale = textWidth > 0 ? bbox.Width / textWidth : 1.0f;
        //            if (horizontalScale < 0.6f || horizontalScale > 1.4f)
        //            {
        //                canvas.SetHorizontalScaling(horizontalScale * 100f); // iText expects percentage
        //            }

        //            canvas.SetTextRenderingMode(PdfCanvasConstants.TextRenderingMode.INVISIBLE); // Make text invisible but searchable
        //            canvas.ShowText(cleanText);
        //            canvas.EndText();
        //            canvas.RestoreState();
        //        }
        //        catch (Exception ex)
        //        {
        //            canvas.RestoreState();
        //            System.Diagnostics.Debug.WriteLine($"Error processing word '{cleanText}': {ex.Message}");
        //        }
        //    }

        //    canvas.RestoreState();
        //}

        //private string NormalizeWord(string text)
        //{
        //    if (string.IsNullOrWhiteSpace(text)) return string.Empty;
        //    text = text.Trim().Trim('.', ',', ';', ':', '-', '_', '`', '~', '"', '\'');
        //    return text;
        //}

        //// In your CreateSearchablePdf method, ensure you use this new AddTransparentSearchableText:
        //public void CreateSearchablePdf(string outputPath, List<ConversionService.OcrPageResult> pages)
        //{
        //    using var writer = new PdfWriter(outputPath);
        //    using var pdf = new iText.Kernel.Pdf.PdfDocument(writer);

        //    foreach (var pageResult in pages)
        //    {
        //        var pageSize = new PageSize(pageResult.Image.Width, pageResult.Image.Height);
        //        var page = pdf.AddNewPage(pageSize);
        //        var canvas = new PdfCanvas(page);

        //        // Add the background image
        //        using var ms = new MemoryStream();
        //        pageResult.Image.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
        //        var imgData = ImageDataFactory.Create(ms.ToArray());
        //        canvas.AddImageFittedIntoRectangle(imgData, new iText.Kernel.Geom.Rectangle(0, 0, pageResult.Image.Width, pageResult.Image.Height), false);

        //        // Add truly invisible searchable text
        //        AddTransparentSearchableText(canvas, pageResult.Words, pageResult.Image.Height);
        //    }
        //}
       
        
        public static List<OcrWord> SplitAndCleanPdfWords(List<OcrWord> words)
        {
            var cleanedList = new List<OcrWord>();
            foreach (var word in words)
            {
                // Remove punctuation except inside words (for e.g. "PDF.")
                string cleanText = Regex.Replace(word.Text, @"[^\w\s]", "");
                // If the word contains 'PDF' as substring, split out
                int idx = cleanText.IndexOf("PDF", StringComparison.OrdinalIgnoreCase);
                if (idx >= 0)
                {
                    // Before 'PDF'
                    if (idx > 0)
                    {
                        string before = cleanText.Substring(0, idx).Trim();
                        if (!string.IsNullOrEmpty(before))
                        {
                            cleanedList.Add(new OcrWord
                            {
                                Text = before,
                                BoundingBox = new RectangleF(word.BoundingBox.X, word.BoundingBox.Y, word.BoundingBox.Width * idx / cleanText.Length, word.BoundingBox.Height)
                            });
                        }
                    }
                    // 'PDF' itself
                    cleanedList.Add(new OcrWord
                    {
                        Text = "PDF",
                        BoundingBox = new RectangleF(
                            word.BoundingBox.X + word.BoundingBox.Width * idx / cleanText.Length,
                            word.BoundingBox.Y,
                            word.BoundingBox.Width * 3 / cleanText.Length, // "PDF" is 3 chars
                            word.BoundingBox.Height)
                    });
                    // After 'PDF'
                    int afterIdx = idx + 3;
                    if (afterIdx < cleanText.Length)
                    {
                        string after = cleanText.Substring(afterIdx).Trim();
                        if (!string.IsNullOrEmpty(after))
                        {
                            cleanedList.Add(new OcrWord
                            {
                                Text = after,
                                BoundingBox = new RectangleF(
                                    word.BoundingBox.X + word.BoundingBox.Width * afterIdx / cleanText.Length,
                                    word.BoundingBox.Y,
                                    word.BoundingBox.Width * (cleanText.Length - afterIdx) / cleanText.Length,
                                    word.BoundingBox.Height)
                            });
                        }
                    }
                }
                else
                {
                    // Word does not contain PDF: add as usual
                    cleanedList.Add(new OcrWord
                    {
                        Text = cleanText,
                        BoundingBox = word.BoundingBox
                    });
                }
            }
            return cleanedList;
        }
        //public async Task<ConversionResponse> ConvertFilesAsync(string filePath)
        //{
        //    var response = new ConversionResponse();

        //    try
        //    {
        //        if (!File.Exists(filePath))
        //        {
        //            response.Message = "File does not exist.";
        //            return response;
        //        }

        //        // Output folder
        //        var outputFolder = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(filePath), "Text-searchable files");
        //        if (!Directory.Exists(outputFolder))
        //            Directory.CreateDirectory(outputFolder);

        //        // Render PDF pages to images
        //        List<Bitmap> images = RenderPdfToImages(filePath);

        //        if (images.Count == 0)
        //        {
        //            response.Message = "No pages/images found in the PDF.";
        //            return response;
        //        }

        //        // Tesseract tessdata path
        //        var tessDataPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tessdata");
        //        if (!Directory.Exists(tessDataPath))
        //        {
        //            response.Message = $"Tesseract tessdata folder not found: {tessDataPath}";
        //            return response;
        //        }

        //        // Run OCR on images
        //        List<OcrPageResult> ocrResults = RunOcrOnImages(images, tessDataPath);

        //        // Output PDF path
        //        var outputPdfPath = System.IO.Path.Combine(outputFolder, System.IO.Path.GetFileNameWithoutExtension(filePath) + "_searchable.pdf");

        //        // Create searchable PDF
        //        CreateSearchablePdf(outputPdfPath, ocrResults);
        //        response.Success = true;
        //        response.ConvertedFilesCount = 1;
        //        response.Message = "PDF successfully converted to text-searchable format.";
        //        response.OutputPath = outputPdfPath;
        //    }
        //    catch (Exception ex)
        //    {
        //        response.Message = $"Conversion failed: {ex.Message}";
        //        response.Errors.Add(ex.ToString());
        //    }

        //    return response;
        //}



        public static List<Bitmap> RenderPdfToImages(string pdfPath)
        {
            var images = new List<Bitmap>();

            using var document = PdfiumViewer.PdfDocument.Load(pdfPath);
            for (int i = 0; i < document.PageCount; i++)
            {
                var image = document.Render(i, 300, 300, true); // 300 DPI
                images.Add((Bitmap)image);
            }

            return images;
        }

        public static Pix BitmapToPix(Bitmap bitmap)
        {
            using var ms = new MemoryStream();
            bitmap.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
            ms.Position = 0;
            return Pix.LoadFromMemory(ms.ToArray());
        }

        public static List<OcrPageResult> RunOcrOnImages(List<Bitmap> images, string tessDataPath)
        {
            var results = new List<OcrPageResult>();

            using var engine = new TesseractEngine(tessDataPath, "eng", EngineMode.Default);

            foreach (var img in images)
            {
                using var pix = BitmapToPix(img);
                using var page = engine.Process(pix);
                var words = GetWordsFromPage(page);

                results.Add(new OcrPageResult
                {
                    Image = img,
                    Words = words
                });
            }

            return results;
        }

        public class OcrPageResult
        {
            public Bitmap Image { get; set; }
            public List<OcrWord> Words { get; set; } = new List<OcrWord>();
        }

        public class OcrWord
        {
            public string Text { get; set; }
            public RectangleF BoundingBox { get; set; }
            public float Left => BoundingBox.X;
            public float Top => BoundingBox.Y;
            public float Right => BoundingBox.X + BoundingBox.Width;
            public float Bottom => BoundingBox.Y + BoundingBox.Height;
        }

        public static List<OcrWord> GetWordsFromPage(Page page)
        {
            var words = new List<OcrWord>();
            using var iter = page.GetIterator();
            iter.Begin();

            do
            {
                string wordText = iter.GetText(PageIteratorLevel.Word);
                if (!string.IsNullOrWhiteSpace(wordText))
                {
                    if (iter.TryGetBoundingBox(PageIteratorLevel.Word, out Rect rect))
                    {
                        words.Add(new OcrWord
                        {
                            Text = wordText,
                            BoundingBox = new RectangleF(rect.X1, rect.Y1, rect.Width, rect.Height)
                        });
                    }
                }
            } while (iter.Next(PageIteratorLevel.Word));

            return words;
        }
        public void CreateSearchablePdf(string outputPath, List<ConversionService.OcrPageResult> pages)
        {
            using var writer = new PdfWriter(outputPath);
            using var pdf = new iText.Kernel.Pdf.PdfDocument(writer);

            foreach (var pageResult in pages)
            {
                var pageSize = new PageSize(pageResult.Image.Width, pageResult.Image.Height);
                var page = pdf.AddNewPage(pageSize);
                var canvas = new PdfCanvas(page);

                // Add the background image
                using var ms = new MemoryStream();
                pageResult.Image.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                var imgData = ImageDataFactory.Create(ms.ToArray());
                canvas.AddImageFittedIntoRectangle(imgData, new iText.Kernel.Geom.Rectangle(0, 0, pageResult.Image.Width, pageResult.Image.Height), false);

                // Add truly invisible searchable text
                AddTransparentSearchableText(canvas, pageResult.Words, pageResult.Image.Height);
            }
        }

        private void AddTransparentSearchableText(PdfCanvas canvas, List<OcrWord> words, float pageHeight)
        {
            if (words == null || words.Count == 0) return;
            PdfFont font = PdfFontFactory.CreateFont(StandardFonts.HELVETICA);

            canvas.SaveState();

            foreach (var word in words)
            {
                if (string.IsNullOrWhiteSpace(word.Text?.Trim())) continue;
                var bbox = word.BoundingBox;
                string cleanText = NormalizeWord(word.Text);

                if (string.IsNullOrWhiteSpace(cleanText) || bbox.Width <= 0 || bbox.Height <= 0)
                    continue;

                try
                {
                    float x = bbox.X;
                    float y = pageHeight - bbox.Y - bbox.Height;
                    float fontSize = Math.Max(0.5f, Math.Min(bbox.Height * 0.82f, 100f));

                    canvas.SaveState();
                    canvas.BeginText();
                    canvas.SetFontAndSize(font, fontSize);
                    canvas.MoveText(x, y);

                    // Only scale horizontally if bounding box is very off
                    float textWidth = font.GetWidth(cleanText, fontSize);
                    float horizontalScale = textWidth > 0 ? bbox.Width / textWidth : 1.0f;
                    if (horizontalScale < 0.6f || horizontalScale > 1.4f)
                    {
                        canvas.SetHorizontalScaling(horizontalScale * 100f); // iText expects percentage
                    }

                    canvas.SetTextRenderingMode(PdfCanvasConstants.TextRenderingMode.INVISIBLE); // Make text invisible but searchable
                    canvas.ShowText(cleanText);
                    canvas.EndText();
                    canvas.RestoreState();
                }
                catch (Exception ex)
                {
                    canvas.RestoreState();
                    System.Diagnostics.Debug.WriteLine($"Error processing word '{cleanText}': {ex.Message}");
                }
            }

            canvas.RestoreState();
        }

        private string NormalizeWord(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return string.Empty;
            text = text.Trim().Trim('.', ',', ';', ':', '-', '_', '`', '~', '"', '\'');
            return text;
        }

        // Removes duplicate/overlapping OCR words with the same text
        public static List<OcrWord> RemoveDuplicateWords(List<OcrWord> words)
        {
            var result = new List<OcrWord>();
            for (int i = 0; i < words.Count; i++)
            {
                var w1 = words[i];
                bool isDuplicate = false;
                for (int j = 0; j < result.Count; j++)
                {
                    var w2 = result[j];
                    // Check same text and bounding box overlap
                    if (string.Equals(w1.Text, w2.Text, StringComparison.OrdinalIgnoreCase))
                    {
                        float overlapX = Math.Max(0, Math.Min(w1.Right, w2.Right) - Math.Max(w1.Left, w2.Left));
                        float overlapY = Math.Max(0, Math.Min(w1.Bottom, w2.Bottom) - Math.Max(w1.Top, w2.Top));
                        float overlapArea = overlapX * overlapY;
                        float minArea = Math.Min(w1.BoundingBox.Width * w1.BoundingBox.Height, w2.BoundingBox.Width * w2.BoundingBox.Height);
                        if (minArea > 0 && (overlapArea / minArea) > 0.6f) // >60% overlap
                        {
                            isDuplicate = true;
                            break;
                        }
                    }
                }
                if (!isDuplicate)
                    result.Add(w1);
            }
            return result;
        }

      
        public async Task<ConversionResponse> ConvertFilesAsync(string filePath, int count = 0)
        {
            var response = new ConversionResponse();

            try
            {
                if (!File.Exists(filePath))
                {
                    response.Message = "File does not exist.";
                    return response;
                }

                // Output folder
                var outputFolder = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(filePath), "Text-searchable files");
                if (!Directory.Exists(outputFolder))
                    Directory.CreateDirectory(outputFolder);

                // Render PDF pages to images
                List<Bitmap> images = RenderPdfToImages(filePath);

                if (images.Count == 0)
                {
                    response.Message = "No pages/images found in the PDF.";
                    return response;
                }

                // Tesseract tessdata path
                var tessDataPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tessdata");
                if (!Directory.Exists(tessDataPath))
                {
                    response.Message = $"Tesseract tessdata folder not found: {tessDataPath}";
                    return response;
                }

                // Run enhanced OCR on images
                List<OcrPageResult> ocrResults = RunEnhancedOcrOnImages(images, tessDataPath);

                // Output PDF path
                var outputPdfPath = System.IO.Path.Combine(outputFolder, System.IO.Path.GetFileNameWithoutExtension(filePath) + "_searchable.pdf");
                foreach (var result in ocrResults)
                {
                    // Split and clean words so every "PDF" is its own overlay
                    result.Words = SplitAndCleanPdfWords(result.Words);
                    result.Words = RemoveDuplicateWords(result.Words); // <--- Fix: Remove duplicates!
                }

                // Create searchable PDF
                CreateSearchablePdf(outputPdfPath, ocrResults);

                // Verify the results
                Console.WriteLine("\n=== Verification ===");
                int totalPdfInstances = 0;
                foreach (var result in ocrResults)
                {
                    var pdfWords = result.Words.Where(w => w.Text.ToUpper().Contains("PDF")).ToList();
                    totalPdfInstances += pdfWords.Count;
                    Console.WriteLine($"Page has {pdfWords.Count} 'PDF' instances");
                }
                Console.WriteLine($"Total 'PDF' instances that should be searchable: {totalPdfInstances}");
                Console.WriteLine("=====================");
                count++;
                response.Success = true;
                response.ConvertedFilesCount = count;
                response.Message = $"PDF successfully converted to text-searchable format. Found {totalPdfInstances} 'PDF' instances.";
                response.OutputPath = outputPdfPath;
            }
            catch (Exception ex)
            {
                response.Message = $"Conversion failed: {ex.Message}";
                response.Errors.Add(ex.ToString());
            }

            return response;
        }

    

    }
}
