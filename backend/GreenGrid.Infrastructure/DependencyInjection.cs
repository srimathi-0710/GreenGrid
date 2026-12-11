using GreenGrid.Application.Interfaces;
using GreenGrid.Application.Services;
using GreenGrid.Domain.Interfaces;
using GreenGrid.Infrastructure.AI;
using GreenGrid.Infrastructure.Notifications;
using GreenGrid.Infrastructure.Payments;
using GreenGrid.Infrastructure.Persistence;
using GreenGrid.Infrastructure.Persistence.Repositories;
using GreenGrid.Infrastructure.Security;
using GreenGrid.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GreenGrid.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddGreenGridInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? Environment.GetEnvironmentVariable("GREENGRID_CONNECTION_STRING")
            ?? "Server=(localdb)\\MSSQLLocalDB;Database=GreenGridSolarDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";

        services.AddDbContext<GreenGridDbContext>(options =>
            options.UseSqlServer(connectionString));

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<ISolarSqlReportService, SolarSqlReportService>();

        // Security
        services.AddSingleton<IPasswordHasher, BcryptPasswordHasher>();
        services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();

        // Application Services
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IRebateCalculationService, RebateCalculationService>();
        services.AddScoped<IPostApprovalPipeline, PostApprovalPipeline>();
        services.AddScoped<ISolarSavingsService, SolarSavingsService>();
        services.AddScoped<ISolarApplicationService, SolarApplicationService>();
        services.AddScoped<IInspectionService, InspectionService>();
        services.AddScoped<IQuoteService, QuoteService>();
        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<IInstallationService, InstallationService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IAdminManagementService, AdminManagementService>();
        services.AddScoped<INotificationService, NotificationService>();

        // Payment, Email, QR
        services.AddScoped<IPaymentGateway, DummyPaymentGateway>();
        services.AddSingleton<IQrCodeService, QrCodeService>();
        services.AddSingleton<EmailBackgroundQueue>();
        services.AddSingleton<IEmailService, EmailService>();
        services.AddHostedService<EmailBackgroundWorker>();

        // AI & RAG
        services.AddHttpClient("GeminiClient", client =>
        {
            client.Timeout = TimeSpan.FromSeconds(30);
        });
        services.AddSingleton<ITextChunker, TextChunker>();
        services.AddScoped<IEmbeddingService, GeminiEmbeddingService>();
        services.AddScoped<IAiChatService, AiChatService>();

        return services;
    }
}
