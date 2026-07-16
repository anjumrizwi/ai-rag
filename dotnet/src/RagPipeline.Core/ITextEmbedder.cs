using System;

namespace RagPipeline.Core;

public interface ITextEmbedder : IDisposable, IAsyncDisposable
{
    float[] Encode(string text);
    System.Collections.Generic.List<float[]> EncodeBatch(System.Collections.Generic.IReadOnlyList<string> texts);
}
