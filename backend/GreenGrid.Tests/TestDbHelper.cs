using GreenGrid.Application.Interfaces;
using GreenGrid.Domain.Interfaces;
using GreenGrid.Infrastructure.Persistence;
using GreenGrid.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace GreenGrid.Tests;

public static class TestDbHelper
{
    public static (GreenGridDbContext Context, IUnitOfWork UnitOfWork) CreateInMemory(string? dbName = null)
    {
        var options = new DbContextOptionsBuilder<GreenGridDbContext>()
            .UseInMemoryDatabase(dbName ?? Guid.NewGuid().ToString("N"))
            .Options;

        var context = new GreenGridDbContext(options);
        return (context, new UnitOfWork(context));
    }
}

public sealed class FakeEmailService : IEmailService
{
    public List<(string To, string Subject, string Body)> SentEmails { get; } = new();

    public Task SendEmailAsync(string toEmail, string subject, string htmlBody, CancellationToken cancellationToken = default)
    {
        SentEmails.Add((toEmail, subject, htmlBody));
        return Task.CompletedTask;
    }

    public void QueueEmail(string toEmail, string subject, string htmlBody)
    {
        SentEmails.Add((toEmail, subject, htmlBody));
    }
}
