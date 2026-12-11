using System.Linq.Expressions;
using GreenGrid.Domain.Entities;

namespace GreenGrid.Domain.Interfaces;

public interface IRepository<T> where T : BaseEntity
{
    Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default);
    IQueryable<T> Query();
    Task AddAsync(T entity, CancellationToken cancellationToken = default);
    void Update(T entity);
    void Remove(T entity);
}

public interface IUnitOfWork : IDisposable
{
    IRepository<AppUser> Users { get; }
    IRepository<Customer> Customers { get; }
    IRepository<Engineer> Engineers { get; }
    IRepository<SolarRequest> SolarRequests { get; }
    IRepository<Inspection> Inspections { get; }
    IRepository<RebateRule> RebateRules { get; }
    IRepository<SolarQuote> SolarQuotes { get; }
    IRepository<Payment> Payments { get; }
    IRepository<Installation> Installations { get; }
    IRepository<Notification> Notifications { get; }
    IRepository<ChatConversation> ChatConversations { get; }
    IRepository<ChatMessage> ChatMessages { get; }
    IRepository<KnowledgeDocument> KnowledgeDocuments { get; }
    IRepository<DocumentChunk> DocumentChunks { get; }
    IRepository<AuditLog> AuditLogs { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
