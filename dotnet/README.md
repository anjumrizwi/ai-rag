# ai-rag (.NET port)

A C#/.NET port of the Python RAG playground in the repo root. Same shape (chunking demo,
embeddings demo, ingestion, CLI search, simulated pipeline, web app) built on ASP.NET Core,
ONNX Runtime, and a Chroma server instead of Flask, sentence-transformers, and an embedded
Chroma client.

## Project layout

| Project | Python equivalent | Purpose |
|---|---|---|
| `src/RagPipeline.Core` | - | Shared library: `Chunking`, `TextEmbedder` (ONNX), `ChromaClient` (HTTP), `PdfTextExtractor`, `RepoLocator` |
| `src/ChunkingDemo` | `chunking.py` | Overlap-based text chunking demo |
| `src/EmbeddingsDemo` | `embeddings.py` | Embedding + cosine similarity demo |
| `src/InitVectorDb` | `init_vectordb.py` | Creates/opens the `docs` collection (cosine space) |
| `src/IngestDocuments` | `ingest_documents.py` | Reads `docs/` (`.txt`/`.pdf`), chunks, embeds, upserts |
| `src/SearchDemo` | `search.py` | Sample semantic queries against the collection |
| `src/RagPipelineDemo` | `rag_pipeline.py` | End-to-end retrieval + simulated generation demo |
| `src/RagPipeline.Web` | `app.py` | ASP.NET Core minimal API: `/search`, `/ask`, serves `wwwroot/index.html` |

## Architecture differences from the Python version

- **Vector store**: the Python scripts embed Chroma in-process (`chromadb.PersistentClient`).
  There's no .NET client for that, so this port talks to a **Chroma server** over its REST API
  (`RagPipeline.Core.ChromaClient`). Start one with `chroma run` (see Setup below) before running
  any .NET project that touches the vector store.
- **Embeddings**: the Python scripts use `sentence-transformers`. This port runs the same
  `all-MiniLM-L6-v2` model locally via **ONNX Runtime** (`RagPipeline.Core.TextEmbedder`), with
  WordPiece tokenization via `Microsoft.ML.Tokenizers.BertTokenizer`. Output is mean-pooled,
  384-dim, and intentionally **not L2-normalized** - this matches the raw `.encode()` output the
  Python demos use directly with `np.dot`, including `embeddings.py`'s dot-product-as-cosine-similarity
  shortcut (only exact for unit vectors, but that's what the original does).
- **PDF text extraction**: uses `PdfPig` (NuGet ID `PdfPig`, not `UglyToad.PdfPig` - see note below)
  instead of `pypdf`.

## ⚠️ NuGet package name note

While scaffolding this project, `UglyToad.PdfPig` (a name very close to the real PdfPig package)
was found on nuget.org owned by an unrelated account (`grinay`), with only two prerelease-looking
versions and a `-custom` version suffix - signs of a squatted/hijacked package ID, not the real
project. The actual PdfPig project (github.com/UglyToad/PdfPig) publishes under the NuGet ID
**`PdfPig`**, which is what this repo references. If you ever add packages here, double-check the
owner/version history on nuget.org before trusting a name that merely *looks* right.

## Setup

1. **.NET SDK** - .NET 9 or newer (`dotnet --version`).
2. **Chroma server** - reuses the same `chromadb` install as the Python side:
   ```powershell
   # from the repo root, using the existing .venv
   .venv\Scripts\chroma.exe run --path .\chroma_db --port 8000
   ```
   Do **not** run this at the same time as any of the Python scripts against the same
   `chroma_db` directory - the embedded `PersistentClient` and the server both lock the same
   on-disk files, so pick one mode at a time.
3. **all-MiniLM-L6-v2 ONNX model** - not vendored (it's ~90MB of binary weights). Export it
   yourself with 🤗 Optimum, which pulls tokenizer files (`vocab.txt`) alongside the model:
   ```powershell
   pip install optimum[exporters] sentence-transformers
   optimum-cli export onnx --model sentence-transformers/all-MiniLM-L6-v2 models/all-MiniLM-L6-v2
   ```
   Then point the .NET apps at that folder (see `RAG_MODEL_DIR` below), or copy it next to each
   project's build output at `bin/<Config>/net9.0/models/all-MiniLM-L6-v2/`.

## Configuration (environment variables)

| Variable | Default | Used by |
|---|---|---|
| `RAG_CHROMA_URL` | `http://localhost:8000` | InitVectorDb, IngestDocuments, SearchDemo, RagPipelineDemo, RagPipeline.Web |
| `RAG_MODEL_DIR` | `<exe dir>/models/all-MiniLM-L6-v2` | EmbeddingsDemo, IngestDocuments, SearchDemo, RagPipelineDemo, RagPipeline.Web |

`IngestDocuments` and `SearchDemo` also auto-locate the repo's `docs/` folder and root by walking
up from the executable looking for `requirements.txt` (`RagPipeline.Core.RepoLocator`), so they
read/write the same `docs/`, `ingest-complete.txt`, and `search-results.txt` locations as the
Python scripts.

## Running

```powershell
# from dotnet/
dotnet build RagPipeline.slnx

dotnet run --project src/ChunkingDemo
dotnet run --project src/EmbeddingsDemo      # needs RAG_MODEL_DIR
dotnet run --project src/InitVectorDb        # needs the Chroma server running
dotnet run --project src/IngestDocuments     # needs Chroma server + model
dotnet run --project src/SearchDemo          # needs Chroma server + model
dotnet run --project src/RagPipelineDemo     # needs Chroma server + model; expects a "techcorp_docs" collection (mirrors the Python script's mismatch)
dotnet run --project src/RagPipeline.Web     # needs Chroma server + model; http://localhost:5000 (or launchSettings port)
```

## What's verified vs. not

- `Chunking`, `ChromaClient` (full round-trip against a live local Chroma server), and
  `PdfTextExtractor` (against a real PDF in `docs/`) have been exercised directly.
- `TextEmbedder` and everything downstream of it (ingestion, search, the web API) have been
  compiled and code-reviewed but **not run end-to-end**, since that requires the ONNX model
  files described above, which weren't downloaded in this session.
