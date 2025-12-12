using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;
using Microsoft.SemanticKernel.Embeddings;
using NotebookLLM.Core.Interfaces;
using NotebookLLM.Core.Models;

namespace NotebookLLM.Services;

public class LLMService : ILLMService
{
    private readonly Kernel _kernel;
    private readonly IChatCompletionService _chatService;
    private readonly ITextEmbeddingGenerationService _embeddingService;

    public LLMService(LLMProviderSettings settings)
    {
        var builder = Kernel.CreateBuilder();

        switch (settings.Provider.ToLower())
        {
            case "openai":
                if (string.IsNullOrEmpty(settings.ApiKey))
                    throw new ArgumentException("OpenAI API key is required");

                builder.AddOpenAIChatCompletion(
                    modelId: settings.Model,
                    apiKey: settings.ApiKey
                );
                builder.AddOpenAITextEmbeddingGeneration(
                    modelId: "text-embedding-ada-002",
                    apiKey: settings.ApiKey
                );
                break;

            case "azureopenai":
                if (string.IsNullOrEmpty(settings.ApiKey) ||
                    string.IsNullOrEmpty(settings.Endpoint) ||
                    string.IsNullOrEmpty(settings.DeploymentName))
                    throw new ArgumentException("Azure OpenAI requires ApiKey, Endpoint, and DeploymentName");

                builder.AddAzureOpenAIChatCompletion(
                    deploymentName: settings.DeploymentName,
                    endpoint: settings.Endpoint,
                    apiKey: settings.ApiKey
                );
                builder.AddAzureOpenAITextEmbeddingGeneration(
                    deploymentName: "text-embedding-ada-002",
                    endpoint: settings.Endpoint,
                    apiKey: settings.ApiKey
                );
                break;

            case "ollama":
                if (string.IsNullOrEmpty(settings.Endpoint))
                    throw new ArgumentException("Ollama endpoint is required");

                // Create HttpClient with longer timeout for Ollama (first request loads model into memory)
                var httpClient = new HttpClient();
                httpClient.Timeout = TimeSpan.FromMinutes(5); // 5 minute timeout for Ollama

                builder.AddOpenAIChatCompletion(
                    modelId: settings.Model,
                    endpoint: new Uri(settings.Endpoint),
                    apiKey: "not-needed", // Ollama doesn't require an API key
                    httpClient: httpClient
                );
                break;

            default:
                throw new ArgumentException($"Unsupported LLM provider: {settings.Provider}");
        }

        _kernel = builder.Build();
        _chatService = _kernel.GetRequiredService<IChatCompletionService>();

        // Embedding service might not be available for all providers
        try
        {
            _embeddingService = _kernel.GetRequiredService<ITextEmbeddingGenerationService>();
        }
        catch
        {
            // For providers without embedding support, we'll handle this in GenerateEmbeddingAsync
        }
    }

    public async Task<string> GenerateAnswerAsync(string question, string context)
    {
        var prompt = $@"You are a helpful AI assistant that answers questions based on the provided context.

Context:
{context}

Question: {question}

Please provide a clear and concise answer based on the context above. If the answer cannot be found in the context, say so.

Answer:";

        var chatHistory = new ChatHistory();
        chatHistory.AddUserMessage(prompt);

        var response = await _chatService.GetChatMessageContentAsync(chatHistory);
        return response.Content ?? "Unable to generate answer.";
    }

    public async Task<string> GenerateSummaryAsync(string text)
    {
        // Truncate text if too long (most models have token limits)
        var maxLength = 8000; // Rough character limit
        if (text.Length > maxLength)
        {
            text = text.Substring(0, maxLength) + "...";
        }

        var prompt = $@"Please provide a comprehensive summary of the following document.
Include the main topics, key points, and important conclusions.

Document:
{text}

Summary:";

        var chatHistory = new ChatHistory();
        chatHistory.AddUserMessage(prompt);

        var response = await _chatService.GetChatMessageContentAsync(chatHistory);
        return response.Content ?? "Unable to generate summary.";
    }

    public async Task<float[]> GenerateEmbeddingAsync(string text)
    {
        if (_embeddingService == null)
        {
            throw new NotSupportedException("Embedding generation is not supported for this provider");
        }

        var embeddings = await _embeddingService.GenerateEmbeddingAsync(text);
        return embeddings.ToArray();
    }
}
