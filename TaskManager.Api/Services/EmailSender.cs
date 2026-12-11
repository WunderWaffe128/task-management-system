using System.Net;
using System.Net.Mail;
using System.Net.Http.Json;
using Microsoft.Extensions.Options;

namespace TaskManager.Api.Services;

public sealed class EmailOptions
{
    public string Provider { get; set; } = "Smtp";
    public string ApiKey { get; set; } = string.Empty;
    public string ApiEndpoint { get; set; } = "https://api.brevo.com/v3/smtp/email";
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public bool EnableSsl { get; set; } = true;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FromEmail { get; set; } = string.Empty;
    public string FromName { get; set; } = "TaskManager";
}

public interface IEmailSender
{
    bool IsConfigured { get; }
    Task SendPasswordResetCodeAsync(string recipientEmail, string recipientName, string code);
    Task SendTaskAssignedAsync(string recipientEmail, string recipientName, string taskTitle, string projectTitle, DateTime deadline, string priority);
}

public sealed class SmtpEmailSender : IEmailSender
{
    private readonly EmailOptions _options;
    private readonly HttpClient _httpClient;

    public SmtpEmailSender(IOptions<EmailOptions> options, HttpClient httpClient)
    {
        _options = options.Value;
        _httpClient = httpClient;
    }

    public bool IsConfigured => _options.Provider.Equals("Brevo", StringComparison.OrdinalIgnoreCase)
        ? !string.IsNullOrWhiteSpace(_options.ApiKey) && !string.IsNullOrWhiteSpace(_options.FromEmail)
        : !string.IsNullOrWhiteSpace(_options.Host)
          && !string.IsNullOrWhiteSpace(_options.FromEmail)
          && !string.IsNullOrWhiteSpace(_options.Username)
          && !string.IsNullOrWhiteSpace(_options.Password);

    public async Task SendPasswordResetCodeAsync(string recipientEmail, string recipientName, string code)
    {
        var subject = "Код восстановления TaskManager";
        var html = $"""
            <div style="font-family:Segoe UI,Arial,sans-serif;max-width:560px;margin:auto;color:#172033">
              <h2>Восстановление пароля</h2>
              <p>Здравствуйте, {WebUtility.HtmlEncode(recipientName)}.</p>
              <p>Ваш одноразовый код:</p>
              <div style="font-size:32px;font-weight:800;letter-spacing:8px;padding:18px 22px;background:#eef2ff;border-radius:12px;display:inline-block">{code}</div>
              <p>Код действует 10 минут. Если вы не запрашивали восстановление, просто проигнорируйте письмо.</p>
            </div>
            """;

        await SendEmailAsync(recipientEmail, recipientName, subject, html);
    }

    public Task SendTaskAssignedAsync(string recipientEmail, string recipientName, string taskTitle, string projectTitle, DateTime deadline, string priority)
    {
        var safeName = WebUtility.HtmlEncode(recipientName);
        var safeTask = WebUtility.HtmlEncode(taskTitle);
        var safeProject = WebUtility.HtmlEncode(projectTitle);
        var safePriority = WebUtility.HtmlEncode(priority);
        var html = $"""
            <div style="font-family:Segoe UI,Arial,sans-serif;max-width:580px;margin:auto;color:#172033">
              <div style="height:5px;border-radius:8px;background:#6366f1"></div>
              <h2>Вам назначена новая задача</h2>
              <p>Здравствуйте, {safeName}.</p>
              <div style="padding:18px;border:1px solid #e6e8ef;border-radius:14px;background:#f8f9ff">
                <h3 style="margin:0 0 8px">{safeTask}</h3>
                <p style="margin:5px 0"><b>Проект:</b> {safeProject}</p>
                <p style="margin:5px 0"><b>Срок:</b> {deadline:dd.MM.yyyy}</p>
                <p style="margin:5px 0"><b>Приоритет:</b> {safePriority}</p>
              </div>
              <p>Откройте TaskManager, чтобы посмотреть описание и подзадачи.</p>
            </div>
            """;
        return SendEmailAsync(recipientEmail, recipientName, $"Новая задача: {taskTitle}", html);
    }

    private async Task SendEmailAsync(string recipientEmail, string recipientName, string subject, string html)
    {
        if (_options.Provider.Equals("Brevo", StringComparison.OrdinalIgnoreCase))
        {
            await SendWithBrevo(recipientEmail, recipientName, subject, html);
            return;
        }

        if (string.IsNullOrWhiteSpace(_options.Host)
            || string.IsNullOrWhiteSpace(_options.FromEmail)
            || string.IsNullOrWhiteSpace(_options.Username)
            || string.IsNullOrWhiteSpace(_options.Password))
        {
            throw new InvalidOperationException("SMTP не настроен полностью. Отсутствует пароль приложения почты.");
        }

        using var message = new MailMessage
        {
            From = new MailAddress(_options.FromEmail, _options.FromName),
            Subject = subject,
            Body = html,
            IsBodyHtml = true
        };
        message.To.Add(new MailAddress(recipientEmail, recipientName));

        using var client = new SmtpClient(_options.Host, _options.Port)
        {
            EnableSsl = _options.EnableSsl,
            Credentials = new NetworkCredential(_options.Username, _options.Password)
        };
        await client.SendMailAsync(message);
    }

    private async Task SendWithBrevo(string recipientEmail, string recipientName, string subject, string html)
    {
        if (string.IsNullOrWhiteSpace(_options.ApiKey) || string.IsNullOrWhiteSpace(_options.FromEmail))
            throw new InvalidOperationException("Brevo не настроен: отсутствует API-ключ или адрес отправителя.");
        using var request = new HttpRequestMessage(HttpMethod.Post, _options.ApiEndpoint);
        request.Headers.Add("api-key", _options.ApiKey);
        request.Content = JsonContent.Create(new
        {
            sender = new { name = _options.FromName, email = _options.FromEmail },
            to = new[] { new { email = recipientEmail, name = recipientName } },
            subject,
            htmlContent = html
        });
        using var response = await _httpClient.SendAsync(request);
        var responseBody = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"Brevo вернул {(int)response.StatusCode}: {responseBody}");
    }
}
