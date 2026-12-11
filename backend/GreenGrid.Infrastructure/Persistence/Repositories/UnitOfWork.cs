using System.Linq.Expressions;
using GreenGrid.Domain.Entities;
using GreenGrid.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GreenGrid.Infrastructure.Persistence.Repositories;

public class EfRepository<T> : IRepository<T> where T : BaseEntity
{
    protected readonly GreenGridDbContext Context;
    protected readonly DbSet<T> DbSet;

    public EfRepository(GreenGridDbContext context)
    {
        Context = context;
        DbSet = context.Set<T>();
    }

    public async Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => await DbSet.FindAsync([id], cancellationToken);

    public async Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default)
        => await DbSet.AsNoTracking().ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default)
        => await DbSet.AsNoTracking().Where(predicate).ToListAsync(cancellationToken);

    public IQueryable<T> Query() => DbSet.AsQueryable();

    public async Task AddAsync(T entity, CancellationToken cancellationToken = default)
        => await DbSet.AddAsync(entity, cancellationToken);

    public void Update(T entity) => DbSet.Update(entity);

    public void Remove(T entity) => DbSet.Remove(entity);
}

public class UnitOfWork : IUnitOfWork
{
    private readonly GreenGridDbContext _context;

    public UnitOfWork(GreenGridDbContext context)
    {
        _context = context;
        Users = new EfRepository<AppUser>(_context);
        Customers = new EfRepository<Customer>(_context);
        Engineers = new EfRepository<Engineer>(_context);
        SolarRequests = new EfRepository<SolarRequest>(_context);
        Inspections = new EfRepository<Inspection>(_context);
        RebateRules = new EfRepository<RebateRule>(_context);
        SolarQuotes = new EfRepository<SolarQuote>(_context);
        Payments = new EfRepository<Payment>(_context);
        Installations = new EfRepository<Installation>(_context);
        Notifications = new EfRepository<Notification>(_context);
        ChatConversations = new EfRepository<ChatConversation>(_context);
        ChatMessages = new EfRepository<ChatMessage>(_context);
        KnowledgeDocuments = new EfRepository<KnowledgeDocument>(_context);
        DocumentChunks = new EfRepository<DocumentChunk>(_context);
        AuditLogs = new EfRepository<AuditLog>(_context);
    }

    public IRepository<AppUser> Users { get; }
    public IRepository<Customer> Customers { get; }
    public IRepository<Engineer> Engineers { get; }
    public IRepository<SolarRequest> SolarRequests { get; }
    public IRepository<Inspection> Inspections { get; }
    public IRepository<RebateRule> RebateRules { get; }
    public IRepository<SolarQuote> SolarQuotes { get; }
    public IRepository<Payment> Payments { get; }
    public IRepository<Installation> Installations { get; }
    public IRepository<Notification> Notifications { get; }
    public IRepository<ChatConversation> ChatConversations { get; }
    public IRepository<ChatMessage> ChatMessages { get; }
    public IRepository<KnowledgeDocument> KnowledgeDocuments { get; }
    public IRepository<DocumentChunk> DocumentChunks { get; }
    public IRepository<AuditLog> AuditLogs { get; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => _context.SaveChangesAsync(cancellationToken);

    public void Dispose() => _context.Dispose();
}
