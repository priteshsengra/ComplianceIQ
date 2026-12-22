# ComplianceIQ: Architecture and File Reference

This document explains how the solution is organised, **which project is the client and which is the server**, what every file does, and how a request flows through the system.

## 1. Who is the client and who is the server?

"Client" and "server" depend on which connection you look at. There are three connections:

| # | Connection | Client | Server | Protocol |
|---|---|---|---|---|
| 1 | Caller to API | Postman, PowerShell `Invoke-RestMethod`, a future web UI | **ComplianceIQ.Api** (port 5200) | REST over HTTP, JSON |
| 2 | API to retrieval service | **ComplianceIQ.Api** | **ComplianceIQ.Retrieval** (port 5100) | gRPC over HTTP/2, Protobuf |
| 3 | API to LLM | **ComplianceIQ.Api** | Anthropic Messages API (hosted by Anthropic) | HTTPS, JSON (only when an API key is set) |

Consequences:

- `ComplianceIQ.Api` is a **server** for outside callers and a **client** of two other systems. It is the gateway.
- `ComplianceIQ.Retrieval` is a pure **server**. It never calls anything else.
- Claude is **not** part of our solution. It is an external service reached only from the API.

The gRPC link is also the reason `retrieval.proto` is compiled twice from one file: with `GrpcServices="Server"` in Retrieval and `GrpcServices="Client"` in Api.

## 2. Solution layout and dependencies

```
ComplianceIQ.slnx
 src/
   ComplianceIQ.Core            (no dependencies)
   ComplianceIQ.Infrastructure  -> Core
   ComplianceIQ.Retrieval       -> Core, Infrastructure        [gRPC server]
   ComplianceIQ.Api             -> Core, Infrastructure        [REST server, gRPC client]
   ComplianceIQ.Eval            -> Core, Infrastructure        [console tool]
   ComplianceIQ.McpServer       -> Core                        [placeholder]
 tests/
   ComplianceIQ.Tests           -> Core, Infrastructure, Api
```

The rule: **dependencies point inward to Core.** Core defines interfaces, outer projects implement or use them. This keeps domain logic free of frameworks and makes everything testable with fakes.

## 3. Component diagram

```mermaid
flowchart LR
    C[Client: Postman / PowerShell / UI]
    subgraph API[ComplianceIQ.Api  :5200]
        CT[Controllers]
        AS[AskService]
        GR[GrpcRetriever]
        AG{{IAnswerGenerator}}
    end
    subgraph RET[ComplianceIQ.Retrieval  :5100]
        GS[RetrievalGrpcService]
        IS[IngestionService]
        VS[(InMemoryVectorStore)]
        DR[(InMemoryDocumentRepository)]
        EM[HashingEmbeddingService]
    end
    CL[(Anthropic API)]

    C -- REST --> CT
    CT --> AS --> GR -- gRPC --> GS
    AS --> AG
    AG -- offline: ExtractiveAnswerGenerator --> AS
    AG -- key set: ClaudeAnswerGenerator --> CL
    GS --> IS --> EM
    IS --> VS
    IS --> DR
    GS --> VS
```

## 4. Request flows

### 4.1 Ingest a document: `POST /documents`

1. `DocumentsController` validates the body (title and content required) and calls the gRPC method `IngestDocument` with a 10-second deadline.
2. `RetrievalGrpcService` checks the request again and calls `IngestionService.IngestAsync`.
3. `IngestionService` creates a `Document`, splits the text with `TextChunker` (120 words, 20 overlap), and calls `Document.ReplaceChunks`.
4. For each chunk, `HashingEmbeddingService` produces a vector and `InMemoryVectorStore` stores a `VectorRecord`.
5. The document is marked `Embedded` and saved in `InMemoryDocumentRepository`.
6. The API returns `201 Created` with the id and chunk count.

### 4.2 Ask a question: `POST /ask`

1. `AskController` validates the request (`question` at least 3 characters, `topK` 1 to 10).
2. `AskService` calls `GrpcRetriever`, which calls the gRPC method `Search` with a 5-second deadline.
3. `RetrievalGrpcService` embeds the query and asks `InMemoryVectorStore` for the top-k chunks by cosine similarity.
4. If no chunks come back, the API answers "No documents have been ingested yet" and **does not call the model**.
5. Otherwise `AskService` passes the question and numbered passages to the `IAnswerGenerator`:
   - **Offline mode** (no API key): `ExtractiveAnswerGenerator` returns the best chunk if its score is at least 0.2, otherwise "not answerable".
   - **Claude mode** (API key set): `ClaudeAnswerGenerator` calls Anthropic with a forced `submit_answer` tool call and parses the structured result.
6. `AskService` applies guardrails: it keeps only citation numbers that match a passage that was actually sent, and withholds an "answerable" answer that has no valid citation.
7. The API returns the answer, confidence and citations.

## 5. File-by-file reference

### 5.1 Repository root

