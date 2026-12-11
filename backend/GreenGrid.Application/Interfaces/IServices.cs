using GreenGrid.Application.Common;
using GreenGrid.Application.DTOs;
using GreenGrid.Domain.Delegates;
using GreenGrid.Domain.Entities;
using GreenGrid.Domain.Enums;

namespace GreenGrid.Application.Interfaces;

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}

public interface IJwtTokenGenerator
{
    (string Token, DateTime ExpiresAtUtc) GenerateToken(AppUser user, int? customerId, int? engineerId);
}

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
    Task<string> ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default);
    Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default);
    Task<UserProfileDto> GetProfileAsync(int userId, CancellationToken cancellationToken = default);
    Task<UserProfileDto> UpdateProfileAsync(int userId, UpdateProfileRequest request, CancellationToken cancellationToken = default);
}

public interface IRebateCalculationService
{
    /// <summary>
    /// Evaluates Green Rebate eligibility dynamically via Func&lt;&gt; and calculates rebate via SolarRebateCalculatorDelegate.
    /// </summary>
    Task<(RebateEvaluationResult Result, int? RuleId)> EvaluateRebateAsync(
        decimal capacityKw,
        RoofDirection roofDirection,
        decimal grossInstallationCost,
        CancellationToken cancellationToken = default);

    RebateEvaluationResult EvaluateWithCustomDelegate(
        decimal capacityKw,
        RoofDirection roofDirection,
        decimal grossInstallationCost,
        SolarRebateCalculatorDelegate calculator,
        Func<decimal, RoofDirection, bool> eligibilityPredicate);
}

public interface IPostApprovalPipeline
{
    void ExecutePostApprovalActions(ApprovalEventContext context);
    void LogStatusTransition(string applicationNumber, ApplicationStatus oldStatus, ApplicationStatus newStatus);
}

public interface ISolarSavingsService
{
    SolarSavingsPredictionResponse PredictSavings(SolarSavingsPredictionRequest request);
}

