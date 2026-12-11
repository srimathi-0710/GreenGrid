using GreenGrid.Application.DTOs;
using GreenGrid.Domain.Entities;
using GreenGrid.Domain.Enums;
using GreenGrid.Infrastructure.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace GreenGrid.Tests;

public class AiRagTests
{
    private sealed class DummyHttpClientFactory : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new();
    }

    [Fact]
    public void TextChunker_SplitsWithConfiguredOverlap()
    {
        var chunker = new TextChunker();
        var longText = string.Join(" ", Enumerable.Repeat("Solar panels convert sunlight into clean electricity for South-facing rooftops.", 20));

        var chunks = chunker.ChunkText(longText, chunkSize: 300, overlap: 60);

        Assert.True(chunks.Count > 2);
        Assert.All(chunks, c => Assert.True(c.Length <= 320));
    }

    [Fact]
    public async Task AiChatService_RetrievesRelevantChunksAndEnforcesCustomerIsolation()
    {
        var (ctx, uow) = TestDbHelper.CreateInMemory();
        await using (ctx)
        {
            var userA = new AppUser { Id = 1, FullName = "Alice", Email = "alice@test.com", PasswordHash = "x", Role = UserRole.Customer };
            var userB = new AppUser { Id = 2, FullName = "Bob", Email = "bob@test.com", PasswordHash = "x", Role = UserRole.Customer };
            var custA = new Customer { Id = 10, UserId = 1, User = userA, Address = "1", City = "Austin", State = "TX", PostalCode = "78701" };
            var custB = new Customer { Id = 11, UserId = 2, User = userB, Address = "2", City = "Denver", State = "CO", PostalCode = "80202" };
            var reqA = new SolarRequest { Id = 100, ApplicationNumber = "GG-ALICE-01", CustomerId = 10, Customer = custA, RoofAreaSqFt = 1100, CapacityKw = 6, Location = "1", City = "Austin", Status = ApplicationStatus.Submitted };
            var reqB = new SolarRequest { Id = 101, ApplicationNumber = "GG-BOB-99", CustomerId = 11, Customer = custB, RoofAreaSqFt = 1500, CapacityKw = 12, Location = "2", City = "Denver", Status = ApplicationStatus.Approved };

            ctx.AddRange(userA, userB, custA, custB, reqA, reqB);
            await ctx.SaveChangesAsync();

            var config = new ConfigurationBuilder().Build();
            var chunker = new TextChunker();
            var embedder = new GeminiEmbeddingService(new DummyHttpClientFactory(), config, NullLogger<GeminiEmbeddingService>.Instance);
            var aiService = new AiChatService(uow, chunker, embedder, new DummyHttpClientFactory(), config, NullLogger<AiChatService>.Instance);

            var response = await aiService.AskAsync(
                new AiChatRequestDto { Message = "What is my application status and am I eligible for the 18% Green Rebate?" },
                userId: 1,
                role: UserRole.Customer);

            Assert.NotEmpty(response.Sources);
            Assert.Contains("GG-ALICE-01", response.Answer);
            Assert.DoesNotContain("GG-BOB-99", response.Answer);
            Assert.Contains(response.Sources, s => s.DocumentTitle.Contains("Rebate", StringComparison.OrdinalIgnoreCase));
        }
    }
}
