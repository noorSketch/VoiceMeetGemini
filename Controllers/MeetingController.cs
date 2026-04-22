using Microsoft.AspNetCore.Mvc;
using VoiceMeetGemini.Services;
using VoiceMeet.Models;
using DocumentFormat.OpenXml;                       // Base namespace for OpenXML SDK. Required if manipulate Word/Excel documents programmatically
using DocumentFormat.OpenXml.Packaging;             // Handles file structure (like opening .docx)
using DocumentFormat.OpenXml.Wordprocessing;        // Create Word elements like: Paragraphs ,tables
using System.Text;                                  // Text Handling. String manipulation tools. Encoding (UTF-8, etc.)
using System.Text.RegularExpressions;               // Pattern Matching. Used to parse/clean HTML content. Detect markdown syntax. Extract structured data

public class MeetingController : Controller
{
    // Service for audio transcription
    private readonly IGeminiASRService _geminiASR;

    // Service for meeting minute generation
    private readonly IGeminiService _gemini;

    // ==================================================
    // CONSTRUCTOR
    // Dependency Injection from Program.cs
    // ==================================================
    public MeetingController(
        IGeminiASRService geminiASR,
        IGeminiService gemini)
    {
        _geminiASR = geminiASR;
        _gemini = gemini;

        Console.WriteLine("🎮 MeetingController initialized");
    }

    // ==================================================
    // LOAD PAGE
    // ==================================================
    public IActionResult Index()
    {
        Console.WriteLine("\n📄 Meeting page opened");
        return View();
    }

    // ==================================================
    // TRANSCRIBE AUDIO (Gemini ASR)
    // ==================================================
    // Frontend uploads audio → Controller receives file → send to Gemini ASR → get transcript → return JSON

