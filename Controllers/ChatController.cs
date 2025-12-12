using Microsoft.AspNetCore.Mvc;
using NotebookLLM.Core.Interfaces;
using NotebookLLM.Core.Models;

namespace NotebookLLM.Web.Controllers;

public class ChatController : Controller
{
    private readonly IDocumentRepository _documentRepository;
    private readonly IVectorStore _vectorStore;
    private readonly ILLMService _llmService;
    private readonly ILogger<ChatController> _logger;

    public ChatController(
        IDocumentRepository documentRepository,
        IVectorStore vectorStore,
        ILLMService llmService,
        ILogger<ChatController> logger)
    {
        _documentRepository = documentRepository;
        _vectorStore = vectorStore;
        _llmService = llmService;
        _logger = logger;
    }

    public async Task<IActionResult> Index()
    {
        var documents = await _documentRepository.GetAllAsync();
        return View(documents);
    }

    [HttpPost]
    public async Task<IActionResult> Query([FromBody] QueryRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Question))
        {
            return Json(new { success = false, message = "Please enter a question" });
        }

        try
        {
            // Search for relevant chunks
            var relevantChunks = await _vectorStore.SearchAsync(
                request.Question,
                topK: 5,
                documentIds: request.DocumentIds
            );

            if (relevantChunks.Count == 0)
            {
                return Json(new
                {
                    success = true,
                    answer = "I couldn't find relevant information in the uploaded documents to answer your question.",
                    sources = new List<object>()
                });
            }

            // Build context from relevant chunks
            var context = string.Join("\n\n", relevantChunks.Select(c => c.Content));

            // Generate answer using LLM
            var answer = await _llmService.GenerateAnswerAsync(request.Question, context);

            // Build sources
            var sources = new List<object>();
            foreach (var chunk in relevantChunks)
            {
                var document = await _documentRepository.GetByIdAsync(chunk.DocumentId);
                if (document != null)
                {
                    sources.Add(new
                    {
                        documentId = document.Id,
                        documentName = document.FileName,
                        textSnippet = chunk.Content.Length > 200
                            ? chunk.Content.Substring(0, 200) + "..."
                            : chunk.Content
                    });
                }
            }

            return Json(new
            {
                success = true,
                answer,
                sources
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing query");
            return Json(new { success = false, message = $"Error: {ex.Message}" });
        }
    }
}
