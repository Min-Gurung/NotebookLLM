namespace NotebookLLM.Core.Models;

public class QueryRequest
{
    public string Question { get; set; } = string.Empty;
    public List<string>? DocumentIds { get; set; }
}
