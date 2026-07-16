Set-Location D:\

New-Item -ItemType Directory -Force -Path ai-rag
Set-Location ai-rag

python -m venv .venv
.\.venv\Scripts\Activate.ps1

pip install uv
uv pip install chromadb sentence-transformers openai flask

"READY" | Out-File rag-setup-complete.txt

#=============================
cd D:\ai-rag\docs
dir
(Get-ChildItem -Recurse -Filter *.pdf).Count

#=============================
Set-Location D:\ai-rag\docs

Get-ChildItem -Force

(Get-ChildItem -Recurse -Filter *.pdf).Count

(Get-ChildItem -Recurse -Filter *.pdf).Count | Out-File D:\ai-rag\doc-count.txt

#================================
python .\init_vectordb.py
python .\chunking.py
python .\embeddings.py
python .\ingest_documents.py
python .\search.py
python .\rag_pipeline.py