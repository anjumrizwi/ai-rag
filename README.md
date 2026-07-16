# ai-rag

A small local Retrieval-Augmented Generation (RAG) playground: ingest documents into a Chroma vector store, embed them with `sentence-transformers`, and query them either via CLI scripts or a Flask web UI.

## Stack

- **Flask** — web app (`app.py`) with `/search` and `/ask` endpoints, served from `templates/index.html`
- **ChromaDB** — local persistent vector store (`chroma_db/`, collection `docs`)
- **sentence-transformers** (`all-MiniLM-L6-v2`) — text embeddings
- **pypdf** — PDF text extraction for ingestion
- **LangChain / langchain-community** — available for pipeline experiments

## Project layout

| File | Purpose |
|---|---|
| `init_vectordb.py` | Creates/opens the Chroma collection (`docs`, cosine similarity) |
| `chunking.py` | Standalone demo of overlap-based text chunking |
| `embeddings.py` | Standalone demo of embedding + cosine similarity |
| `ingest_documents.py` | Reads `.txt`/`.pdf` files from `docs/`, chunks them, embeds them, and writes them into the Chroma collection |
| `search.py` | CLI demo running a few sample semantic queries against the collection |
| `rag_pipeline.py` | End-to-end retrieval + (simulated) generation demo |
| `app.py` | Flask app exposing `/search` (raw hits) and `/ask` (retrieval + templated answer) |
| `templates/index.html` | Web UI for the Flask app |

## Setup

```powershell
python -m venv .venv
.venv\Scripts\Activate.ps1
pip install -r requirements.txt
```

Place source documents (`.txt` / `.pdf`) under `docs/` (this folder is gitignored — add your own files locally). Nest them in subfolders to tag them with a `category` in metadata.

## Usage

```powershell
# 1. Initialize the vector store
python init_vectordb.py

# 2. Ingest documents from docs/
python ingest_documents.py

# 3. Try a semantic search from the CLI
python search.py

# 4. Run the web app
python app.py
```

The web app runs at `http://localhost:5252/` with:
- `POST /search` — `{ "query": "...", "n_results": 3 }` → ranked chunks with scores
- `POST /ask` — `{ "query": "...", "n_results": 5 }` → a templated answer plus sources

## .NET port

A C#/.NET port of this project (ASP.NET Core + ONNX Runtime + a Chroma server) is in progress under [`dotnet/`](dotnet/README.md).

## Notes

- `chroma_db/`, `.venv/`, and `docs/` are gitignored — the vector store and source documents are local-only and not committed.
- `rag_pipeline.py` references a `docs` collection name (differs from the `docs` collection used elsewhere) and an `openai` import not listed in `requirements.txt` — it's a standalone demo script, not part of the main app flow.
