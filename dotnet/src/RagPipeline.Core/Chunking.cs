namespace RagPipeline.Core;

public static class Chunking
{
    /// <summary>Splits text into overlapping chunks for context preservation.</summary>
    public static List<string> ChunkText(string text, int size = 500, int overlap = 100)
    {
        var chunks = new List<string>();
        var start = 0;

        while (start < text.Length)
        {
            var end = Math.Min(start + size, text.Length);
            chunks.Add(text[start..end]);

            if (end >= text.Length)
            {
                break;
            }

            start += size - overlap;
        }

        return chunks;
    }
}
