using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using Microsoft.ML.Tokenizers;

namespace RagPipeline.Core;

/// <summary>
/// Runs the all-MiniLM-L6-v2 sentence-transformer locally via ONNX Runtime, matching the
/// Python `SentenceTransformer('all-MiniLM-L6-v2').encode(...)` used across the demo scripts.
/// Requires `model.onnx` and `vocab.txt` under <paramref name="modelDirectory"/> -
/// see README-dotnet.md for how to obtain them.
/// </summary>
public sealed class TextEmbedder : ITextEmbedder
{
    public const int Dimensions = 384;

    private readonly InferenceSession _session;
    private readonly BertTokenizer _tokenizer;
    private bool _disposed;

    public TextEmbedder(EmbeddingOptions? options)
    {
        // Resolve model directory from provided options or environment / defaults.
        var modelDirectory = options?.ModelDirectory;
        var resolvedModelDir = !string.IsNullOrWhiteSpace(modelDirectory)
            ? modelDirectory!
            : Environment.GetEnvironmentVariable("RAG_MODEL_DIR") ??
              Path.Combine(AppContext.BaseDirectory, "models", "all-MiniLM-L6-v2");

        var modelPath = Path.Combine(resolvedModelDir, "model.onnx");
        var vocabPath = Path.Combine(resolvedModelDir, "vocab.txt");

        if (!File.Exists(modelPath) || !File.Exists(vocabPath))
        {
            throw new FileNotFoundException(
                $"Expected 'model.onnx' and 'vocab.txt' under '{resolvedModelDir}'. " +
                "Set the RAG_MODEL_DIR environment variable or set EmbeddingOptions.ModelDirectory. " +
                "See README-dotnet.md for how to export/download the all-MiniLM-L6-v2 ONNX model.");
        }

        _session = new InferenceSession(modelPath);
        // No-op comment to force rebuild.
        _tokenizer = BertTokenizer.Create(vocabPath);
    }

    /// <summary>Mean-pooled sentence embedding. Not L2-normalized (mirrors the raw output the demo scripts use).</summary>
    public float[] Encode(string text) => EncodeBatch(new[] { text })[0];

    public List<float[]> EncodeBatch(IReadOnlyList<string> texts)
    {
        var results = new List<float[]>(texts.Count);

        foreach (var text in texts)
        {
            var ids = _tokenizer.EncodeToIds(
                text,
                addSpecialTokens: true,
                considerPreTokenization: true,
                considerNormalization: true);

            var seqLen = ids.Count;
            var inputIds = new DenseTensor<long>(new[] { 1, seqLen });
            var attentionMask = new DenseTensor<long>(new[] { 1, seqLen });
            var tokenTypeIds = new DenseTensor<long>(new[] { 1, seqLen });

            for (var i = 0; i < seqLen; i++)
            {
                inputIds[0, i] = ids[i];
                attentionMask[0, i] = 1;
                tokenTypeIds[0, i] = 0;
            }

            var inputs = new List<NamedOnnxValue>
            {
                NamedOnnxValue.CreateFromTensor("input_ids", inputIds),
                NamedOnnxValue.CreateFromTensor("attention_mask", attentionMask),
                NamedOnnxValue.CreateFromTensor("token_type_ids", tokenTypeIds),
            };

            using var outputs = _session.Run(inputs);
            var lastHiddenState = outputs.First(o => o.Name == "last_hidden_state").AsTensor<float>();
            var hidden = lastHiddenState.Dimensions[2];

            // Mean pooling over the token axis (no padding present for a single sequence, so every
            // position is attended-to and this matches sentence-transformers' mean-pooling head).
            var pooled = new float[hidden];
            for (var h = 0; h < hidden; h++)
            {
                float sum = 0;
                for (var i = 0; i < seqLen; i++)
                {
                    sum += lastHiddenState[0, i, h];
                }

                pooled[h] = sum / seqLen;
            }

            results.Add(pooled);
        }

        return results;
    }

    public ValueTask DisposeAsync()
    {
        if (_disposed)
            return ValueTask.CompletedTask;

        _session.Dispose();
        _disposed = true;
        return ValueTask.CompletedTask;
    }

    // Keep backward-compatible synchronous dispose for callers that expect IDisposable
    public void Dispose() => DisposeAsync().AsTask().GetAwaiter().GetResult();
}
