namespace NotebookLLM.Core.Interfaces;

public interface ILLMService
{
    Task<string> GenerateAnswerAsync(string question, string context);
    Task<string> GenerateSummaryAsync(string text);
    Task<float[]> GenerateEmbeddingAsync(string text);
}
