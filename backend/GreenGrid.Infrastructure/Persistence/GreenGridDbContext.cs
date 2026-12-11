using GreenGrid.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace GreenGrid.Infrastructure.Persistence;

public class GreenGridDbContext : DbContext
{
    public GreenGridDbContext(DbContextOptions<GreenGridDbContext> options) : base(options)
    {
    }

    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Engineer> Engineers => Set<Engineer>();
    public DbSet<SolarRequest> SolarRequests => Set<SolarRequest>();
    public DbSet<Inspection> Inspections => Set<Inspection>();
    public DbSet<RebateRule> RebateRules => Set<RebateRule>();
    public DbSet<SolarQuote> SolarQuotes => Set<SolarQuote>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Installation> Installations => Set<Installation>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<ChatConversation> ChatConversations => Set<ChatConversation>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
    public DbSet<KnowledgeDocument> KnowledgeDocuments => Set<KnowledgeDocument>();
    public DbSet<DocumentChunk> DocumentChunks => Set<DocumentChunk>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(GreenGridDbContext).Assembly);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var utcNow = DateTime.UtcNow;
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                if (entry.Entity.CreatedAt == default)
                    entry.Entity.CreatedAt = utcNow;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = utcNow;
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
