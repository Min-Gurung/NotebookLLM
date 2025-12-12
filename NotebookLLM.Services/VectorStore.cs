using NotebookLLM.Core.Interfaces;
using NotebookLLM.Core.Models;
using System.Collections.Concurrent;

namespace NotebookLLM.Services;

public class VectorStore : IVectorStore
{
    private readonly ConcurrentDictionary<string, List<DocumentChunk>> _storage = new();
    private readonly ILLMService _llmService;

    public VectorStore(ILLMService llmService)
    {
        _llmService = llmService;
    }

    public async Task AddDocumentAsync(string documentId, List<string> chunks)
    {
        var documentChunks = new List<DocumentChunk>();

        for (int i = 0; i < chunks.Count; i++)
        {
            var embedding = await GenerateEmbeddingAsync(chunks[i]);

            var chunk = new DocumentChunk
            {
                DocumentId = documentId,
                Content = chunks[i],
                ChunkIndex = i,
                Embedding = embedding
            };

            documentChunks.Add(chunk);
        }

        _storage[documentId] = documentChunks;
    }

    public async Task<List<DocumentChunk>> SearchAsync(string query, int topK = 5, List<string>? documentIds = null)
    {
        var queryEmbedding = await GenerateEmbeddingAsync(query);

        var allChunks = documentIds == null
            ? _storage.Values.SelectMany(chunks => chunks).ToList()
            : _storage.Where(kvp => documentIds.Contains(kvp.Key))
                      .SelectMany(kvp => kvp.Value)
                      .ToList();

        if (allChunks.Count == 0)
        {
            return new List<DocumentChunk>();
        }

        var rankedChunks = allChunks
            .Select(chunk => new
            {
                Chunk = chunk,
                Similarity = CalculateCosineSimilarity(queryEmbedding, chunk.Embedding!)
            })
            .OrderByDescending(x => x.Similarity)
            .Take(topK)
            .Select(x => x.Chunk)
            .ToList();

        return rankedChunks;
    }

    public Task<List<string>> GetDocumentChunksAsync(string documentId)
    {
        if (_storage.TryGetValue(documentId, out var chunks))
        {
            return Task.FromResult(chunks.OrderBy(c => c.ChunkIndex)
                                         .Select(c => c.Content)
                                         .ToList());
        }

        return Task.FromResult(new List<string>());
    }

    public Task DeleteDocumentAsync(string documentId)
    {
        _storage.TryRemove(documentId, out _);
        return Task.CompletedTask;
    }

    public async Task<float[]> GenerateEmbeddingAsync(string text)
    {
        try
        {
            return await _llmService.GenerateEmbeddingAsync(text);
        }
        catch (NotSupportedException)
        {
            // Fallback to simple hash-based pseudo-embedding for providers without embedding support
            return GenerateSimpleEmbedding(text);
        }
    }

    private float CalculateCosineSimilarity(float[] a, float[] b)
    {
        if (a.Length != b.Length)
        {
            throw new ArgumentException("Vectors must have the same length");
        }

        float dotProduct = 0;
        float normA = 0;
        float normB = 0;

        for (int i = 0; i < a.Length; i++)
        {
            dotProduct += a[i] * b[i];
            normA += a[i] * a[i];
            normB += b[i] * b[i];
        }

        if (normA == 0 || normB == 0)
        {
            return 0;
        }

        return dotProduct / (MathF.Sqrt(normA) * MathF.Sqrt(normB));
    }

    private float[] GenerateSimpleEmbedding(string text)
    {
        // Simple fallback: create a basic embedding based on word frequencies
        // This is NOT production-ready, just a fallback for providers without embedding support
        var dimension = 384;
        var embedding = new float[dimension];
        var words = text.ToLower().Split(' ', StringSplitOptions.RemoveEmptyEntries);

        for (int i = 0; i < words.Length; i++)
        {
            var word = words[i];
            var hash = word.GetHashCode();
            var index = Math.Abs(hash % dimension);
            embedding[index] += 1.0f;
        }

        // Normalize
        var norm = MathF.Sqrt(embedding.Sum(x => x * x));
        if (norm > 0)
        {
            for (int i = 0; i < embedding.Length; i++)
            {
                embedding[i] /= norm;
            }
        }

        return embedding;
    }
}
