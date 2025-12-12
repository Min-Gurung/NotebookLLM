using NotebookLLM.Core.Models;

namespace NotebookLLM.Core.Interfaces;

public interface IDocumentRepository
{
    Task<Document> AddAsync(Document document);
    Task<Document?> GetByIdAsync(string id);
    Task<List<Document>> GetAllAsync();
    Task<bool> DeleteAsync(string id);
    Task UpdateAsync(Document document);
}
