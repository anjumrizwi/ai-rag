import os
import chromadb
from sentence_transformers import SentenceTransformer
from pathlib import Path

try:
    from pypdf import PdfReader
except ImportError:
    PdfReader = None

print("MY TECHCORP KNOWLEDGE INGESTION SYSTEM")
print("="*50)

# Initialize systems
print("Connecting to AI Brain (from Task 3)...")
client = chromadb.PersistentClient(path="./chroma_db")
collection = client.get_or_create_collection("docs")

print("Loading Semantic Processor (from Task 5)...")
model = SentenceTransformer('all-MiniLM-L6-v2')
print("All systems online!\n")

# Process documents
print("Beginning knowledge transfer...")
doc_count = 0
total_chunks = 0

workspace_root = Path(__file__).resolve().parent
docs_root = workspace_root / 'docs'

def read_document_text(doc_path: Path):
    if doc_path.suffix.lower() == '.pdf':
        if PdfReader is None:
            return None, "skipped: install pypdf to ingest PDFs"
        try:
            reader = PdfReader(str(doc_path))
            text = "\n".join((page.extract_text() or "") for page in reader.pages)
            return text, None
        except Exception as ex:
            return None, f"skipped: PDF read failed ({ex})"

    with open(doc_path, 'r', encoding='utf-8', errors='ignore') as f:
        return f.read(), None


sources = []
root_docs = list(docs_root.glob('*.txt')) + list(docs_root.glob('*.pdf'))
if root_docs:
    sources.append(("docs", root_docs))

for category in docs_root.iterdir():
    if category.is_dir():
        category_docs = list(category.glob('*.txt')) + list(category.glob('*.pdf'))
        if category_docs:
            sources.append((category.name, category_docs))

for source_name, source_docs in sources:
    print(f"\nProcessing {source_name}:")

    for doc in source_docs:
        print(f"  {doc.name}", end="")

        content, skip_reason = read_document_text(doc)
        if skip_reason:
            print(f" ({skip_reason})")
            continue

        if not content or not content.strip():
            print(" (skipped: no extractable text)")
            continue

        # Apply chunking strategy from Task 4!
        chunks = [content[i:i+500] for i in range(0, len(content), 400)]

        for i, chunk in enumerate(chunks):
            doc_id = f"{doc.stem}_{i}"
            # Apply embedding from Task 5!
            embedding = model.encode(chunk).tolist()

            # Store in database from Task 3!
            collection.add(
                ids=[doc_id],
                embeddings=[embedding],
                documents=[chunk],
                metadatas=[{"file": doc.name, "category": source_name}]
            )
            total_chunks += 1

        doc_count += 1
        print(f" ({len(chunks)} chunks)")

print("\n" + "="*50)
print(f"INGESTION COMPLETE!")
print(f"Statistics:")
print(f"   • Documents processed: {doc_count}")
print(f"   • Knowledge chunks: {total_chunks}")
print(f"   • AI IQ increased: +{doc_count*10} points")
print(f"\nValue delivered: $500K in searchable knowledge!")

# Save results
with open(workspace_root / 'ingest-complete.txt', 'w', encoding='utf-8') as f:
    f.write(f"DOCS:{doc_count},CHUNKS:{collection.count()}")