    [HttpPost]
    public async Task<IActionResult> Transcribe(IFormFile file)
    // IFormFile = ASP.NET Core interface - to represent & handle files uploaded via HTTP requests. Enables accessing file metadata (name, length, type) and reading the file content via streams.
    // async Task<IActionResult> → async method returning HTTP response
    {
        try
        {
            Console.WriteLine("\n🎤 Transcription request received");           // Just prints message in terminal. Helps trace flow during debugging

            if (file == null || file.Length == 0)                               // File Validation
                return Json(new { success = false, error = "Invalid file" });

            Console.WriteLine("📡 Sending audio to GeminiASRService...");

            // Call Gemini ASR service
            var transcript = await _geminiASR.TranscribeAudio(file);

            Console.WriteLine("📝 Transcript ready");

            return Json(new
            {
                success = true,
                transcript = transcript
            });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"🔥 Transcription Error: {ex.Message}");

            return Json(new
            {
                success = false,
                error = ex.Message
            });
        }
    }

    // ==================================================
    // GENERATE MEETING MINUTES (Gemini LLM)
    // ==================================================
    [HttpPost]
    public async Task<IActionResult> GenerateMinutes()
    {
        try
        {
            Console.WriteLine("\n🧠 Generate minutes request received");

            // Extract form data
            string transcript = Request.Form["transcript"].ToString();
            string formatChoice = Request.Form["formatChoice"].ToString();
            string customPrompt = Request.Form["customPrompt"].ToString();
            string language = Request.Form["language"].ToString();
            var uploadedFile = Request.Form.Files.FirstOrDefault();

            if (string.IsNullOrWhiteSpace(transcript))
                return Json(new { success = false, error = "Transcript empty" });

            Console.WriteLine($"📋 Format Choice: {formatChoice}");
            Console.WriteLine($"🌐 Language: {language}");
            if (uploadedFile != null)
                Console.WriteLine($"📎 Uploaded File: {uploadedFile.FileName} ({uploadedFile.Length} bytes)");

            string prompt = customPrompt ?? "";

            Console.WriteLine("📡 Sending transcript to GeminiService...");

            // Call Gemini LLM service with optional uploaded file
            var minutes = await _gemini.GenerateMeetingMinutes(
                transcript,
                prompt,
                string.IsNullOrWhiteSpace(language) ? "EN" : language,
                uploadedFile
            );

            Console.WriteLine("📄 Meeting minutes generated");

            return Json(new
            {
                success = true,
                minutes = minutes
            });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"🔥 Minutes Generation Error: {ex.Message}");

            return Json(new
            {
                success = false,
                error = ex.Message
            });
        }
    }

    // ==================================================
    // DOWNLOAD MEETING MINUTES AS .DOCX
    // ==================================================
    [HttpPost]
    public IActionResult DownloadMinutes([FromBody] DownloadMinutesRequest request)
    {
        try
        {
            Console.WriteLine("\n📥 Download request received");

            if (string.IsNullOrWhiteSpace(request.Minutes))
                return BadRequest(new { success = false, error = "Minutes empty" });

            // Create a new Word document in memory
            using (var memoryStream = new MemoryStream())
            {
                // Create a Word document
                using (WordprocessingDocument wordDoc = WordprocessingDocument.Create(
                    memoryStream,
                    WordprocessingDocumentType.Document,
                    autoSave: true))
                {
                    // Create the main part of the document
                    MainDocumentPart mainPart = wordDoc.AddMainDocumentPart();
                    mainPart.Document = new Document();

                    // Create the document body
                    Body body = new Body();

                    string cleanHtml = ExtractBodyContent(request.Minutes);

                    if (ContainsHtmlTags(cleanHtml))
                    {
                        CreateWordDocumentFromHtml(wordDoc, cleanHtml);
                    }
                    else
                    {
                        // Parse markdown normally
                        ParseMarkdownToWord(cleanHtml, body);
                        mainPart.Document.Append(body);
                    }
                }

                // Convert to bytes and return as file download
                var fileBytes = memoryStream.ToArray();
                Console.WriteLine($"📄 Document created: {fileBytes.Length} bytes");
                
                return File(
                    fileBytes,
                    "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                    "MeetingMinutes.docx"
                );
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"🔥 Download Error: {ex.Message}");
            return BadRequest(new { success = false, error = ex.Message });
        }
    }

    // Parse markdown content to Word
    private void ParseMarkdownToWord(string content, Body body)
    {
        content = NormalizeHtmlContent(content);
        var lines = content.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);

        foreach (var line in lines)
        {
            var currentLine = line.Trim();

            if (string.IsNullOrWhiteSpace(currentLine))
            {
                body.Append(new Paragraph());
                continue;
            }

            // Check for HTML heading tags like <h1>, <h2>, <h3>, etc.
            var headingMatch = Regex.Match(currentLine, @"^<h([1-6])[^>]*>([\s\S]*?)</h\1>$", RegexOptions.IgnoreCase);
            if (headingMatch.Success)
            {
                int level = int.Parse(headingMatch.Groups[1].Value);
                var headingText = headingMatch.Groups[2].Value.Trim();
                var heading = CreateHeadingParagraph(headingText, level);
                body.Append(heading);
                continue;
            }

            // Check for HTML heading tags: <b>text</b> on its own line (treated as heading)
            if ((currentLine.StartsWith("<b>") && currentLine.EndsWith("</b>") && !currentLine.Contains("<table")) ||
                currentLine.StartsWith("<b>"))
            {
                // Extract content and create as bold heading
                var content_text = currentLine;
                if (currentLine.StartsWith("<b>") && currentLine.EndsWith("</b>"))
                {
                    content_text = currentLine.Substring(3, currentLine.Length - 8);
                }
                else if (currentLine.StartsWith("<b>"))
                {
                    content_text = currentLine.Substring(3);
                }
                
                var heading = CreateHeadingParagraph(content_text, 3);
                body.Append(heading);
            }
            // Check for markdown headers (# ## ###)
            else if (currentLine.StartsWith("### "))
            {
                var heading3 = CreateHeadingParagraph(currentLine.Substring(4).Trim(), 3);
                body.Append(heading3);
            }
            else if (currentLine.StartsWith("## "))
            {
                var heading2 = CreateHeadingParagraph(currentLine.Substring(3).Trim(), 2);
                body.Append(heading2);
            }
            else if (currentLine.StartsWith("# "))
            {
                var heading1 = CreateHeadingParagraph(currentLine.Substring(2).Trim(), 1);
                body.Append(heading1);
            }
            // Check for list items (- or *)
            else if (currentLine.StartsWith("- ") || currentLine.StartsWith("* "))
            {
                var listItem = CreateBulletParagraph(currentLine.Substring(2).Trim());
                body.Append(listItem);
            }
            else
            {
                // Regular paragraph with inline formatting
                var paragraph = CreateFormattedParagraph(currentLine);
                body.Append(paragraph);
            }
        }
    }

    private string NormalizeHtmlContent(string html)
    {
        if (string.IsNullOrWhiteSpace(html)) return html;

        var normalized = html;

        // Convert strong/em to b/i for the inline formatter
        normalized = Regex.Replace(normalized, @"<\s*strong\b[^>]*>", "<b>", RegexOptions.IgnoreCase);
        normalized = Regex.Replace(normalized, @"<\s*/\s*strong\s*>", "</b>", RegexOptions.IgnoreCase);
        normalized = Regex.Replace(normalized, @"<\s*em\b[^>]*>", "<i>", RegexOptions.IgnoreCase);
        normalized = Regex.Replace(normalized, @"<\s*/\s*em\s*>", "</i>", RegexOptions.IgnoreCase);

        // Treat block tags as line breaks
        normalized = Regex.Replace(normalized, @"<(br|hr)\s*/?>", "\n", RegexOptions.IgnoreCase);
        normalized = Regex.Replace(normalized, @"<\s*/\s*(div|p|h[1-6]|li)\s*>", "\n", RegexOptions.IgnoreCase);
        normalized = Regex.Replace(normalized, @"<\s*(div|p|span|h[1-6]|li)[^>]*>", "", RegexOptions.IgnoreCase);

        // Remove any remaining tags other than b/i
        normalized = Regex.Replace(normalized, @"<(?!\/?(b|i)\b)[^>]+>", "", RegexOptions.IgnoreCase);

        normalized = System.Net.WebUtility.HtmlDecode(normalized);
        normalized = Regex.Replace(normalized, @"[ \t]+", " ");
        normalized = Regex.Replace(normalized, @"\r\n|\r", "\n");
        normalized = Regex.Replace(normalized, @"\n{2,}", "\n\n");

        return normalized.Trim();
    }

    // Parse HTML content (with tables) to Word
    private void ParseAndConvertHTMLToWord(string content, Body body)
    {
        // Split content by <table> tags to handle mixed content
        var parts = Regex.Split(content, @"(<table\b[^>]*>[\s\S]*?</table>)");

        foreach (var part in parts)
        {
            if (string.IsNullOrWhiteSpace(part)) continue;

            if (part.StartsWith("<table", StringComparison.OrdinalIgnoreCase))
            {
                // This is an HTML table - convert to Word table
                var wordTable = ConvertHTMLTableToWord(part);
                if (wordTable != null)
                {
                    body.Append(wordTable);
                }
            }
            else
            {
                // Regular content - normalize HTML and parse as markdown/text
                var normalized = NormalizeHtmlContent(part);
                ParseMarkdownToWord(normalized, body);
            }
        }
    }

    // Convert HTML table to Word Table

