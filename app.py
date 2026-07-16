from flask import Flask, jsonify, render_template, request
from pathlib import Path
import chromadb
from sentence_transformers import SentenceTransformer

app = Flask(__name__)

_model = None
_collection = None


def get_collection():
    global _collection
    if _collection is None:
        workspace_root = Path(__file__).resolve().parent
        db_path = workspace_root / "chroma_db"
        client = chromadb.PersistentClient(path=str(db_path))
        _collection = client.get_or_create_collection("docs")
    return _collection


def get_model():
    global _model
    if _model is None:
        _model = SentenceTransformer("all-MiniLM-L6-v2")
    return _model


def retrieve_hits(query: str, n_results: int):
    model = get_model()
    collection = get_collection()
    query_embedding = model.encode(query).tolist()

    results = collection.query(
        query_embeddings=[query_embedding],
        n_results=n_results,
        include=["documents", "metadatas", "distances"]
    )

    hits = []
    documents = results.get("documents", [[]])[0]
    metadatas = results.get("metadatas", [[]])[0]
    distances = results.get("distances", [[]])[0]

    for index, doc in enumerate(documents):
        meta = metadatas[index] if index < len(metadatas) else {}
        distance = distances[index] if index < len(distances) else None
        score = None if distance is None else max(0.0, min(1.0, 1.0 - float(distance)))
        hits.append({
            "rank": index + 1,
            "file": (meta or {}).get("file", "unknown"),
            "category": (meta or {}).get("category", "unknown"),
            "score": score,
            "preview": (doc or "")[:280],
            "document": (doc or "")
        })
    return hits


def build_answer(query: str, hits):
    if not hits:
        return "I could not find relevant context in the current vector store."

    top = hits[0]
    lines = [
        f"Based on the indexed documents, the best match for '{query}' is from {top['file']}.",
        f"Top evidence: {top['preview']}"
    ]

    extra_sources = [f"{item['category']}/{item['file']}" for item in hits[1:3]]
    if extra_sources:
        lines.append("Related sources: " + ", ".join(extra_sources))

    return "\n".join(lines)

@app.route("/")
def home():
    return render_template("index.html")


@app.route("/search", methods=["POST"])
def search():
    payload = request.get_json(silent=True) or {}
    query = (payload.get("query") or "").strip()

    if not query:
        return jsonify({"error": "Query is required."}), 400

    n_results = payload.get("n_results", 3)
    if not isinstance(n_results, int):
        n_results = 3
    n_results = max(1, min(n_results, 10))

    hits = retrieve_hits(query, n_results)

    for hit in hits:
        hit.pop("document", None)

    return jsonify({"query": query, "count": len(hits), "results": hits})


@app.route("/ask", methods=["POST"])
def ask():
    payload = request.get_json(silent=True) or {}
    query = (payload.get("query") or "").strip()

    if not query:
        return jsonify({"error": "Question is required."}), 400

    n_results = payload.get("n_results", 5)
    if not isinstance(n_results, int):
        n_results = 5
    n_results = max(1, min(n_results, 10))

    hits = retrieve_hits(query, n_results)
    answer = build_answer(query, hits)

    response_hits = []
    for hit in hits:
        response_hits.append({
            "rank": hit["rank"],
            "file": hit["file"],
            "category": hit["category"],
            "score": hit["score"],
            "preview": hit["preview"]
        })

    return jsonify({
        "query": query,
        "answer": answer,
        "count": len(response_hits),
        "sources": response_hits
    })


if __name__ == "__main__":
    app.run(debug=True, host="0.0.0.0", port=5252)