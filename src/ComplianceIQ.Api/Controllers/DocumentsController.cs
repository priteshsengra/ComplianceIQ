using System.ComponentModel.DataAnnotations;
using ComplianceIQ.Contracts;
using Grpc.Core;
using Microsoft.AspNetCore.Mvc;

namespace ComplianceIQ.Api.Controllers;

public sealed class CreateDocumentRequest
{
    [Required, MinLength(1)] public string Title { get; init; } = "";
    [Required, MinLength(1)] public string Content { get; init; } = "";
}

[ApiController]
[Route("documents")]
public class DocumentsController(RetrievalService.RetrievalServiceClient client) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(CreateDocumentRequest request, CancellationToken ct)
    {
        try
        {
            var reply = await client.IngestDocumentAsync(
                new IngestRequest { Title = request.Title, Content = request.Content },
                deadline: DateTime.UtcNow.AddSeconds(10),
                cancellationToken: ct);

            return Created($"/documents/{reply.DocumentId}",
                new { id = reply.DocumentId, title = reply.Title, chunks = reply.ChunkCount });
        }
        catch (RpcException ex) when (ex.StatusCode == Grpc.Core.StatusCode.InvalidArgument)
        {
            return BadRequest(new ProblemDetails { Title = "Invalid document", Detail = ex.Status.Detail });
        }
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] int skip = 0, [FromQuery] int take = 20, CancellationToken ct = default)
    {
        var reply = await client.ListDocumentsAsync(
            new ListDocumentsRequest { Skip = skip, Take = take },
            deadline: DateTime.UtcNow.AddSeconds(5),
            cancellationToken: ct);

        return Ok(reply.Documents.Select(d => new { id = d.Id, title = d.Title, status = d.Status, chunks = d.ChunkCount }));
    }
}