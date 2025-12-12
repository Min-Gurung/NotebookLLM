using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas.Parser;
using iText.Kernel.Pdf.Canvas.Parser.Listener;
using NotebookLLM.Core.Interfaces;
using System.Text;

namespace NotebookLLM.Services;

public class DocumentProcessor : IDocumentProcessor
{
    public async Task<string> ExtractTextAsync(string filePath)
    {
        var extension = Path.GetExtension(filePath).ToLowerInvariant();

        return extension switch
        {
            ".txt" => await File.ReadAllTextAsync(filePath),
            ".pdf" => ExtractTextFromPdf(filePath),
            ".docx" => ExtractTextFromDocx(filePath),
            _ => throw new NotSupportedException($"File type {extension} is not supported")
        };
    }

    public List<string> CreateChunks(string text, int chunkSize = 1000, int overlap = 200)
    {
        var chunks = new List<string>();
        var sentences = SplitIntoSentences(text);
        var currentChunk = new StringBuilder();
        var currentLength = 0;

        foreach (var sentence in sentences)
        {
            if (currentLength + sentence.Length > chunkSize && currentChunk.Length > 0)
            {
                chunks.Add(currentChunk.ToString().Trim());

                // Start new chunk with overlap
                var words = currentChunk.ToString().Split(' ');
                var overlapWords = words.TakeLast(Math.Min(overlap / 5, words.Length));
                currentChunk.Clear();
                currentChunk.Append(string.Join(" ", overlapWords) + " ");
                currentLength = currentChunk.Length;
            }

            currentChunk.Append(sentence + " ");
            currentLength += sentence.Length + 1;
        }

        if (currentChunk.Length > 0)
        {
            chunks.Add(currentChunk.ToString().Trim());
        }

        return chunks;
    }

    private string ExtractTextFromPdf(string filePath)
    {
        var text = new StringBuilder();

        using var pdfReader = new PdfReader(filePath);
        using var pdfDocument = new PdfDocument(pdfReader);

        for (int i = 1; i <= pdfDocument.GetNumberOfPages(); i++)
        {
            var page = pdfDocument.GetPage(i);
            var strategy = new LocationTextExtractionStrategy();
            var pageText = PdfTextExtractor.GetTextFromPage(page, strategy);
            text.AppendLine(pageText);
        }

        return text.ToString();
    }

    private string ExtractTextFromDocx(string filePath)
    {
        var text = new StringBuilder();

        using var wordDocument = WordprocessingDocument.Open(filePath, false);
        var body = wordDocument.MainDocumentPart?.Document?.Body;

        if (body != null)
        {
            foreach (var paragraph in body.Elements<Paragraph>())
            {
                text.AppendLine(paragraph.InnerText);
            }
        }

        return text.ToString();
    }

    private List<string> SplitIntoSentences(string text)
    {
        var sentences = new List<string>();
        var sentenceEnders = new[] { '.', '!', '?' };
        var currentSentence = new StringBuilder();

        for (int i = 0; i < text.Length; i++)
        {
            currentSentence.Append(text[i]);

            if (sentenceEnders.Contains(text[i]))
            {
                if (i + 1 < text.Length && char.IsWhiteSpace(text[i + 1]))
                {
                    sentences.Add(currentSentence.ToString().Trim());
                    currentSentence.Clear();
                }
            }
        }

        if (currentSentence.Length > 0)
        {
            sentences.Add(currentSentence.ToString().Trim());
        }

        return sentences.Where(s => !string.IsNullOrWhiteSpace(s)).ToList();
    }
}
