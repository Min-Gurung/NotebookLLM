# NotebookLLM - AI-Powered Document Analysis

A NotebookLLM-inspired web application built with ASP.NET Core MVC that allows you to upload documents, chat with AI about their content, and generate summaries using advanced language models.

## Features

- **Document Upload & Processing**: Upload TXT, PDF, and DOCX files
- **AI-Powered Chat**: Ask questions about your documents and get intelligent answers
- **Document Summarization**: Generate AI summaries of your documents
- **RAG Technology**: Uses Retrieval-Augmented Generation for accurate, context-aware responses
- **Multi-Provider LLM Support**: Works with OpenAI, Azure OpenAI, and Ollama (local models)
- **Source Attribution**: See which parts of your documents were used to answer questions

## Architecture

The application follows Clean Architecture principles with three main layers:

- **NotebookLLM.Core**: Domain models and interfaces
- **NotebookLLM.Services**: Business logic and service implementations
- **NotebookLLM.Web**: ASP.NET Core MVC application

### Technologies Used

- **.NET 8**: Latest .NET framework
- **ASP.NET Core MVC**: Web framework with Razor views
- **Microsoft Semantic Kernel**: LLM orchestration and integration
- **iText7**: PDF text extraction
- **DocumentFormat.OpenXml**: DOCX text extraction
- **In-Memory Vector Store**: Simple vector database for RAG

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- An API key from one of the following:
  - [OpenAI API Key](https://platform.openai.com/api-keys)
  - [Azure OpenAI Service](https://azure.microsoft.com/en-us/products/ai-services/openai-service)
  - [Ollama](https://ollama.ai/) (for local models, no API key needed)

## Setup Instructions

### 1. Clone the Repository

```bash
cd NotebookLLM.Web
```

### 2. Configure LLM Provider

Edit `appsettings.json` and configure your LLM provider:

#### Option A: OpenAI

```json
{
  "LLMProvider": {
    "Provider": "OpenAI",
    "ApiKey": "sk-your-openai-api-key-here",
    "Model": "gpt-3.5-turbo",
    "Endpoint": "",
    "DeploymentName": ""
  }
}
```

#### Option B: Azure OpenAI

```json
{
  "LLMProvider": {
    "Provider": "AzureOpenAI",
    "ApiKey": "your-azure-openai-key",
    "Endpoint": "https://your-resource.openai.azure.com/",
    "DeploymentName": "your-deployment-name",
    "Model": "gpt-35-turbo"
  }
}
```

#### Option C: Ollama (Local)

First, install and run Ollama:

```bash
# Install Ollama from https://ollama.ai/
# Pull a model (e.g., llama2)
ollama pull llama2
ollama serve
```

Then configure:

```json
{
  "LLMProvider": {
    "Provider": "Ollama",
    "Endpoint": "http://localhost:11434",
    "Model": "llama2",
    "ApiKey": "",
    "DeploymentName": ""
  }
}
```

### 3. Build and Run

```bash
dotnet restore
dotnet build
dotnet run --project NotebookLLM.Web
```

The application will start at `https://localhost:5001` (or the port shown in the console).

## Usage

### 1. Upload Documents

1. Navigate to **Documents** page
2. Click **Upload Document** and select a file (TXT, PDF, or DOCX)
3. The system will automatically:
   - Extract text from the document
   - Split it into chunks
   - Generate embeddings for semantic search

### 2. Generate Summaries

1. On the **Documents** page, click **Summarize** on any document
2. The AI will analyze the document and generate a comprehensive summary
3. The summary will be displayed in a modal and saved to the document

### 3. Chat with Documents

1. Navigate to **Chat** page
2. (Optional) Select specific documents to query, or leave all unchecked to search all documents
3. Type your question in the chat box
4. Press **Send** or hit **Enter**
5. The AI will:
   - Search for relevant content in your documents
   - Generate an answer based on the context
   - Show source references from your documents

## Project Structure

```
NotebookLLM.Web/
├── Controllers/
│   ├── DocumentsController.cs    # Handles document operations
│   ├── ChatController.cs          # Handles chat queries
│   └── HomeController.cs          # Home page
├── Views/
│   ├── Documents/
│   │   └── Index.cshtml           # Document management UI
│   ├── Chat/
│   │   └── Index.cshtml           # Chat interface
│   ├── Home/
│   │   └── Index.cshtml           # Landing page
│   └── Shared/
│       └── _Layout.cshtml         # Main layout
├── NotebookLLM.Core/
│   ├── Models/                    # Domain models
│   └── Interfaces/                # Service interfaces
├── NotebookLLM.Services/
│   ├── DocumentProcessor.cs       # Text extraction
│   ├── LLMService.cs              # LLM integration
│   ├── VectorStore.cs             # RAG implementation
│   └── DocumentRepository.cs      # Document storage
├── Program.cs                     # Application startup
└── appsettings.json              # Configuration

```

## How It Works

### RAG (Retrieval-Augmented Generation)

1. **Document Processing**: When you upload a document, it's split into chunks (~1000 characters)
2. **Embedding Generation**: Each chunk is converted to a vector embedding
3. **Vector Storage**: Embeddings are stored in an in-memory vector database
4. **Query Processing**: When you ask a question:
   - Your question is converted to an embedding
   - Similar chunks are found using cosine similarity
   - Top 5 most relevant chunks are retrieved
5. **Answer Generation**: The LLM generates an answer using the retrieved chunks as context

## Customization

### Adjust Chunk Size

In `NotebookLLM.Services/DocumentProcessor.cs`:

```csharp
public List<string> CreateChunks(string text, int chunkSize = 1000, int overlap = 200)
```

### Change Number of Retrieved Chunks

In `NotebookLLM.Web/Controllers/ChatController.cs`:

```csharp
var relevantChunks = await _vectorStore.SearchAsync(
    request.Question,
    topK: 5,  // Change this value
    documentIds: request.DocumentIds
);
```

### Switch LLM Models

Update `appsettings.json`:

```json
{
  "LLMProvider": {
    "Model": "gpt-4"  // or "gpt-4-turbo", "gpt-3.5-turbo", etc.
  }
}
```

## Troubleshooting

### "API key is required" Error

Make sure you've configured your API key correctly in `appsettings.json`.

### PDF/DOCX Not Processing

Ensure the iText7 and DocumentFormat.OpenXml packages are properly installed:

```bash
dotnet restore
```

### Ollama Connection Issues

Make sure Ollama is running:

```bash
ollama serve
```

And check that the endpoint in `appsettings.json` matches Ollama's URL (default: `http://localhost:11434`).

### Embedding Not Supported

If using Ollama, the system will fall back to a simple hash-based embedding. For production use, consider using OpenAI or Azure OpenAI for better embeddings.

## Limitations

- **In-Memory Storage**: Documents and embeddings are stored in memory and will be lost when the application restarts. For production, consider implementing persistent storage (SQL Server, PostgreSQL, etc.)
- **Simple Vector Store**: The current vector store is basic. For production, consider using Pinecone, Weaviate, or Azure AI Search
- **No Authentication**: This demo doesn't include user authentication. Add authentication for production use
- **File Size Limits**: Very large documents may cause performance issues

## Future Enhancements

- [ ] Add persistent database storage (Entity Framework Core)
- [ ] Implement professional vector database (Pinecone, Weaviate)
- [ ] Add user authentication and authorization
- [ ] Support more file formats (HTML, Markdown, Excel)
- [ ] Add document versioning
- [ ] Implement chat history
- [ ] Add export functionality for answers
- [ ] Support for images and tables in PDFs
- [ ] Multi-language support

## License

This project is open source and available under the MIT License.

## Contributing

Contributions are welcome! Please feel free to submit a Pull Request.

## Support

For issues and questions, please open an issue on GitHub.

---

Built with ASP.NET Core MVC and Microsoft Semantic Kernel
