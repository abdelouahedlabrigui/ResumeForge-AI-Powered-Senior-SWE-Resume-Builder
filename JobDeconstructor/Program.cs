using Microsoft.EntityFrameworkCore;
using JobDeconstructor.Models.Data;
using Microsoft.EntityFrameworkCore.Internal;
using JobDeconstructor.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews()
    .AddNewtonsoftJson(o =>
    {
        o.SerializerSettings.ReferenceLoopHandling = Newtonsoft.Json.ReferenceLoopHandling.Ignore;
    });

// - EF Core + SQL Server -
builder.Services.AddDbContext<AppDbContext>(opt => 
    opt.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// ── HTTP Clients ──────────────────────────────────────────────────────────
builder.Services.AddHttpClient("Groq", c => {
    c.BaseAddress = new Uri("https://api.groq.com/");
    c.Timeout = TimeSpan.FromSeconds(60);
});

builder.Services.AddHttpClient("Ollama", c => {
    var baseUrl = builder.Configuration["LLMSettings:OllamaBaseUrl"] ?? "http://localhost:11434";
    c.BaseAddress = new Uri(baseUrl);
    c.Timeout = TimeSpan.FromMinutes(10);  // Ollama can be slow on first call
});

builder.Services.AddHttpClient("JobSearchApi", c =>
{
    var baseUrl = builder.Configuration["JobSearchApi:BaseUrl"] ?? "http://127.0.0.1:8100/";
    c.BaseAddress = new Uri(baseUrl);
    c.Timeout = TimeSpan.FromSeconds(30);
});

builder.Services.AddHttpClient("ProjectsApi", c =>
{
    var baseUrl = builder.Configuration["ProjectsApi:BaseUrl"] ?? "http://10.42.0.243:8200/";
    c.BaseAddress = new Uri(baseUrl);
    c.Timeout = TimeSpan.FromSeconds(30);
});

// ── Services ──────────────────────────────────────────────────────────────
builder.Services.AddScoped<IGroqService, GroqService>();
builder.Services.AddScoped<IV2OllamaService, V2OllamaService>();
builder.Services.AddScoped<IPdfService, PdfService>();

// - Ollama HTTP client
builder.Services.AddHttpClient<OllamaService>(c =>
{
    c.Timeout = TimeSpan.FromMinutes(15);
});

// - Domain services -
builder.Services.AddScoped<OllamaService>();
builder.Services.AddScoped<JobAnalysisService>();
builder.Services.AddScoped<MatchScoringService>();
builder.Services.AddHttpClient<ITranslationService, TranslationService>(client =>
{
    client.Timeout = TimeSpan.FromHours(1);
});


// - Session (for storing active userId across requests) -
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(o => o.IdleTimeout = TimeSpan.FromHours(2));

var app = builder.Build();

// - Auto-migrate on startup (dev-friendly) -
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.MapStaticAssets();
app.UseRouting();
app.UseSession();
app.UseAuthorization();


app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