private Table? ConvertHTMLTableToWord(string htmlTable)
{
    try
    {
        var table = new Table();

        // =========================
        // TABLE PROPERTIES
        // =========================
        var tableProperties = new TableProperties(
            new TableWidth { Width = "5000", Type = TableWidthUnitValues.Pct },
            new TableJustification { Val = TableRowAlignmentValues.Center },
            new TableBorders(
                new TopBorder { Val = BorderValues.Single, Size = 12 },
                new BottomBorder { Val = BorderValues.Single, Size = 12 },
                new LeftBorder { Val = BorderValues.Single, Size = 12 },
                new RightBorder { Val = BorderValues.Single, Size = 12 },
                new InsideHorizontalBorder { Val = BorderValues.Single, Size = 8 },
                new InsideVerticalBorder { Val = BorderValues.Single, Size = 8 }
            )
        );

        table.AppendChild(tableProperties);

        // =========================
        // EXTRACT ROWS
        // =========================
        var rowMatches = Regex.Matches(htmlTable, @"<tr[^>]*>([\s\S]*?)</tr>", RegexOptions.IgnoreCase);

        // =========================
        // DETECT MAX COLUMNS
        // =========================
        int maxColumns = 0;
        foreach (Match rowMatch in rowMatches)
        {
            int count = Regex.Matches(rowMatch.Groups[1].Value, @"<(th|td)", RegexOptions.IgnoreCase).Count;
            if (count > maxColumns) maxColumns = count;
        }

        // =========================
        // CREATE TABLE GRID
        // =========================
        var tableGrid = new TableGrid();
        for (int i = 0; i < maxColumns; i++)
        {
            tableGrid.Append(new GridColumn() { Width = "2400" });
        }
        table.AppendChild(tableGrid);

        // =========================
        // BUILD ROWS
        // =========================
        foreach (Match rowMatch in rowMatches)
        {
            var row = new TableRow();
            var rowContent = rowMatch.Groups[1].Value;

            var cellMatches = Regex.Matches(rowContent, @"<(th|td)[^>]*>([\s\S]*?)</\1>", RegexOptions.IgnoreCase);

            int currentColumn = 0;

            foreach (Match cellMatch in cellMatches)
            {
                string cellText = StripHTML(cellMatch.Groups[2].Value);
                bool isHeader = cellMatch.Groups[1].Value.Equals("th", StringComparison.OrdinalIgnoreCase);

                var cell = new TableCell();

                // =========================
                // CELL PROPERTIES
                // =========================
                var cellProps = new TableCellProperties();

                cellProps.Append(new TableCellMargin(
                    new TopMargin { Width = "100", Type = TableWidthUnitValues.Dxa },
                    new BottomMargin { Width = "100", Type = TableWidthUnitValues.Dxa },
                    new LeftMargin { Width = "100", Type = TableWidthUnitValues.Dxa },
                    new RightMargin { Width = "100", Type = TableWidthUnitValues.Dxa }
                ));

                cellProps.Append(new TableCellVerticalAlignment
                {
                    Val = TableVerticalAlignmentValues.Center
                });

                if (isHeader)
                {
                    cellProps.Append(new Shading
                    {
                        Fill = "E7E6E6"
                    });
                }

                cell.Append(cellProps);

                // =========================
                // PARAGRAPH
                // =========================
                var paragraph = new Paragraph();

                var paraProps = new ParagraphProperties();
                paraProps.Append(new Justification
                {
                    Val = isHeader ? JustificationValues.Center : JustificationValues.Left
                });

                paragraph.Append(paraProps);

                var run = new Run();

                var runProps = new RunProperties();

                if (isHeader)
                {
                    runProps.Append(new Bold());
                }

                runProps.Append(new FontSize { Val = "22" });

                run.Append(runProps);
                run.Append(new Text(cellText));

                paragraph.Append(run);
                cell.Append(paragraph);
                row.Append(cell);

                currentColumn++;
            }

            // =========================
            // FILL MISSING CELLS
            // =========================
            while (currentColumn < maxColumns)
            {
                row.Append(new TableCell(new Paragraph(new Run(new Text("")))));
                currentColumn++;
            }

            table.Append(row);
        }

        return table;
    }
    catch (Exception ex)
    {
        Console.WriteLine($"🔥 Table conversion error: {ex.Message}");
        return null;
    }
}