| File | Purpose |
|---|---|
| `ComplianceIQ.slnx` | Solution file (new XML solution format in the .NET 10 SDK). Lists all projects. |
| `global.json` | Pins the SDK to 10.0.x so the .NET 11 SDK on the machine is not used by accident. |
| `Directory.Build.props` | Shared MSBuild settings for every project: `net10.0`, nullable enabled, implicit usings, latest C#. |
| `.gitignore` / `.editorconfig` | Git exclusions (bin/obj, user files) and shared code style rules. |
| `README.md` | Project overview and run instructions. |
| `docs/ARCHITECTURE.md` | This document. |

### 5.2 `src/ComplianceIQ.Core` (domain, no dependencies)

| File | Purpose |
|---|---|
| `Entities/Document.cs` | **Aggregate root.** A compliance document with title, content, status and chunks. Validates input in `Create`, replaces chunks through `ReplaceChunks` (blank texts skipped, indexes renumbered from 0), and `MarkEmbedded` sets the final status. Private setters protect invariants. IDs use `Guid.CreateVersion7()` (time-ordered). |
| `Entities/Chunk.cs` | One piece of a document: id, document id, index, text. Created only through the document (`internal Create`). |
| `Entities/DocumentStatus.cs` | Enum: `Uploaded`, `Chunked`, `Embedded`. |
| `Abstractions/IDocumentRepository.cs` | Contract for saving and loading documents (add, get, list, update, delete). |
| `Abstractions/IEmbeddingService.cs` | Contract for turning text into a vector. |
| `Abstractions/IVectorStore.cs` | Contract for storing and searching vectors. Also defines the records `VectorRecord` (what is stored) and `ScoredChunk` (a search hit). |
| `Services/TextChunker.cs` | Splits text into word-based chunks with overlap, so an idea crossing a boundary is not lost. |
| `Services/VectorMath.cs` | Cosine similarity between two vectors. |
| `Services/IngestionService.cs` | Orchestrates ingest: create document, chunk, embed each chunk, store vectors, save document. Depends only on interfaces. |
| `Services/RetrievalMetrics.cs` | Evaluation maths: first relevant rank, Hit Rate@K, Mean Reciprocal Rank. |

### 5.3 `src/ComplianceIQ.Infrastructure` (implementations)

| File | Purpose |
|---|---|
| `Embeddings/HashingEmbeddingService.cs` | Local, key-free embedder. Lower-cases text, drops short words and stop words, hashes each word (FNV-1a) into one of 512 buckets, then length-normalises. It is **lexical**, not semantic. Replace it with a real embedding model to improve recall on paraphrases. |
| `Storage/InMemoryVectorStore.cs` | Thread-safe dictionary of vectors. Search computes cosine similarity against every record and returns the top-k. Stand-in for pgvector. |
| `Storage/InMemoryDocumentRepository.cs` | Thread-safe dictionary of documents. Stand-in for EF Core and PostgreSQL. |

### 5.4 `src/ComplianceIQ.Retrieval` (gRPC server, port 5100)

| File | Purpose |
|---|---|
| `Protos/retrieval.proto` | The **gRPC contract**: service `RetrievalService` with `IngestDocument`, `Search`, `ListDocuments` and their messages. C# namespace `ComplianceIQ.Contracts`. Single source of truth, also compiled by the Api as a client. |
| `Services/RetrievalGrpcService.cs` | Implements the three RPCs. Validates input (returns `InvalidArgument`), clamps `topK` and page sizes, and maps domain objects to Protobuf messages. |
| `Program.cs` | Registers gRPC, the singleton embedder, vector store, repository and `IngestionService`; maps the gRPC service. |
| `appsettings.json` | Configures Kestrel for HTTP/2 without TLS (needed for plain-HTTP gRPC in development). |
| `ComplianceIQ.Retrieval.csproj` | References `retrieval.proto` with `GrpcServices="Server"`. |

### 5.5 `src/ComplianceIQ.Api` (REST server and gRPC client, port 5200)

| File | Purpose |
|---|---|
| `Controllers/DocumentsController.cs` | `POST /documents` and `GET /documents`. Calls Retrieval over gRPC with deadlines. Maps gRPC `InvalidArgument` to HTTP 400 with a problem-details body. |
| `Controllers/AskController.cs` | `POST /ask`. Validates the request model and delegates to `AskService`. |
| `Services/Contracts.cs` | API-side records and interfaces: `RetrievedChunk`, `LlmAnswer`, `Citation`, `AskResponse`, `IRetriever`, `IAnswerGenerator`. |
| `Services/GrpcRetriever.cs` | `IRetriever` implementation that calls the Retrieval service over gRPC (5-second deadline). |
| `Services/AskService.cs` | The core use case: retrieve, generate, then apply guardrails (valid citations only; withhold unsupported answers). |
| `Services/ClaudeAnswerGenerator.cs` | `IAnswerGenerator` that calls the Anthropic Messages API. Builds the prompt (numbered passages in `<context>`), defines the `submit_answer` tool and forces it with `tool_choice`. `Parse` extracts the `tool_use` block defensively. Also defines `AnthropicOptions`. |
| `Services/ExtractiveAnswerGenerator.cs` | Offline `IAnswerGenerator`. Not an LLM: returns the best-scoring chunk (score at least 0.2) and cites it. Used when no API key is configured. |
| `Program.cs` | Registers controllers, the gRPC client, and chooses the answer generator: offline if there is no `Anthropic:ApiKey` (or `Answerer:Offline=true`), otherwise Claude. Prints the chosen mode at startup. |
| `ComplianceIQ.Api.csproj` | References the same `retrieval.proto` with `GrpcServices="Client"`. |

