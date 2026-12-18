using Microsoft.EntityFrameworkCore;
using OllamaSharp;
using PromptVault.Api;
using PromptVault.Api.Data;
using PromptVault.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddSingleton(new OllamaApiClient(new HttpClient
{
    BaseAddress = new Uri(builder.Configuration["Ollama:Url"] ?? "http://localhost:11434"),
    Timeout = TimeSpan.FromMinutes(5)
}));
builder.Services.AddScoped<TagService>();
builder.Services.AddScoped<PromptService>();
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ExceptionHandler>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await SeedData.SeedAsync(db);
}

app.Run();
