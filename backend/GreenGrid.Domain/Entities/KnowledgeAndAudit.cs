using System.ComponentModel.DataAnnotations;
using GreenGrid.Domain.Enums;

namespace GreenGrid.Domain.Entities;

public class Notification : BaseEntity
{
    public int UserId { get; set; }

    [Required]
    [MaxLength(180)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [MaxLength(1000)]
    public string Message { get; set; } = string.Empty;

    public NotificationType Type { get; set; } = NotificationType.Info;
    public bool IsRead { get; set; }

    [MaxLength(60)]
    public string? RelatedEntityType { get; set; }

    public int? RelatedEntityId { get; set; }

    public AppUser User { get; set; } = null!;
}

public class ChatConversation : BaseEntity
{
    public int? UserId { get; set; }

    [Required]
    [MaxLength(100)]
    public string SessionKey { get; set; } = Guid.NewGuid().ToString("N");

    [MaxLength(180)]
    public string Title { get; set; } = "GreenGrid Solar Assistant";

    public AppUser? User { get; set; }
    public ICollection<ChatMessage> Messages { get; set; } = new List<ChatMessage>();
}

public class ChatMessage : BaseEntity
{
    public int ChatConversationId { get; set; }

    [Required]
    [MaxLength(20)]
    public string Sender { get; set; } = "User";

    [Required]
    public string Content { get; set; } = string.Empty;

    public string? SourcesJson { get; set; }

    public ChatConversation ChatConversation { get; set; } = null!;
}

public class KnowledgeDocument : BaseEntity
{
    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [MaxLength(80)]
    public string Category { get; set; } = "General";

    [Required]
    [MaxLength(200)]
    public string SourceName { get; set; } = string.Empty;

    [Required]
    public string Content { get; set; } = string.Empty;

    [Required]
    [MaxLength(128)]
    public string ContentHash { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public ICollection<DocumentChunk> Chunks { get; set; } = new List<DocumentChunk>();
}

public class DocumentChunk : BaseEntity
{
    public int KnowledgeDocumentId { get; set; }
    public int ChunkIndex { get; set; }

    [Required]
    public string Content { get; set; } = string.Empty;

    public int TokenEstimate { get; set; }

    [Required]
    public string EmbeddingJson { get; set; } = "[]";

    public string? MetadataJson { get; set; }

    public KnowledgeDocument KnowledgeDocument { get; set; } = null!;
}

public class AuditLog : BaseEntity
{
    public int? UserId { get; set; }

    [MaxLength(180)]
    public string UserEmail { get; set; } = "System";

    [Required]
    [MaxLength(100)]
    public string Action { get; set; } = string.Empty;

    [Required]
    [MaxLength(80)]
    public string EntityName { get; set; } = string.Empty;

    [Required]
    [MaxLength(60)]
    public string EntityId { get; set; } = string.Empty;

    public string Details { get; set; } = string.Empty;

    [MaxLength(60)]
    public string? IpAddress { get; set; }

    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
