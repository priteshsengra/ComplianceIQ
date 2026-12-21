using ComplianceIQ.Api.Services;
using ComplianceIQ.Contracts;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

builder.Services.AddGrpcClient<RetrievalService.RetrievalServiceClient>(o =>
    o.Address = new Uri(builder.Configuration["Retrieval:Address"] ?? "http://localhost:5100"));

builder.Services.Configure<AnthropicOptions>(builder.Configuration.GetSection("Anthropic"));
builder.Services.AddHttpClient<IAnswerGenerator, ClaudeAnswerGenerator>(c =>
    c.Timeout = TimeSpan.FromSeconds(60));

builder.Services.AddScoped<IRetriever, GrpcRetriever>();
builder.Services.AddScoped<AskService>();

var app = builder.Build();

app.UseExceptionHandler();
if (app.Environment.IsDevelopment()) app.MapOpenApi();
app.MapControllers();

app.Run();