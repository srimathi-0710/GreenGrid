using System.ComponentModel.DataAnnotations;

namespace GreenGrid.Application.DTOs;

public class AiChatRequestDto
{
    [Required]
    [StringLength(2000, MinimumLength = 2)]
    public string Message { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? SessionKey { get; set; }
}

public class AiSourceCitationDto
{
    public string DocumentTitle { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string SourceName { get; set; } = string.Empty;
    public double SimilarityScore { get; set; }
    public string Excerpt { get; set; } = string.Empty;
}

public class AiChatResponseDto
{
    public string SessionKey { get; set; } = string.Empty;
    public string Answer { get; set; } = string.Empty;
    public bool UsedFallbackProvider { get; set; }
    public IReadOnlyList<AiSourceCitationDto> Sources { get; set; } = Array.Empty<AiSourceCitationDto>();
    public DateTime TimestampUtc { get; set; }
}

public class CreateKnowledgeDocumentDto
{
    [Required]
    [StringLength(200, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(80)]
    public string Category { get; set; } = "Policy";

    [Required]
    [StringLength(200)]
    public string SourceName { get; set; } = "GreenGrid Knowledge Base";

    [Required]
    [MinLength(20)]
    public string Content { get; set; } = string.Empty;
}

public class KnowledgeDocumentDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string SourceName { get; set; } = string.Empty;
    public int ChunkCount { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}
