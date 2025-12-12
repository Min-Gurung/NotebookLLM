using Microsoft.AspNetCore.Mvc;
using NotebookLLM.Core.Interfaces;
using NotebookLLM.Core.Models;

namespace NotebookLLM.Web.Controllers;

public class DocumentsController : Controller
{
    private readonly IDocumentRepository _documentRepository;
    private readonly IDocumentProcessor _documentProcessor;
    private readonly IVectorStore _vectorStore;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<DocumentsController> _logger;

    public DocumentsController(
        IDocumentRepository documentRepository,
        IDocumentProcessor documentProcessor,
        IVectorStore vectorStore,
        IWebHostEnvironment environment,
        ILogger<DocumentsController> logger)
    {
        _documentRepository = documentRepository;
        _documentProcessor = documentProcessor;
        _vectorStore = vectorStore;
        _environment = environment;
        _logger = logger;
    }

    public async Task<IActionResult> Index()
    {
        var documents = await _documentRepository.GetAllAsync();
        return View(documents);
    }

    [HttpPost]
    public async Task<IActionResult> Upload(IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            TempData["Error"] = "Please select a file to upload";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            // Create uploads directory if it doesn't exist
            var uploadsPath = Path.Combine(_environment.ContentRootPath, "uploads");
            Directory.CreateDirectory(uploadsPath);

            // Save file
            var fileName = $"{Guid.NewGuid()}_{file.FileName}";
            var filePath = Path.Combine(uploadsPath, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            // Extract text from document
            var text = await _documentProcessor.ExtractTextAsync(filePath);

            // Create chunks
            var chunks = _documentProcessor.CreateChunks(text);

            // Create document record
            var document = new Document
            {
                Id = fileName,
                FileName = file.FileName,
                FilePath = filePath,
                FileSize = file.Length,
                ContentType = file.ContentType,
                UploadedAt = DateTime.UtcNow,
                ChunksCount = chunks.Count
            };

            // Store in repository
            await _documentRepository.AddAsync(document);

            // Store in vector database
            await _vectorStore.AddDocumentAsync(document.Id, chunks);

            TempData["Success"] = $"Document '{file.FileName}' uploaded successfully! ({chunks.Count} chunks created)";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading document");
            TempData["Error"] = $"Error uploading document: {ex.Message}";
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpPost]
    public async Task<IActionResult> Delete(string id)
    {
        try
        {
            var document = await _documentRepository.GetByIdAsync(id);
            if (document == null)
            {
                TempData["Error"] = "Document not found";
                return RedirectToAction(nameof(Index));
            }

            // Delete from vector store
            await _vectorStore.DeleteDocumentAsync(id);

            // Delete file
            if (System.IO.File.Exists(document.FilePath))
            {
                System.IO.File.Delete(document.FilePath);
            }

            // Delete from repository
            await _documentRepository.DeleteAsync(id);

            TempData["Success"] = "Document deleted successfully";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting document");
            TempData["Error"] = $"Error deleting document: {ex.Message}";
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpPost]
    public async Task<IActionResult> Summarize(string id)
    {
        try
        {
            var document = await _documentRepository.GetByIdAsync(id);
            if (document == null)
            {
                return Json(new { success = false, message = "Document not found" });
            }

            // Get document chunks
            var chunks = await _vectorStore.GetDocumentChunksAsync(id);
            var fullText = string.Join("\n\n", chunks);

            // Generate summary using LLM
            var llmService = HttpContext.RequestServices.GetRequiredService<ILLMService>();
            var summary = await llmService.GenerateSummaryAsync(fullText);

            // Update document with summary
            document.Summary = summary;
            await _documentRepository.UpdateAsync(document);

            return Json(new { success = true, summary });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating summary");
            return Json(new { success = false, message = ex.Message });
        }
    }
}
