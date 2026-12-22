# ComplianceIQ

A small **retrieval-augmented generation (RAG)** service for compliance documents, built with **.NET 10**.
Upload policy documents, ask questions in plain language, and get an answer **with citations** back to the source passages.

> Proof-of-concept. It runs end to end locally with no database and no API key. See [Limitations](#limitations).

## What it does

1. **Ingest:** a document is split into overlapping chunks, each chunk is turned into a vector (embedding) and stored.
2. **Retrieve:** a question is embedded and the most similar chunks are found with cosine similarity.
3. **Generate:** the question and the retrieved chunks are sent to an answer generator (Claude, or an offline fallback) that must answer **only from those passages** and cite them.
4. **Validate:** the API drops citations that don't point at a real retrieved chunk and withholds answers it cannot tie to a source.

Nothing is searched on the internet. The only data source is the documents you upload.

## Architecture

```
 Client (Postman / PowerShell / future UI)
        |  REST  (HTTP/1.1, JSON)
        v
 +-----------------------+   gRPC (HTTP/2, Protobuf)   +---------------------------+
 |  ComplianceIQ.Api     | --------------------------> |  ComplianceIQ.Retrieval   |
 |  REST server          |                             |  gRPC server              |
 |  gRPC client          |                             |  chunk, embed, search     |
 |  AskService           |                             |  in-memory vector store   |
 +-----------+-----------+                             +---------------------------+
             |
             |  HTTPS (only when an API key is configured)
             v
      Anthropic Messages API  (forced tool call -> structured JSON answer)
```

| Project | Role |
|---|---|
| `ComplianceIQ.Api` | **REST server** for outside callers. **gRPC client** of Retrieval. HTTPS client of Anthropic. Port 5200. |
| `ComplianceIQ.Retrieval` | **gRPC server**. Owns documents and vectors. Port 5100. |
| `ComplianceIQ.Core` | Domain entities, interfaces and pure logic. No dependencies. |
| `ComplianceIQ.Infrastructure` | Implementations of the Core interfaces (embedder, in-memory stores). |
| `ComplianceIQ.Eval` | Console tool that measures retrieval quality (hit rate, MRR). |
| `ComplianceIQ.McpServer` | Placeholder for a future MCP server. Not implemented yet. |
| `ComplianceIQ.Tests` | xUnit tests (40). |

Full file-by-file reference: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).

## Tech stack

C# / .NET 10, ASP.NET Core (controllers), gRPC + Protobuf, xUnit, System.Text.Json.
Answer generation: Anthropic Messages API with forced tool use for structured output.

## Prerequisites

- .NET 10 SDK (`dotnet --version` should print `10.0.x`)
- Git
- Optional: an Anthropic API key (without one, the API uses an offline extractive answerer)

## Run it

Build and test:

```powershell
dotnet build
dotnet test
```

Start the two services in two terminals:

```powershell
# Terminal 1: gRPC retrieval service
dotnet run --project src/ComplianceIQ.Retrieval --urls http://localhost:5100

# Terminal 2: REST API
dotnet run --project src/ComplianceIQ.Api --urls http://localhost:5200
```

The API prints its mode at startup: `Answer mode: OFFLINE (extractive, no LLM)` or `Answer mode: Claude API`.

### Try it (PowerShell)

```powershell
Invoke-RestMethod -Method Post http://localhost:5200/documents -ContentType "application/json" -Body '{"title":"PEP Policy","content":"Enhanced due diligence is required for all politically exposed persons before onboarding. Senior management approval must be obtained and the source of wealth must be verified. PEP relationships are reviewed every twelve months."}'

Invoke-RestMethod -Method Post http://localhost:5200/ask -ContentType "application/json" -Body '{"question":"What is required before onboarding a politically exposed person?"}' | ConvertTo-Json -Depth 5
```

Data is kept in memory, so documents must be re-uploaded after restarting the Retrieval service.

### Use Claude for answers

Store the key as a user secret (never in a file that is committed):

```powershell
dotnet user-secrets init --project src/ComplianceIQ.Api
dotnet user-secrets set "Anthropic:ApiKey" "sk-ant-..." --project src/ComplianceIQ.Api
```

Restart the API. Optional settings: `Anthropic:Model`, `Anthropic:MaxTokens`, `Answerer:Offline=true` (force offline mode), `Retrieval:Address` (gRPC address).

## REST API

| Method | Route | Purpose |
|---|---|---|
| `POST` | `/documents` | Ingest a document (`title`, `content`). Returns id and chunk count. |
| `GET` | `/documents?skip=0&take=20` | List ingested documents. |
| `POST` | `/ask` | Ask a question (`question`, optional `topK` 1-10). Returns answer, confidence, citations. |

Response shape of `/ask`:

```json
{
  "answer": "...",
  "answerable": true,
  "confidence": "medium",
  "citations": [
    { "documentTitle": "PEP Policy", "chunkIndex": 0, "excerpt": "...", "score": 0.40 }
  ]
}
```

## Evaluation

```powershell
dotnet run --project src/ComplianceIQ.Eval
```

Ingests six sample policies, asks 11 golden questions plus 3 out-of-scope questions, and prints Hit@1, Hit@3, MRR and how many out-of-scope questions were rejected. It exits non-zero if Hit@3 falls below 70%, so it can gate a CI build.

Last run with the local lexical embedder: Hit@3 91%, MRR 0.93, 3/3 out-of-scope rejected. The one miss is a synonym question ("staff who raise concerns" vs "employees ... report"), which is the expected weakness of a lexical embedder. The question set is small and written by the author, so treat it as a demonstration of the method, not a benchmark.

## Design decisions

- **Core has no dependencies.** Embedder, vector store, repository and answer generator are all interfaces, so implementations can be swapped and tests never need a network.
- **gRPC between services, REST at the edge.** Internal calls get a strict contract, generated clients and deadlines. External callers get plain JSON.
- **Structured output via a forced tool call.** Claude must return a `submit_answer` tool call (answerable, answer, sources, confidence), which is parsed defensively.
- **Guardrails in code, not only in the prompt.** Retrieved text is treated as untrusted. Out-of-range citations are dropped. An "answerable" reply with no valid source is withheld.

## Limitations

- The embedder is **lexical** (hashed bag of words), not semantic. Synonyms and paraphrases retrieve poorly.
- Storage is **in memory**. There is no database and no persistence.
- No authentication, rate limiting or PII redaction.
- The Claude path is implemented and its response parsing is unit-tested. The default demo uses the offline answerer.
- Not implemented: MCP server, SignalR streaming, pgvector, background ingestion.

## Roadmap

1. Real embedding model behind `IEmbeddingService`, then re-run the eval to measure the gain.
2. PostgreSQL + pgvector (EF Core for relational data, Dapper/ADO.NET for vector queries).
3. Hybrid search (keyword + vector) and a reranker.
4. SignalR endpoint that streams the answer token by token.
5. MCP server exposing `search_documents` as a tool.
6. Authentication, rate limiting, observability, and the eval running in CI.

## Git workflow

`main` is protected by a ruleset (pull requests only). Work happens on `phase-N-*` branches, merged into `develop` through pull requests.

## Security note

Never commit API keys. Use `dotnet user-secrets` locally and environment variables or a secrets manager when deployed.
