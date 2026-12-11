using GreenGrid.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GreenGrid.Infrastructure.Persistence.Configurations;

public class AppUserConfiguration : IEntityTypeConfiguration<AppUser>
{
    public void Configure(EntityTypeBuilder<AppUser> builder)
    {
        builder.ToTable("Users");
        builder.HasKey(u => u.Id);
        builder.HasIndex(u => u.Email).IsUnique();
        builder.HasIndex(u => u.Role);
        builder.Property(u => u.FullName).IsRequired().HasMaxLength(120);
        builder.Property(u => u.Email).IsRequired().HasMaxLength(180);
        builder.Property(u => u.PhoneNumber).HasMaxLength(25);
        builder.Property(u => u.PasswordHash).IsRequired().HasMaxLength(500);
        builder.Property(u => u.Role).HasConversion<int>();
    }
}

public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("Customers");
        builder.HasKey(c => c.Id);
        builder.HasIndex(c => c.UserId).IsUnique();
        builder.HasIndex(c => c.City);
        builder.HasOne(c => c.User)
            .WithOne(u => u.Customer)
            .HasForeignKey<Customer>(c => c.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class EngineerConfiguration : IEntityTypeConfiguration<Engineer>
{
    public void Configure(EntityTypeBuilder<Engineer> builder)
    {
        builder.ToTable("Engineers", t =>
        {
            t.HasCheckConstraint("CK_Engineers_MaxConcurrent", "[MaxConcurrentInspections] >= 1 AND [MaxConcurrentInspections] <= 25");
        });
        builder.HasKey(e => e.Id);
        builder.HasIndex(e => e.UserId).IsUnique();
        builder.HasIndex(e => e.EmployeeCode).IsUnique();
        builder.HasIndex(e => e.ServiceLocation);
        builder.HasIndex(e => e.IsAvailable);
        builder.HasOne(e => e.User)
            .WithOne(u => u.Engineer)
            .HasForeignKey<Engineer>(e => e.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class SolarRequestConfiguration : IEntityTypeConfiguration<SolarRequest>
{
    public void Configure(EntityTypeBuilder<SolarRequest> builder)
    {
        builder.ToTable("SolarRequests", t =>
        {
            t.HasCheckConstraint("CK_SolarRequests_CapacityKw", "[CapacityKw] >= 1 AND [CapacityKw] <= 50");
            t.HasCheckConstraint("CK_SolarRequests_RoofAreaSqFt", "[RoofAreaSqFt] > 0");
            t.HasCheckConstraint("CK_SolarRequests_RoofDirection", "[RoofDirection] >= 1 AND [RoofDirection] <= 7");
        });

        builder.HasKey(s => s.Id);
        builder.HasIndex(s => s.ApplicationNumber).IsUnique();
        builder.HasIndex(s => s.Status);
        builder.HasIndex(s => s.CustomerId);
        builder.HasIndex(s => s.AssignedEngineerId);
        builder.HasIndex(s => s.CapacityKw);

        builder.Property(s => s.RoofAreaSqFt).HasPrecision(10, 2);
        builder.Property(s => s.CapacityKw).HasPrecision(6, 2);
        builder.Property(s => s.MonthlyElectricityBill).HasPrecision(12, 2);
        builder.Property(s => s.MonthlyConsumptionKwh).HasPrecision(10, 2);
        builder.Property(s => s.RoofDirection).HasConversion<int>();
        builder.Property(s => s.Status).HasConversion<int>();

        builder.HasOne(s => s.Customer)
            .WithMany(c => c.SolarRequests)
            .HasForeignKey(s => s.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(s => s.AssignedEngineer)
            .WithMany(e => e.AssignedRequests)
            .HasForeignKey(s => s.AssignedEngineerId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public class InspectionConfiguration : IEntityTypeConfiguration<Inspection>
{
    public void Configure(EntityTypeBuilder<Inspection> builder)
    {
        builder.ToTable("Inspections", t =>
        {
            t.HasCheckConstraint("CK_Inspections_ShadingFactor", "[ShadingFactorPercent] >= 0 AND [ShadingFactorPercent] <= 100");
        });

        builder.HasKey(i => i.Id);
        builder.HasIndex(i => i.SolarRequestId);
        builder.HasIndex(i => i.EngineerId);
        builder.HasIndex(i => new { i.EngineerId, i.ScheduledDate, i.ScheduledTimeSlot });
        builder.HasIndex(i => i.Status);

        builder.Property(i => i.ShadingFactorPercent).HasPrecision(5, 2);
        builder.Property(i => i.RecommendedCapacityKw).HasPrecision(6, 2);
        builder.Property(i => i.Status).HasConversion<int>();

        builder.HasOne(i => i.SolarRequest)
            .WithMany(s => s.Inspections)
            .HasForeignKey(i => i.SolarRequestId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(i => i.Engineer)
            .WithMany(e => e.Inspections)
            .HasForeignKey(i => i.EngineerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class RebateRuleConfiguration : IEntityTypeConfiguration<RebateRule>
{
    public void Configure(EntityTypeBuilder<RebateRule> builder)
    {
        builder.ToTable("RebateRules", t =>
        {
            t.HasCheckConstraint("CK_RebateRules_Percentage", "[RebatePercentage] >= 0 AND [RebatePercentage] <= 100");
            t.HasCheckConstraint("CK_RebateRules_MinMaxKw", "[MinCapacityKw] <= [MaxCapacityKw]");
        });

        builder.HasKey(r => r.Id);
        builder.HasIndex(r => r.RuleCode).IsUnique();
        builder.HasIndex(r => r.IsActive);

        builder.Property(r => r.MinCapacityKw).HasPrecision(6, 2);
        builder.Property(r => r.MaxCapacityKw).HasPrecision(6, 2);
        builder.Property(r => r.RebatePercentage).HasPrecision(5, 2);
        builder.Property(r => r.FixedSubsidyAmount).HasPrecision(14, 2);
        builder.Property(r => r.RequiredRoofDirection).HasConversion<int?>();
    }
}

public class SolarQuoteConfiguration : IEntityTypeConfiguration<SolarQuote>
{
    public void Configure(EntityTypeBuilder<SolarQuote> builder)
    {
        builder.ToTable("SolarQuotes", t =>
        {
            t.HasCheckConstraint("CK_SolarQuotes_BaseCost", "[BaseInstallationCost] > 0");
            t.HasCheckConstraint("CK_SolarQuotes_GrossTotal", "[GrossTotal] > 0");
            t.HasCheckConstraint("CK_SolarQuotes_FinalPayable", "[FinalPayableAmount] >= 0");
            t.HasCheckConstraint("CK_SolarQuotes_RebatePct", "[GreenRebatePercentage] >= 0 AND [GreenRebatePercentage] <= 100");
        });

        builder.HasKey(q => q.Id);
        builder.HasIndex(q => q.QuoteNumber).IsUnique();
        builder.HasIndex(q => q.SolarRequestId);
        builder.HasIndex(q => q.Status);

        builder.Property(q => q.BaseInstallationCost).HasPrecision(14, 2);
        builder.Property(q => q.EquipmentCost).HasPrecision(14, 2);
        builder.Property(q => q.LaborCost).HasPrecision(14, 2);
        builder.Property(q => q.GrossTotal).HasPrecision(14, 2);
        builder.Property(q => q.GovernmentSubsidyAmount).HasPrecision(14, 2);
        builder.Property(q => q.GreenRebatePercentage).HasPrecision(5, 2);
        builder.Property(q => q.GreenRebateAmount).HasPrecision(14, 2);
        builder.Property(q => q.FinalPayableAmount).HasPrecision(14, 2);
        builder.Property(q => q.EstimatedAnnualSavings).HasPrecision(14, 2);
        builder.Property(q => q.PaybackPeriodYears).HasPrecision(5, 2);
        builder.Property(q => q.Status).HasConversion<int>();

        builder.HasOne(q => q.SolarRequest)
            .WithMany(s => s.Quotes)
            .HasForeignKey(q => q.SolarRequestId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(q => q.Inspection)
            .WithMany(i => i.Quotes)
            .HasForeignKey(q => q.InspectionId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(q => q.RebateRule)
            .WithMany(r => r.Quotes)
            .HasForeignKey(q => q.RebateRuleId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("Payments", t =>
        {
            t.HasCheckConstraint("CK_Payments_Amount", "[Amount] > 0");
        });

        builder.HasKey(p => p.Id);
        builder.HasIndex(p => p.PaymentReference).IsUnique();
        builder.HasIndex(p => p.IdempotencyKey).IsUnique();
        builder.HasIndex(p => p.ReceiptNumber).IsUnique().HasFilter("[ReceiptNumber] IS NOT NULL");
        builder.HasIndex(p => p.CustomerId);
        builder.HasIndex(p => p.Status);

        builder.Property(p => p.Amount).HasPrecision(14, 2);
        builder.Property(p => p.Status).HasConversion<int>();

        builder.HasOne(p => p.SolarQuote)
            .WithMany(q => q.Payments)
            .HasForeignKey(p => p.SolarQuoteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.Customer)
            .WithMany(c => c.Payments)
            .HasForeignKey(p => p.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class InstallationConfiguration : IEntityTypeConfiguration<Installation>
{
    public void Configure(EntityTypeBuilder<Installation> builder)
    {
        builder.ToTable("Installations", t =>
        {
            t.HasCheckConstraint("CK_Installations_Progress", "[ProgressPercentage] >= 0 AND [ProgressPercentage] <= 100");
        });

        builder.HasKey(i => i.Id);
        builder.HasIndex(i => i.SolarRequestId).IsUnique();
        builder.HasIndex(i => i.QrVerificationCode).IsUnique();
        builder.HasIndex(i => i.Status);

        builder.Property(i => i.Status).HasConversion<int>();

        builder.HasOne(i => i.SolarRequest)
            .WithOne(s => s.Installation)
            .HasForeignKey<Installation>(i => i.SolarRequestId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(i => i.Engineer)
            .WithMany(e => e.Installations)
            .HasForeignKey(i => i.EngineerId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(i => i.Payment)
            .WithOne(p => p.Installation)
            .HasForeignKey<Installation>(i => i.PaymentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class NotificationAndAiConfiguration :
    IEntityTypeConfiguration<Notification>,
    IEntityTypeConfiguration<ChatConversation>,
    IEntityTypeConfiguration<ChatMessage>,
    IEntityTypeConfiguration<KnowledgeDocument>,
    IEntityTypeConfiguration<DocumentChunk>,
    IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("Notifications");
        builder.HasKey(n => n.Id);
        builder.HasIndex(n => new { n.UserId, n.IsRead });
        builder.Property(n => n.Type).HasConversion<int>();
        builder.HasOne(n => n.User)
            .WithMany(u => u.Notifications)
            .HasForeignKey(n => n.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    public void Configure(EntityTypeBuilder<ChatConversation> builder)
    {
        builder.ToTable("ChatConversations");
        builder.HasKey(c => c.Id);
        builder.HasIndex(c => c.SessionKey).IsUnique();
        builder.HasOne(c => c.User)
            .WithMany(u => u.ChatConversations)
            .HasForeignKey(c => c.UserId)
            .OnDelete(DeleteBehavior.SetNull);
    }

    public void Configure(EntityTypeBuilder<ChatMessage> builder)
    {
        builder.ToTable("ChatMessages");
        builder.HasKey(m => m.Id);
        builder.HasIndex(m => m.ChatConversationId);
        builder.HasOne(m => m.ChatConversation)
            .WithMany(c => c.Messages)
            .HasForeignKey(m => m.ChatConversationId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    public void Configure(EntityTypeBuilder<KnowledgeDocument> builder)
    {
        builder.ToTable("KnowledgeDocuments");
        builder.HasKey(d => d.Id);
        builder.HasIndex(d => d.Category);
        builder.HasIndex(d => d.ContentHash).IsUnique();
    }

    public void Configure(EntityTypeBuilder<DocumentChunk> builder)
    {
        builder.ToTable("DocumentChunks");
        builder.HasKey(c => c.Id);
        builder.HasIndex(c => new { c.KnowledgeDocumentId, c.ChunkIndex }).IsUnique();
        builder.HasOne(c => c.KnowledgeDocument)
            .WithMany(d => d.Chunks)
            .HasForeignKey(c => c.KnowledgeDocumentId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLogs");
        builder.HasKey(a => a.Id);
        builder.HasIndex(a => a.Timestamp);
        builder.HasIndex(a => new { a.EntityName, a.EntityId });
    }
}
