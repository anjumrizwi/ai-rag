using RagPipeline.Core;

Console.WriteLine(" DOCUMENT CHUNKING ENGINE");
Console.WriteLine(new string('=', 40));

const string sampleDoc = """
    Ticket Policy:
    Passenger may bring pets to the train on Fridays.
    Dogs must be well-behaved and vaccinated.
    The CEO's golden retriever is the office mascot.

    Haj pilgrim Policy:
    Haji can work remotely up to 3 days per week.
    Core hours are 10 AM - 3 PM in your local timezone.
    All meetings should be recorded for async collaboration.

    Benefits Overview:
    Comprehensive health insurance including dental and vision.
    401k matching up to 6% of salary.
    Unlimited PTO after first year.
    Annual learning budget of $2,000.
    """;

Console.WriteLine($" Original document: {sampleDoc.Length} characters");
Console.WriteLine(new string('-', 40));

var chunks = Chunking.ChunkText(sampleDoc, size: 500, overlap: 100);

Console.WriteLine($" Created {chunks.Count} chunks");
Console.WriteLine(new string('-', 40));

for (var i = 0; i < chunks.Count; i++)
{
    var chunk = chunks[i];
    Console.WriteLine($"\nChunk {i + 1} ({chunk.Length} chars):");
    Console.WriteLine($"Preview: {chunk[..Math.Min(60, chunk.Length)]}...");
}

var outputPath = Path.Combine(AppContext.BaseDirectory, "chunk-test.txt");
File.WriteAllText(outputPath, $"CHUNKS:{chunks.Count}");

Console.WriteLine("\n" + new string('=', 40));
Console.WriteLine(" Chunking complete!");
Console.WriteLine($" Stats: {chunks.Count} chunks from {sampleDoc.Length} chars");
Console.WriteLine(" Ready for vectorization!");
