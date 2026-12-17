using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using TaskManager.Api.DTOs;

namespace TaskManager.Api.Services;

public sealed class GroqOptions
{
    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = "openai/gpt-oss-20b";
    public string Endpoint { get; set; } = "https://api.groq.com/openai/v1/chat/completions";
}

public sealed record AiCandidate(int Id, string Name, string? Skills, int ActiveTasks);

public interface IGroqService
{
    Task<AiProjectSuggestion> SuggestProjectAsync(string topic, string model, string style, CancellationToken cancellationToken);
    Task<AiTaskSuggestion> SuggestTaskAsync(string topic, IReadOnlyList<AiCandidate> candidates, string model, string style, CancellationToken cancellationToken);
}

public sealed class GroqService(HttpClient httpClient, IOptions<GroqOptions> options) : IGroqService
{
    private readonly GroqOptions _options = options.Value;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    public Task<AiProjectSuggestion> SuggestProjectAsync(string topic, string model, string style, CancellationToken cancellationToken)
    {
        var today = DateTime.UtcNow.ToString("yyyy-MM-dd");
        var prompt = $"""
            Сегодня {today}. Сформируй реалистичный проект по теме: {topic}
            Верни только JSON: title, description, status, startDate, deadline, color, milestones.
            status всегда Planning. Даты в YYYY-MM-DD, color в формате #RRGGBB.
            milestones — массив из 3-6 коротких строк. Срок должен быть реалистичным и не раньше даты начала.
            """;
        return CompleteJsonAsync<AiProjectSuggestion>(prompt, model, style, cancellationToken);
    }

    public Task<AiTaskSuggestion> SuggestTaskAsync(
        string topic,
        IReadOnlyList<AiCandidate> candidates,
        string model,
        string style,
        CancellationToken cancellationToken)
    {
        var people = candidates.Count == 0
            ? "Нет доступных исполнителей. assigneeId и assigneeName должны быть null."
            : JsonSerializer.Serialize(candidates, JsonOptions);
        var today = DateTime.UtcNow.ToString("yyyy-MM-dd");
        var prompt = $"""
            Сегодня {today}. Подготовь задачу по теме: {topic}
            Доступные сотрудники (учти навыки и меньшее число ActiveTasks): {people}
            Верни только JSON: title, description, priority, deadline, estimatedHours, assigneeId, assigneeName, subTasks.
            priority только Low, Medium, High или Critical. deadline в YYYY-MM-DD.
            subTasks — 2-6 объектов с title, description, estimatedHours. Часы должны быть положительными.
            Выбирай assigneeId только из переданного списка, ничего не выдумывай.
            """;
        return CompleteJsonAsync<AiTaskSuggestion>(prompt, model, style, cancellationToken);
    }

    private async Task<T> CompleteJsonAsync<T>(string prompt, string model, string style, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_options.ApiKey))
            throw new InvalidOperationException("Groq API key не настроен.");

        using var request = new HttpRequestMessage(HttpMethod.Post, _options.Endpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);
        request.Content = JsonContent.Create(new
        {
            model = string.IsNullOrWhiteSpace(model) ? _options.Model : model,
            temperature = style == "Detailed" ? 0.45 : style == "Concise" ? 0.15 : 0.25,
            response_format = new { type = "json_object" },
            messages = new object[]
            {
                new { role = "system", content = $"Ты встроенный помощник TaskManager. Отвечай валидным JSON без markdown и пояснений. Стиль: {StyleInstruction(style)}" },
                new { role = "user", content = prompt }
            }
        });

        using var response = await httpClient.SendAsync(request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"Groq вернул {(int)response.StatusCode}: {body}");

        using var document = JsonDocument.Parse(body);
        var content = document.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString();
        return JsonSerializer.Deserialize<T>(content ?? "{}", JsonOptions)
            ?? throw new JsonException("Groq вернул пустой результат.");
    }

    private static string StyleInstruction(string style) => style switch
    {
        "Concise" => "кратко, только необходимое, короткие описания",
        "Detailed" => "подробно, с реалистичными этапами и полноценными описаниями",
        _ => "сбалансированно, ясно и без лишней воды"
    };
}
