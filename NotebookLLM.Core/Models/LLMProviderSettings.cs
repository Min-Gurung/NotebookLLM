namespace NotebookLLM.Core.Models;

public class LLMProviderSettings
{
    public string Provider { get; set; } = "OpenAI"; // OpenAI, AzureOpenAI, Ollama
    public string? ApiKey { get; set; }
    public string? Endpoint { get; set; }
    public string Model { get; set; } = "gpt-3.5-turbo";
    public string? DeploymentName { get; set; } // For Azure OpenAI
}
