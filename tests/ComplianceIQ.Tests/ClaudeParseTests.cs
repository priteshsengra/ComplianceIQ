using ComplianceIQ.Api.Services;

namespace ComplianceIQ.Tests;

public class ClaudeParseTests
{
    [Fact]
    public void Parse_ToolUseResponse_ReturnsStructuredAnswer()
    {
        const string raw = """
        {
          "content": [
            { "type": "tool_use", "name": "submit_answer",
              "input": { "answerable": true, "answer": "EDD is required.", "sources": [1, 2], "confidence": "high" } }
          ]
        }
        """;

        var answer = ClaudeAnswerGenerator.Parse(raw);

        Assert.True(answer.Answerable);
        Assert.Equal("EDD is required.", answer.Answer);
        Assert.Equal(new[] { 1, 2 }, answer.Sources);
        Assert.Equal("high", answer.Confidence);
    }

    [Fact]
    public void Parse_MissingToolUse_Throws()
    {
        const string raw = """{ "content": [ { "type": "text", "text": "hello" } ] }""";

        Assert.Throws<InvalidOperationException>(() => ClaudeAnswerGenerator.Parse(raw));
    }

    [Fact]
    public void Parse_MissingOptionalFields_UsesSafeDefaults()
    {
        const string raw = """{ "content": [ { "type": "tool_use", "input": { } } ] }""";

        var answer = ClaudeAnswerGenerator.Parse(raw);

        Assert.False(answer.Answerable);
        Assert.Empty(answer.Sources);
        Assert.Equal("low", answer.Confidence);
    }
}