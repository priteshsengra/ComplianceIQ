using ComplianceIQ.Core.Abstractions;
using ComplianceIQ.Core.Services;
using ComplianceIQ.Infrastructure.Embeddings;
using ComplianceIQ.Infrastructure.Storage;
using ComplianceIQ.Retrieval.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddGrpc();
builder.Services.AddSingleton<IEmbeddingService>(new HashingEmbeddingService());
builder.Services.AddSingleton<IVectorStore, InMemoryVectorStore>();
builder.Services.AddSingleton<IDocumentRepository, InMemoryDocumentRepository>();
builder.Services.AddSingleton<IngestionService>();

var app = builder.Build();

app.MapGrpcService<RetrievalGrpcService>();
app.MapGet("/", () => "ComplianceIQ Retrieval gRPC service");

app.Run();