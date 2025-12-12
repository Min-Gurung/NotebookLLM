namespace NotebookLLM.Core.Interfaces;

public interface IDocumentProcessor
{
    Task<string> ExtractTextAsync(string filePath);
    List<string> CreateChunks(string text, int chunkSize = 1000, int overlap = 200);
}
