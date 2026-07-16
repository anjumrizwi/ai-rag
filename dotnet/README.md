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

Shared MSBuild settings (`TargetFramework`, `Nullable`, `ImplicitUsings`) live in
`Directory.Build.props`; NuGet package versions are centralized in `Directory.Packages.props`
(Central Package Management) instead of being repeated per project.

## Prerequisites

1. **.NET SDK 9 or newer** — `dotnet --version`.
2. **A Chroma server**, reusing the repo root's Python `chromadb` install:
   ```powershell
   # from the repo root, using the existing .venv
   .venv\Scripts\chroma.exe run --path .\chroma_db --port 8000
   ```
   Do **not** run this at the same time as any of the Python scripts against the same
   `chroma_db` directory — the embedded `PersistentClient` and the server both lock the same
   on-disk files, so pick one mode at a time.
3. **The `all-MiniLM-L6-v2` ONNX model** — not vendored (~90MB of binary weights). Export it
   with 🤗 Optimum, which also pulls the tokenizer files (`vocab.txt`):
   ```powershell
   pip install optimum[exporters] sentence-transformers
   optimum-cli export onnx --model sentence-transformers/all-MiniLM-L6-v2 models/all-MiniLM-L6-v2
   ```
   Point the .NET apps at that folder via `RAG_MODEL_DIR` (see below), or copy it next to each
   project's build output at `bin/<Config>/net9.0/models/all-MiniLM-L6-v2/`.
4. **Sample documents** — `IngestDocuments` reads `.txt`/`.pdf` files from the repo root's
   `docs/` folder (gitignored, local-only). Populate it before running ingestion.

## Setup

```powershell
# from dotnet/
dotnet restore RagPipeline.slnx
dotnet build RagPipeline.slnx
```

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

Start the Chroma server first (see Prerequisites), then run projects in this order so each stage
has the data the next one expects:

```powershell
# from dotnet/

# 1. Standalone demos - no external dependencies besides the model for EmbeddingsDemo
dotnet run --project src/ChunkingDemo
dotnet run --project src/EmbeddingsDemo      # needs RAG_MODEL_DIR

# 2. Vector store lifecycle - needs the Chroma server running
dotnet run --project src/InitVectorDb        # creates the empty "docs" collection
dotnet run --project src/IngestDocuments     # needs Chroma server + model + docs/; fills "docs"
dotnet run --project src/SearchDemo          # needs Chroma server + model; queries "docs"

# 3. End-to-end / web
dotnet run --project src/RagPipelineDemo     # needs Chroma server + model; expects a "techcorp_docs" collection (mirrors the Python script's mismatch - see note below)
dotnet run --project src/RagPipeline.Web     # needs Chroma server + model; http://localhost:5005 (see launchSettings.json)
```

## Testing / verifying it works

There's no automated test suite yet — verification is manual, by running each project and
checking its output against what's expected below.

1. **ChunkingDemo** — no dependencies. Run it and confirm it prints a chunk count greater than 0
   and a "-" separated preview of each chunk.
2. **EmbeddingsDemo** — needs `RAG_MODEL_DIR` pointed at the exported ONNX model. Confirm it
   prints `384-dim vectors ready` and a cosine-similarity score for each sentence pair (no
   exceptions loading the model).
3. **InitVectorDb** — needs the Chroma server running. Confirm it prints the collection name
   (`docs`) and a memory count (`0` on a fresh store).
4. **IngestDocuments** — needs the Chroma server, the model, and files under `docs/`. Confirm it
   lists each processed file with a chunk count and ends with `INGESTION COMPLETE!` plus
   non-zero `Documents processed` / `Knowledge chunks` counts. It also writes
   `ingest-complete.txt` at the repo root (`DOCS:<n>,CHUNKS:<n>`) — check that file exists.
5. **SearchDemo** — needs the Chroma server and model, and assumes `IngestDocuments` has already
   populated `docs`. Confirm each of the 3 canned queries returns ranked results, and that
   `search-results.txt` is written at the repo root with `QUERY:`/`RESULT:` lines.
6. **RagPipelineDemo** — queries a `techcorp_docs` collection, not `docs` (intentional, mirrors a
   mismatch in the original Python script). Unless you've separately created and populated
   `techcorp_docs`, expect this to report no matches rather than treat that as a bug.
7. **RagPipeline.Web** — run it, then exercise both endpoints (defaults to
   `http://localhost:5005`, see `Properties/launchSettings.json`):
   ```powershell
   Invoke-RestMethod http://localhost:5005/search -Method Post -ContentType 'application/json' `
     -Body '{"query":"Can I bring my dog to work?","n_results":3}'

   Invoke-RestMethod http://localhost:5005/ask -Method Post -ContentType 'application/json' `
     -Body '{"query":"Can I bring my dog to work?","n_results":5}'
   ```
   Confirm both return a `200 OK` with a non-empty `results`/`sources` array (requires `docs` to
   be populated via `IngestDocuments` first). Also open `http://localhost:5005/` in a browser to
   confirm `wwwroot/index.html` loads and can drive the same endpoints from the UI.

## Architecture differences from the Python version

- **Vector store**: the Python scripts embed Chroma in-process (`chromadb.PersistentClient`).
  There's no .NET client for that, so this port talks to a **Chroma server** over its REST API
  (`RagPipeline.Core.ChromaClient`). Start one with `chroma run` (see Prerequisites above) before
  running any .NET project that touches the vector store.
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
