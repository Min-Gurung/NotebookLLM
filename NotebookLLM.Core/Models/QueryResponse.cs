namespace NotebookLLM.Core.Models;

public class QueryResponse
{
    public string Answer { get; set; } = string.Empty;
    public List<SourceReference> Sources { get; set; } = new();
}

public class SourceReference
{
    public string DocumentId { get; set; } = string.Empty;
    public string DocumentName { get; set; } = string.Empty;
    public string TextSnippet { get; set; } = string.Empty;
    public double RelevanceScore { get; set; }
}
