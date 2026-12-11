using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using GreenGrid.Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace GreenGrid.Infrastructure.AI;

public class GeminiEmbeddingService : IEmbeddingService
{
    private const int LocalVectorDimension = 128;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<GeminiEmbeddingService> _logger;

    public GeminiEmbeddingService(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        ILogger<GeminiEmbeddingService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<float[]> GenerateEmbeddingAsync(string text, CancellationToken cancellationToken = default)
    {
        var apiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY")
            ?? _configuration["GeminiSettings:ApiKey"];

        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            try
            {
                var embeddingModel = _configuration["GeminiSettings:EmbeddingModel"] ?? "text-embedding-004";
                var client = _httpClientFactory.CreateClient("GeminiClient");
                var url = $"https://generativelanguage.googleapis.com/v1beta/models/{embeddingModel}:embedContent?key={apiKey}";

                var payload = new
                {
                    model = $"models/{embeddingModel}",
                    content = new
                    {
                        parts = new[] { new { text } }
                    }
                };

                using var response = await client.PostAsJsonAsync(url, payload, cancellationToken);
                if (response.IsSuccessStatusCode)
                {
                    using var doc = await response.Content.ReadFromJsonAsync<JsonDocument>(cancellationToken: cancellationToken);
                    if (doc is not null &&
                        doc.RootElement.TryGetProperty("embedding", out var embElem) &&
                        embElem.TryGetProperty("values", out var valuesElem))
                    {
                        var list = new List<float>();
                        foreach (var v in valuesElem.EnumerateArray())
                        {
                            list.Add(v.GetSingle());
                        }
                        if (list.Count > 0)
                        {
                            return Normalize(list.ToArray());
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Gemini embedding call failed; falling back to local deterministic vector embedding.");
            }
        }

        return GenerateLocalDeterministicEmbedding(text);
    }

    public double CosineSimilarity(float[] a, float[] b)
    {
        if (a.Length == 0 || b.Length == 0 || a.Length != b.Length)
        {
            return 0d;
        }

        double dot = 0, magA = 0, magB = 0;
        for (var i = 0; i < a.Length; i++)
        {
            dot += a[i] * b[i];
            magA += a[i] * a[i];
            magB += b[i] * b[i];
        }

        var denom = Math.Sqrt(magA) * Math.Sqrt(magB);
        return denom <= 1e-12 ? 0d : dot / denom;
    }

    /// <summary>
    /// Deterministic local feature-hashing vector embedding over words and character trigrams
    /// so RAG retrieval works offline or before a Gemini API key is configured.
    /// </summary>
    public static float[] GenerateLocalDeterministicEmbedding(string text)
    {
        var vector = new float[LocalVectorDimension];
        if (string.IsNullOrWhiteSpace(text))
        {
            return vector;
        }

        var tokens = Regex.Matches(text.ToLowerInvariant(), @"[a-z0-9]{2,}")
            .Select(m => m.Value)
            .ToList();

        foreach (var token in tokens)
        {
            AddHashedFeature(vector, token, 1.5f);
            if (token.Length >= 3)
            {
                for (var i = 0; i <= token.Length - 3; i++)
                {
                    AddHashedFeature(vector, token.Substring(i, 3), 0.5f);
                }
            }
        }

        return Normalize(vector);
    }

    private static void AddHashedFeature(float[] vector, string feature, float weight)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(feature));
        var index = BitConverter.ToUInt32(hash, 0) % LocalVectorDimension;
        var sign = (hash[4] & 1) == 0 ? 1f : -1f;
        vector[index] += sign * weight;
    }

    private static float[] Normalize(float[] vector)
    {
        double sumSq = 0;
        for (var i = 0; i < vector.Length; i++)
        {
            sumSq += vector[i] * vector[i];
        }

        var norm = (float)Math.Sqrt(sumSq);
        if (norm <= 1e-8f)
        {
            return vector;
        }

        for (var i = 0; i < vector.Length; i++)
        {
            vector[i] /= norm;
        }

        return vector;
    }
}
