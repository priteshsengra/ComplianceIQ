using System.ComponentModel.DataAnnotations;
using ComplianceIQ.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ComplianceIQ.Api.Controllers;

public sealed class AskRequest
{
    [Required, MinLength(3)] public string Question { get; init; } = "";
    [Range(1, 10)] public int TopK { get; init; } = 4;
}

[ApiController]
[Route("ask")]
public class AskController(AskService askService) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<AskResponse>> Ask(AskRequest request, CancellationToken ct)
        => Ok(await askService.AskAsync(request.Question, request.TopK, ct));
}