public interface ISolarApplicationService
{
    Task<SolarRequestDto> CreateApplicationAsync(int userId, CreateSolarRequestDto request, CancellationToken cancellationToken = default);
    Task<SolarRequestDto> AttachDocumentAsync(int requestId, int userId, UserRole role, string documentPath, CancellationToken cancellationToken = default);
    Task<PagedResult<SolarRequestDto>> GetApplicationsAsync(int userId, UserRole role, SolarRequestFilterQuery filter, CancellationToken cancellationToken = default);
    Task<SolarRequestDto> GetApplicationByIdAsync(int id, int userId, UserRole role, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SolarRequestDto>> GetHighCapacityRequestsAsync(decimal minCapacityKw = 5m, CancellationToken cancellationToken = default);
    Task<SolarRequestDto> AllocateEngineerAsync(AllocateEngineerDto dto, int actorUserId, CancellationToken cancellationToken = default);
    Task<SolarRequestDto> TransitionStatusAsync(int id, UpdateApplicationStatusDto dto, int actorUserId, string actorEmail, CancellationToken cancellationToken = default);
    Task<SolarRequestDto> ApproveApplicationAsync(int id, int actorUserId, string actorEmail, CancellationToken cancellationToken = default);
    Task<SolarRequestDto> RejectApplicationAsync(int id, RejectApplicationDto dto, int actorUserId, string actorEmail, CancellationToken cancellationToken = default);
}

public interface IInspectionService
{
    Task<InspectionDto> ScheduleInspectionAsync(ScheduleInspectionDto dto, int actorUserId, CancellationToken cancellationToken = default);
    Task<PagedResult<InspectionDto>> GetInspectionsAsync(int userId, UserRole role, PaginationQuery query, CancellationToken cancellationToken = default);
    Task<InspectionDto> GetInspectionByIdAsync(int id, int userId, UserRole role, CancellationToken cancellationToken = default);
    Task<InspectionDto> UpdateStatusAsync(int id, UpdateInspectionStatusDto dto, int userId, UserRole role, CancellationToken cancellationToken = default);
    Task<InspectionDto> SubmitReportAsync(int id, SubmitInspectionReportDto dto, int userId, UserRole role, CancellationToken cancellationToken = default);
    Task<InspectionDto> AttachPhotoAsync(int id, string photoUrl, int userId, UserRole role, CancellationToken cancellationToken = default);
}

public interface IQuoteService
{
    Task<SolarQuoteDto> GenerateQuoteAsync(CreateSolarQuoteDto dto, int actorUserId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SolarQuoteDto>> GetQuotesAsync(int userId, UserRole role, int? solarRequestId = null, CancellationToken cancellationToken = default);
    Task<SolarQuoteDto> GetQuoteByIdAsync(int id, int userId, UserRole role, CancellationToken cancellationToken = default);
    Task<SolarQuoteDto> CustomerRespondToQuoteAsync(int id, bool accept, int customerUserId, CancellationToken cancellationToken = default);
}

public interface IPaymentGateway
{
    Task<GatewayChargeResult> ChargeAsync(string paymentReference, decimal amount, string currency, string paymentMethod, bool simulateFailure, CancellationToken cancellationToken = default);
}

public sealed record GatewayChargeResult(bool Success, string? TransactionId, string? FailureReason);

public interface IPaymentService
{
    Task<PaymentDto> ProcessPaymentAsync(int customerUserId, InitiatePaymentDto dto, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PaymentDto>> GetPaymentsAsync(int userId, UserRole role, CancellationToken cancellationToken = default);
    Task<PaymentReceiptDto> GetReceiptAsync(int paymentId, int userId, UserRole role, CancellationToken cancellationToken = default);
}

public interface IQrCodeService
{
    string GenerateSvg(string payload);
}

public interface IInstallationService
{
    Task<InstallationDto> ScheduleInstallationAsync(ScheduleInstallationDto dto, int actorUserId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<InstallationDto>> GetInstallationsAsync(int userId, UserRole role, CancellationToken cancellationToken = default);
    Task<InstallationDto> GetInstallationByIdAsync(int id, int userId, UserRole role, CancellationToken cancellationToken = default);
    Task<InstallationDto> UpdateProgressAsync(int id, UpdateInstallationProgressDto dto, int userId, UserRole role, CancellationToken cancellationToken = default);
    Task<InstallationDto?> VerifyByQrCodeAsync(string qrCode, CancellationToken cancellationToken = default);
}

public interface IEmailService
{
    Task SendEmailAsync(string toEmail, string subject, string htmlBody, CancellationToken cancellationToken = default);
    void QueueEmail(string toEmail, string subject, string htmlBody);
}

public interface IAiChatService
{
    Task<AiChatResponseDto> AskAsync(AiChatRequestDto request, int? userId, UserRole? role, CancellationToken cancellationToken = default);
    Task<string> ExplainQuoteAsync(SolarQuoteDto quote, CancellationToken cancellationToken = default);
    Task<KnowledgeDocumentDto> IngestDocumentAsync(CreateKnowledgeDocumentDto dto, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<KnowledgeDocumentDto>> GetKnowledgeDocumentsAsync(CancellationToken cancellationToken = default);
    Task EnsureSeedKnowledgeAsync(CancellationToken cancellationToken = default);
}

public interface ITextChunker
{
    IReadOnlyList<string> ChunkText(string text, int chunkSize = 600, int overlap = 120);
}

public interface IEmbeddingService
{
    Task<float[]> GenerateEmbeddingAsync(string text, CancellationToken cancellationToken = default);
    double CosineSimilarity(float[] a, float[] b);
}

public interface IDashboardService
{
    Task<AdminDashboardDto> GetAdminDashboardAsync(CancellationToken cancellationToken = default);
    Task<CustomerDashboardDto> GetCustomerDashboardAsync(int customerUserId, CancellationToken cancellationToken = default);
    Task<EngineerDashboardDto> GetEngineerDashboardAsync(int engineerUserId, CancellationToken cancellationToken = default);
    Task<StaffDashboardDto> GetStaffDashboardAsync(CancellationToken cancellationToken = default);
}

public interface IAdminManagementService
{
    Task<PagedResult<CustomerSummaryDto>> GetCustomersAsync(PaginationQuery query, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<EngineerSummaryDto>> GetEngineersAsync(CancellationToken cancellationToken = default);
    Task<EngineerSummaryDto> CreateEngineerAsync(CreateEngineerDto dto, CancellationToken cancellationToken = default);
    Task<EngineerSummaryDto> UpdateEngineerAvailabilityAsync(int engineerId, UpdateEngineerAvailabilityDto dto, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RebateRuleDto>> GetRebateRulesAsync(CancellationToken cancellationToken = default);
    Task<RebateRuleDto> CreateRebateRuleAsync(CreateRebateRuleDto dto, CancellationToken cancellationToken = default);
    Task<RebateRuleDto> ToggleRebateRuleAsync(int id, bool isActive, CancellationToken cancellationToken = default);
    Task<PagedResult<AuditLogDto>> GetAuditLogsAsync(PaginationQuery query, CancellationToken cancellationToken = default);
}

public interface INotificationService
{
    Task<IReadOnlyList<NotificationDto>> GetForUserAsync(int userId, CancellationToken cancellationToken = default);
    Task MarkAsReadAsync(int notificationId, int userId, CancellationToken cancellationToken = default);
    Task CreateNotificationAsync(int userId, string title, string message, NotificationType type, string? entityType = null, int? entityId = null, CancellationToken cancellationToken = default);
    Task<int> GenerateMaintenanceRemindersAsync(CancellationToken cancellationToken = default);
}
