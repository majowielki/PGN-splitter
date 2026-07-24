using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using PgnSplitter.Domain.Randomization;
using PgnSplitter.Interfaces;
using PgnSplitter.Middleware;
using PgnSplitter.Models.Dto;
using PgnSplitter.Services;

var builder = WebApplication.CreateBuilder(args);

// Kontrolery + serializacja: enumy jako stringi ("White"/"Black"), żeby kontrakt
// z frontendem był czytelny i odporny na zmianę kolejności wartości enuma.
builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Błędy walidacji wejścia formatujemy tym samym kontraktem co resztę (ApiResponse),
// żeby frontend miał jeden kształt odpowiedzi do obsługi.
builder.Services.Configure<ApiBehaviorOptions>(options =>
    options.InvalidModelStateResponseFactory = context =>
    {
        var errors = context.ModelState
            .Where(entry => entry.Value?.Errors.Count > 0)
            .SelectMany(entry => entry.Value!.Errors.Select(e => e.ErrorMessage))
            .Where(message => !string.IsNullOrEmpty(message))
            .ToList();

        if (errors.Count == 0)
        {
            errors.Add("Nieprawidłowe żądanie.");
        }

        var response = ApiResponse<object>.ValidationError(errors, correlationId: context.HttpContext.TraceIdentifier);
        return new BadRequestObjectResult(response);
    });

// Domena jest bezstanowa (brak DbContextu / stanu per-request) → Singleton.
builder.Services.AddSingleton<IShuffleProvider, FisherYatesShuffleProvider>();
builder.Services.AddSingleton<IPgnSplitService, PgnSplitService>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// CORS tylko dla dev origin Vite. Narzędzie lokalne — origimy z konfiguracji,
// z rozsądnym fallbackiem na domyślny port Vite.
const string DevCorsPolicy = "DevCors";
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? ["http://localhost:5173", "http://127.0.0.1:5173"];
builder.Services.AddCors(options =>
    options.AddPolicy(DevCorsPolicy, policy =>
        policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

// Globalna obsługa wyjątków jako pierwsza, żeby objąć cały pipeline.
app.UseMiddleware<GlobalExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors(DevCorsPolicy);
app.MapControllers();

app.Run();

/// <summary>Punkt wejścia udostępniony testom integracyjnym (WebApplicationFactory).</summary>
public partial class Program;
