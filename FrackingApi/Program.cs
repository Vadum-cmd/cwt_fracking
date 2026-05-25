using FrackingApi.Services;
using FrackingApi.Session;
using System.Text.Json;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

// CORS — дозволяємо React dev server
builder.Services.AddCors(options =>
{
    options.AddPolicy("ReactApp", policy =>
    {
        policy.WithOrigins("https://localhost:5173", "http://localhost:5173", "http://localhost:3000")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

// Контролери з camelCase JSON
builder.Services.AddControllers()
    .AddJsonOptions(opts =>
    {
        opts.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        opts.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
    });

// Збільшуємо ліміт для завантаження файлів (100 MB)
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 100 * 1024 * 1024;
});

// In-memory cache для сесій
builder.Services.AddMemoryCache();

// Сервіси
builder.Services.AddSingleton<WellDataSession>();
builder.Services.AddSingleton<WellDataExtractService>();

var app = builder.Build();

app.UseHttpsRedirection();
app.UseCors("ReactApp");
app.MapControllers();

app.Run();
