using Build.Analysis;
using Build.Shared;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddProblemDetails();
builder.Services.AddSingleton(_ => new ReportStore(
    Path.GetFullPath(builder.Configuration["DataDirectory"] ?? "data/analysis")));
builder.Services.AddHttpClient<BuildAnalyzer>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["StoreUrl"] ?? "http://localhost:5001");
    client.Timeout = TimeSpan.FromSeconds(5);
});

var app = builder.Build();
app.UseExceptionHandler();

app.MapPost("/internal/submissions/{id:guid}/analyze", async (Guid id, BuildAnalyzer analyzer, CancellationToken ct) =>
{
    try
    {
        return Results.Ok(await analyzer.AnalyzeAsync(id, ct));
    }
    catch (ServiceException error)
    {
        return Results.Problem(detail: error.Message, statusCode: error.StatusCode);
    }
});

app.MapGet("/internal/submissions/{id:guid}/report", async (Guid id, ReportStore store, CancellationToken ct) =>
{
    BuildReport? report = await store.FindAsync(id, ct);
    return report is null
        ? Results.Problem(detail: "Отчёт ещё не сформирован или сдача не найдена.", statusCode: 404)
        : Results.Ok(report);
});

app.MapGet("/internal/assignments/{assignmentId}/reports", (string assignmentId, ReportStore store, CancellationToken ct) =>
    store.SummarizeAsync(assignmentId, ct));

app.Run();
