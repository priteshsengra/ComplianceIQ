using ComplianceIQ.Core.Services;
using ComplianceIQ.Infrastructure.Embeddings;
using ComplianceIQ.Infrastructure.Storage;

const int K = 3;
const float MinScore = 0.2f;    // same "not relevant" threshold the offline answerer uses
const double Gate = 0.7;        // fail the run if Hit@3 drops below this

var embedder = new HashingEmbeddingService();
var store = new InMemoryVectorStore();
var ingestion = new IngestionService(new InMemoryDocumentRepository(), embedder, store);

foreach (var (title, content) in Corpus.Documents)
    await ingestion.IngestAsync(title, content);

Console.WriteLine($"{"Question",-60} {"Expected",-24} {"Rank",4}  Top1 (score)");
Console.WriteLine(new string('-', 120));

var ranks = new List<int?>();
var top1Hits = 0;

foreach (var (question, expected) in Corpus.Golden)
{
    var queryVector = await embedder.EmbedAsync(question);
    var results = await store.SearchAsync(queryVector, topK: 10);
    var titles = results.Select(r => r.DocumentTitle).Distinct().ToList();

    var rank = RetrievalMetrics.FirstRelevantRank(titles, expected);
    ranks.Add(rank);
    if (rank == 1) top1Hits++;

    var top = results.FirstOrDefault();
    Console.WriteLine(
        $"{Trim(question, 60),-60} {expected,-24} {(rank?.ToString() ?? "-"),4}  {top?.DocumentTitle} ({top?.Score:F2})");
}

Console.WriteLine();
Console.WriteLine("Out-of-scope questions (should be rejected: top score < " + MinScore + ")");
var rejected = 0;
foreach (var question in Corpus.OutOfScope)
{
    var queryVector = await embedder.EmbedAsync(question);
    var results = await store.SearchAsync(queryVector, topK: 1);
    var score = results.FirstOrDefault()?.Score ?? 0f;
    var ok = score < MinScore;
    if (ok) rejected++;
    Console.WriteLine($"  {(ok ? "REJECTED" : "LEAKED  ")}  {question}  (top score {score:F2})");
}

var hitAtK = RetrievalMetrics.HitRateAtK(ranks, K);
Console.WriteLine();
Console.WriteLine($"Questions      : {ranks.Count}");
Console.WriteLine($"Hit@1          : {top1Hits / (double)ranks.Count:P0}");
Console.WriteLine($"Hit@{K} (Recall@{K}): {hitAtK:P0}");
Console.WriteLine($"MRR            : {RetrievalMetrics.MeanReciprocalRank(ranks):F2}");
Console.WriteLine($"Out-of-scope rejected: {rejected}/{Corpus.OutOfScope.Length}");

var passed = hitAtK >= Gate;
Console.WriteLine(passed ? $"PASS (Hit@{K} >= {Gate:P0})" : $"FAIL (Hit@{K} < {Gate:P0})");
return passed ? 0 : 1;

static string Trim(string s, int max) => s.Length <= max ? s : s[..(max - 1)] + "~";

static class Corpus
{
    public static readonly (string Title, string Content)[] Documents =
    [
        ("PEP Policy", "Enhanced due diligence is required for all politically exposed persons before onboarding. Senior management approval must be obtained and the source of wealth must be verified. PEP relationships are reviewed every twelve months."),
        ("Sanctions Policy", "All customers must be screened against sanctions watchlists at onboarding and daily thereafter. Any potential match must be escalated to the compliance team within 24 hours."),
        ("Data Privacy Policy", "Personal data must be encrypted at rest and in transit. Employees must complete annual data privacy training. Any data breach must be reported to the privacy officer within 72 hours."),
        ("Record Retention Policy", "Customer identification records must be retained for five years after the end of the business relationship. Transaction records must be kept for seven years. Records may only be destroyed after approval from the compliance officer."),
        ("Transaction Monitoring Policy", "Transactions above ten thousand dollars must be flagged for review. Unusual patterns such as structuring or rapid movement of funds must generate an alert. Alerts must be investigated within five business days."),
        ("Whistleblower Policy", "Employees may report suspected misconduct anonymously through the ethics hotline. Retaliation against anyone who reports in good faith is strictly prohibited. All reports are investigated by the internal audit team.")
    ];

    public static readonly (string Question, string Expected)[] Golden =
    [
        ("What approval is needed for politically exposed persons?", "PEP Policy"),
        ("How often are PEP relationships reviewed?", "PEP Policy"),
        ("When must customers be screened against watchlists?", "Sanctions Policy"),
        ("How quickly must a potential sanctions match be escalated?", "Sanctions Policy"),
        ("How long must customer identification records be retained?", "Record Retention Policy"),
        ("How soon must a data breach be reported?", "Data Privacy Policy"),
        ("Is personal data encrypted?", "Data Privacy Policy"),
        ("Can employees report misconduct anonymously?", "Whistleblower Policy"),
        ("Who investigates alerts about unusual patterns?", "Transaction Monitoring Policy"),
        // Hard cases: little word overlap, so a lexical embedder is expected to struggle
        ("What transaction amount triggers a review?", "Transaction Monitoring Policy"),
        ("What happens to staff who raise concerns?", "Whistleblower Policy")
    ];

    public static readonly string[] OutOfScope =
    [
        "What is the office dress code?",
        "Which cafeteria serves lunch?",
        "How do I reset my laptop password?"
    ];
}