private string ExtractBodyContent(string html)
{
    if (string.IsNullOrEmpty(html)) return html;

    // Remove <style>...</style>
    html = Regex.Replace(html, @"<style[\s\S]*?</style>", "", RegexOptions.IgnoreCase);

    // Extract content inside <body>
    var match = Regex.Match(html, @"<body[^>]*>([\s\S]*?)</body>", RegexOptions.IgnoreCase);

    if (match.Success)
    {
        return match.Groups[1].Value;
    }

        // fallback (if no <body>)
    return html;
}

private bool ContainsHtmlTags(string html)
{
    if (string.IsNullOrWhiteSpace(html)) return false;

    return Regex.IsMatch(html, @"<\s*(table|div|h[1-6]|p|br|strong|em|b|i|ul|ol|li|th|td)[\s/>]", RegexOptions.IgnoreCase);
}

private void CreateWordDocumentFromHtml(WordprocessingDocument wordDoc, string html)
{
    if (wordDoc == null) return;

    var mainPart = wordDoc.MainDocumentPart ?? wordDoc.AddMainDocumentPart();
    mainPart.Document = new Document();

    var body = new Body();
    mainPart.Document.Append(body);

    var chunk = mainPart.AddAlternativeFormatImportPart(AlternativeFormatImportPartType.Html);
    var htmlPayload = WrapHtmlForWord(html);
    using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(htmlPayload)))
    {
        chunk.FeedData(ms);
    }

    var altChunk = new AltChunk { Id = mainPart.GetIdOfPart(chunk) };
    body.Append(altChunk);
}