### 5.6 `src/ComplianceIQ.Eval` (console tool)

| File | Purpose |
|---|---|
| `Program.cs` | Ingests six sample policies, runs 11 golden questions (including two deliberately hard, low-word-overlap ones), prints rank and score per question, tests 3 out-of-scope questions against the 0.2 threshold, then prints Hit@1, Hit@3, MRR and a PASS/FAIL gate (Hit@3 at least 70%). Exit code 1 on failure. Contains the `Corpus` of documents and questions. |

### 5.7 `src/ComplianceIQ.McpServer`

Template console application. **Not implemented.** Reserved for exposing `search_documents` as a Model Context Protocol tool.

### 5.8 `tests/ComplianceIQ.Tests` (40 xUnit tests)

| File | What it verifies |
|---|---|
| `Core/DocumentTests.cs` | Creation defaults, blank title/content rejected, chunk numbering, replacing chunks, status reset. |
| `Core/TextChunkerTests.cs` | Single chunk for short text, overlapping chunks for long text, invalid sizes, blank text. |
| `Core/VectorMathTests.cs` | Cosine similarity for identical, orthogonal, zero and mismatched vectors. |
| `Core/RetrievalMetricsTests.cs` | Rank lookup, Hit Rate@K, MRR, empty input. |
| `RetrievalTests.cs` | Embedder is deterministic and normalised; ingest then search returns the right document first; ingest marks the document embedded. |
| `AskServiceTests.cs` | No chunks means no model call; source numbers map to citations; out-of-range citations dropped; unsupported answers withheld; blank question rejected. Uses fake retriever and generator. |
| `ClaudeParseTests.cs` | Parsing a `tool_use` response, failing when it is missing, safe defaults for missing fields. |
| `ExtractiveAnswerGeneratorTests.cs` | Relevant chunk cited, low scores rejected, best chunk chosen with the correct passage number. |

## 6. Configuration

| Setting | Where | Meaning |
|---|---|---|
| `Anthropic:ApiKey` | user secrets / environment variable | Enables Claude mode. Absent means offline mode. Never commit it. |
| `Anthropic:Model` | configuration | Model name sent to the API (default `claude-sonnet-5-5`). |
| `Anthropic:MaxTokens` | configuration | Output token cap (default 1024). |
| `Answerer:Offline` | configuration | `true` forces offline mode even if a key exists. |
| `Retrieval:Address` | configuration | gRPC address of the Retrieval service (default `http://localhost:5100`). |

## 7. Key design decisions and why

| Decision | Reason |
|---|---|
| Core has no dependencies; everything external is an interface | Domain logic is testable without a network or database; implementations are swappable. |
| gRPC between Api and Retrieval, REST for outside callers | gRPC gives a typed contract, generated clients, deadlines and streaming for internal calls. REST is simplest for external consumers. |
| Deadlines on every gRPC call | A slow service cannot hang the API. |
| Forced tool call for structured output | The response is schema-shaped JSON, not free text to scrape. |
| Guardrails in code (citation check, withhold unsupported answers) | A prompt instruction is a request, code is an enforcement. |
| Retrieved text treated as untrusted | Documents can contain prompt-injection instructions. |
| Offline answerer behind the same interface | Demos and tests run with no key and no cost; the Claude path is a one-line configuration change. |
| Threshold of 0.2 for "not found" | Separates most out-of-scope questions, but scores overlap for some in-scope ones. The eval shows this trade-off. |

## 8. Known limitations

- Lexical embeddings miss synonyms and paraphrases.
- In-memory storage: data is lost on restart and not shared across instances.
- No authentication, rate limiting or PII redaction.
- Small, author-written evaluation set.
- The live Claude call has been implemented and its parsing unit-tested, but the default demo uses the offline answerer.

## 9. Extension points

| To add | Implement | Registered in |
|---|---|---|
| Real embeddings | A class implementing `IEmbeddingService` | `Retrieval/Program.cs` |
| PostgreSQL + pgvector | `IVectorStore` and `IDocumentRepository` implementations (EF Core and Dapper/ADO.NET) | `Retrieval/Program.cs` |
| Streaming answers | A SignalR hub in the Api that relays streamed model output | `Api/Program.cs` |
| MCP tool | `search_documents` tool in `ComplianceIQ.McpServer` | new project code |
| Other LLM | A class implementing `IAnswerGenerator` | `Api/Program.cs` |
