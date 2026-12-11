using System.Net;
using System.Net.Mail;
using System.Threading.Channels;
using GreenGrid.Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace GreenGrid.Infrastructure.Notifications;

public sealed record QueuedEmail(string ToEmail, string Subject, string HtmlBody);

public class EmailBackgroundQueue
{
    private readonly Channel<QueuedEmail> _channel = Channel.CreateUnbounded<QueuedEmail>();

    public void Enqueue(QueuedEmail email) => _channel.Writer.TryWrite(email);
    public IAsyncEnumerable<QueuedEmail> ReadAllAsync(CancellationToken ct) => _channel.Reader.ReadAllAsync(ct);
}

public class EmailService : IEmailService
{
    private readonly IConfiguration _configuration;
    private readonly EmailBackgroundQueue _queue;
    private readonly ILogger<EmailService> _logger;

    public EmailService(
        IConfiguration configuration,
        EmailBackgroundQueue queue,
        ILogger<EmailService> logger)
    {
        _configuration = configuration;
        _queue = queue;
        _logger = logger;
    }

    public void QueueEmail(string toEmail, string subject, string htmlBody)
    {
        if (string.IsNullOrWhiteSpace(toEmail))
        {
            return;
        }

        _queue.Enqueue(new QueuedEmail(toEmail, subject, htmlBody));
    }

    public async Task SendEmailAsync(string toEmail, string subject, string htmlBody, CancellationToken cancellationToken = default)
    {
        var enabled = bool.TryParse(_configuration["EmailSettings:Enabled"], out var isEnabled) && isEnabled;
        if (!enabled)
        {
            _logger.LogInformation("[Email-DevLog] To: {ToEmail} | Subject: {Subject}", toEmail, subject);
            return;
        }

        var host = _configuration["EmailSettings:SmtpHost"] ?? "localhost";
        var port = int.TryParse(_configuration["EmailSettings:SmtpPort"], out var p) ? p : 587;
        var fromEmail = _configuration["EmailSettings:FromEmail"] ?? "noreply@greengridsolar.local";
        var fromName = _configuration["EmailSettings:FromName"] ?? "GreenGrid Solar";
        var enableSsl = bool.TryParse(_configuration["EmailSettings:EnableSsl"], out var ssl) && ssl;
        var username = Environment.GetEnvironmentVariable("GREENGRID_SMTP_USER") ?? _configuration["EmailSettings:Username"];
        var password = Environment.GetEnvironmentVariable("GREENGRID_SMTP_PASSWORD") ?? _configuration["EmailSettings:Password"];

        using var message = new MailMessage
        {
            From = new MailAddress(fromEmail, fromName),
            Subject = subject,
            Body = htmlBody,
            IsBodyHtml = true
        };
        message.To.Add(toEmail);

        using var client = new SmtpClient(host, port)
        {
            EnableSsl = enableSsl
        };

        if (!string.IsNullOrWhiteSpace(username) && !string.IsNullOrWhiteSpace(password))
        {
            client.Credentials = new NetworkCredential(username, password);
        }

        await client.SendMailAsync(message, cancellationToken);
        _logger.LogInformation("Sent email to {ToEmail}: {Subject}", toEmail, subject);
    }
}

public class EmailBackgroundWorker : BackgroundService
{
    private readonly EmailBackgroundQueue _queue;
    private readonly IEmailService _emailService;
    private readonly ILogger<EmailBackgroundWorker> _logger;

    public EmailBackgroundWorker(
        EmailBackgroundQueue queue,
        IEmailService emailService,
        ILogger<EmailBackgroundWorker> logger)
    {
        _queue = queue;
        _emailService = emailService;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await foreach (var email in _queue.ReadAllAsync(stoppingToken))
            {
                try
                {
                    await _emailService.SendEmailAsync(email.ToEmail, email.Subject, email.HtmlBody, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to dispatch queued email to {ToEmail}", email.ToEmail);
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Graceful shutdown
        }
    }
}
