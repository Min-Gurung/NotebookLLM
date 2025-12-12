using NotebookLLM.Core.Interfaces;
using NotebookLLM.Core.Models;
using System.Collections.Concurrent;

namespace NotebookLLM.Services;

public class DocumentRepository : IDocumentRepository
{
    private readonly ConcurrentDictionary<string, Document> _documents = new();

    public Task<Document> AddAsync(Document document)
    {
        _documents[document.Id] = document;
        return Task.FromResult(document);
    }

    public Task<Document?> GetByIdAsync(string id)
    {
        _documents.TryGetValue(id, out var document);
        return Task.FromResult(document);
    }

    public Task<List<Document>> GetAllAsync()
    {
        return Task.FromResult(_documents.Values.OrderByDescending(d => d.UploadedAt).ToList());
    }

    public Task<bool> DeleteAsync(string id)
    {
        return Task.FromResult(_documents.TryRemove(id, out _));
    }

    public Task UpdateAsync(Document document)
    {
        _documents[document.Id] = document;
        return Task.CompletedTask;
    }
}
