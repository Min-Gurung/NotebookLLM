using NotebookLLM.Core.Interfaces;
using NotebookLLM.Core.Models;
using NotebookLLM.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Configure LLM Provider Settings
var llmSettings = builder.Configuration.GetSection("LLMProvider").Get<LLMProviderSettings>()
    ?? throw new InvalidOperationException("LLM Provider settings are not configured");

// Register services
builder.Services.AddSingleton<IDocumentProcessor, DocumentProcessor>();
builder.Services.AddSingleton<IDocumentRepository, DocumentRepository>();
builder.Services.AddSingleton<ILLMService>(sp => new LLMService(llmSettings));
builder.Services.AddSingleton<IVectorStore>(sp =>
{
    var llmService = sp.GetRequiredService<ILLMService>();
    return new VectorStore(llmService);
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
