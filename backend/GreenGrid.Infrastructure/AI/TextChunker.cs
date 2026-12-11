using System.Text.RegularExpressions;
using GreenGrid.Application.Interfaces;

namespace GreenGrid.Infrastructure.AI;

public class TextChunker : ITextChunker
{
    public IReadOnlyList<string> ChunkText(string text, int chunkSize = 600, int overlap = 120)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return Array.Empty<string>();
        }

        chunkSize = Math.Clamp(chunkSize, 150, 4000);
        overlap = Math.Clamp(overlap, 0, chunkSize / 2);

        // Clean whitespace while preserving paragraph structure
        var cleaned = Regex.Replace(text.Trim(), @"\r\n|\r", "\n");
        cleaned = Regex.Replace(cleaned, @"[ \t]+", " ");
        cleaned = Regex.Replace(cleaned, @"\n{3,}", "\n\n");

        if (cleaned.Length <= chunkSize)
        {
            return new[] { cleaned };
        }

        var chunks = new List<string>();
        var start = 0;

        while (start < cleaned.Length)
        {
            var maxEnd = Math.Min(start + chunkSize, cleaned.Length);
            var end = maxEnd;

            if (maxEnd < cleaned.Length)
            {
                // Prefer breaking at paragraph, sentence, or word boundary
                var lastParagraph = cleaned.LastIndexOf("\n\n", maxEnd - 1, Math.Min(chunkSize / 2, maxEnd - start));
                var lastSentence = cleaned.LastIndexOfAny(['.', '!', '?'], maxEnd - 1, Math.Min(chunkSize / 2, maxEnd - start));
                var lastSpace = cleaned.LastIndexOf(' ', maxEnd - 1, Math.Min(chunkSize / 3, maxEnd - start));

                if (lastParagraph > start + 80) end = lastParagraph + 2;
                else if (lastSentence > start + 80) end = lastSentence + 1;
                else if (lastSpace > start + 80) end = lastSpace;
            }

            var piece = cleaned[start..end].Trim();
            if (!string.IsNullOrWhiteSpace(piece))
            {
                chunks.Add(piece);
            }

            if (end >= cleaned.Length)
            {
                break;
            }

            var nextStart = end - overlap;
            start = nextStart > start ? nextStart : end;
        }

        return chunks;
    }
}
