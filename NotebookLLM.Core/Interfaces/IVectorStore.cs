using NotebookLLM.Core.Models;

namespace NotebookLLM.Core.Interfaces;

public interface IVectorStore
{
    Task AddDocumentAsync(string documentId, List<string> chunks);
    Task<List<DocumentChunk>> SearchAsync(string query, int topK = 5, List<string>? documentIds = null);
    Task<List<string>> GetDocumentChunksAsync(string documentId);
    Task DeleteDocumentAsync(string documentId);
    Task<float[]> GenerateEmbeddingAsync(string text);
}