private string WrapHtmlForWord(string htmlContent)
{
    if (string.IsNullOrWhiteSpace(htmlContent))
        htmlContent = string.Empty;

    var builder = new StringBuilder();
    builder.AppendLine("<!DOCTYPE html>");
    builder.AppendLine("<html>");
    builder.AppendLine("<head>");
    builder.AppendLine("<meta http-equiv=\"Content-Type\" content=\"text/html; charset=utf-8\"/> ");
    builder.AppendLine("<style>");
    builder.AppendLine("body { font-family: Calibri, Arial, sans-serif; font-size: 11pt; margin: 0; padding: 0; }");
    builder.AppendLine("table { width: 100%; border-collapse: collapse; margin: 0 0 12px 0; }");
    builder.AppendLine("th, td { border: 1px solid #BBBBBB; padding: 8px; vertical-align: top; }");
    builder.AppendLine("th { background-color: #E7E6E6; text-align: center; }");
    builder.AppendLine("h1, h2, h3, h4, h5, h6 { margin: 10px 0 6px; }");
    builder.AppendLine("p, div { margin: 0 0 10px; }");
    builder.AppendLine("</style>");
    builder.AppendLine("</head>");
    builder.AppendLine("<body>");
    builder.AppendLine(htmlContent);
    builder.AppendLine("</body>");
    builder.AppendLine("</html>");

    return builder.ToString();
}

    // Strip HTML tags from text but preserve basic formatting

    private string StripHTML(string input)
    {
        if (string.IsNullOrEmpty(input)) return input;
        
        // Replace common HTML tags with their text content
        var stripped = input;
        
        // Replace <br> with newline
        stripped = Regex.Replace(stripped, @"<br\s*/?>\s*", "\n", RegexOptions.IgnoreCase);
        
        // Remove other HTML tags but keep their content
        stripped = Regex.Replace(stripped, "<[^>]*>", "", RegexOptions.IgnoreCase);
        
        // Decode HTML entities
        stripped = System.Net.WebUtility.HtmlDecode(stripped);
        
        // Clean up extra spaces
        stripped = Regex.Replace(stripped, @"\s+", " ");
        
        return stripped.Trim();
    }

    // Helper method to create heading paragraphs
    private Paragraph CreateHeadingParagraph(string text, int headingLevel)
    {
        var paragraph = new Paragraph();

        // Set paragraph properties for heading
        var paragraphProperties = new ParagraphProperties();
        paragraphProperties.Append(new ParagraphStyleId { Val = $"Heading{headingLevel}" });
        
        // Add spacing
        paragraphProperties.Append(new SpacingBetweenLines { Before = "240", After = "120" });
        
        paragraph.Append(paragraphProperties);

        // Add the text with formatting
        var runs = ParseInlineFormatting(text);
        foreach (var run in runs)
        {
            paragraph.Append(run);
        }

        return paragraph;
    }

    // Helper method to create bullet list paragraphs
    private Paragraph CreateBulletParagraph(string text)
    {
        var paragraph = new Paragraph();

        var paragraphProperties = new ParagraphProperties();
        
        // Add indentation for bullet list
        paragraphProperties.Append(new Indentation { Left = "720", Hanging = "360" });

        paragraph.Append(paragraphProperties);

        // Add bullet character
        var bulletRun = new Run(new Text("• ") { Space = SpaceProcessingModeValues.Preserve });
        paragraph.Append(bulletRun);

        var runs = ParseInlineFormatting(text);
        foreach (var run in runs)
        {
            paragraph.Append(run);
        }

        return paragraph;
    }

    // Helper method to create formatted paragraph with bold/italic (supports both markdown and HTML)
    private Paragraph CreateFormattedParagraph(string line)
    {
        var paragraph = new Paragraph();
        
        // Check if line contains <b> tags at the beginning (for bold headers)
        if (line.StartsWith("<b>") && line.EndsWith("</b>") && !line.Contains("<table"))
        {
            // This is a bold header
            var content = line.Substring(3, line.Length - 8);
            var runs = ParseInlineFormatting(content);
            
            var paragraphProperties = new ParagraphProperties();
            paragraphProperties.Append(new SpacingBetweenLines { Before = "240", After = "120" });
            paragraph.Append(paragraphProperties);
            
            foreach (var run in runs)
            {
                var runProps = new RunProperties();
                runProps.Append(new Bold());
                run.Append(runProps);
                paragraph.Append(run);
            }
        }
        else
        {
            var runs = ParseInlineFormatting(line);
            foreach (var run in runs)
            {
                paragraph.Append(run);
            }
        }

        return paragraph;
    }

    // Helper method to parse inline formatting like **bold**, *italic*, <b>bold</b>, <i>italic</i>
    private List<Run> ParseInlineFormatting(string text)
    {
        var runs = new List<Run>();

        // Pattern to find ***bold italic***, **bold**, *italic*, <b>text</b>, <i>text</i>, <strong>, <em>
        var pattern = @"(\*\*\*.*?\*\*\*|\*\*.*?\*\*|\*[^*]+\*|<b>.*?</b>|<i>.*?</i>|<strong>.*?</strong>|<em>.*?</em>)";
        var matches = System.Text.RegularExpressions.Regex.Matches(text, pattern);

        int lastEnd = 0;

        foreach (System.Text.RegularExpressions.Match match in matches)
        {
            // Add text before this formatting
            if (match.Index > lastEnd)
            {
                var beforeText = text.Substring(lastEnd, match.Index - lastEnd);
                runs.Add(new Run(new Text(beforeText) { Space = SpaceProcessingModeValues.Preserve }));
            }

            var matchedText = match.Value;
            string contentText;
            bool isBold = false;
            bool isItalic = false;

            if (matchedText.StartsWith("***") && matchedText.EndsWith("***"))
            {
                // Bold and Italic
                contentText = matchedText.Substring(3, matchedText.Length - 6);
                isBold = true;
                isItalic = true;
            }
            else if (matchedText.StartsWith("**") && matchedText.EndsWith("**"))
            {
                // Bold only
                contentText = matchedText.Substring(2, matchedText.Length - 4);
                isBold = true;
            }
            else if (matchedText.StartsWith("*") && matchedText.EndsWith("*"))
            {
                // Italic only
                contentText = matchedText.Substring(1, matchedText.Length - 2);
                isItalic = true;
            }
            else if (matchedText.StartsWith("<b>") && matchedText.EndsWith("</b>"))
            {
                // HTML bold
                contentText = matchedText.Substring(3, matchedText.Length - 8);
                isBold = true;
            }
            else if (matchedText.StartsWith("<i>") && matchedText.EndsWith("</i>"))
            {
                // HTML italic
                contentText = matchedText.Substring(3, matchedText.Length - 8);
                isItalic = true;
            }
            else
            {
                contentText = matchedText;
            }

            var run = new Run(new Text(contentText) { Space = SpaceProcessingModeValues.Preserve });

            if (isBold || isItalic)
            {
                var runProperties = new RunProperties();
                if (isBold) runProperties.Append(new Bold());
                if (isItalic) runProperties.Append(new Italic());
                run.Append(runProperties);
            }

            runs.Add(run);
            lastEnd = match.Index + match.Length;
        }

        // Add remaining text
        if (lastEnd < text.Length)
        {
            var remainingText = text.Substring(lastEnd);
            runs.Add(new Run(new Text(remainingText) { Space = SpaceProcessingModeValues.Preserve }));
        }

        // If no formatting was found, return the entire line as a single run
        if (runs.Count == 0)
        {
            runs.Add(new Run(new Text(text) { Space = SpaceProcessingModeValues.Preserve }));
        }

        return runs;
    }
}

