using Build.Shared;

namespace Build.Analysis;

internal sealed class BuildAnalyzer(HttpClient store, ReportStore reports)
{
    public async Task<BuildReport> AnalyzeAsync(Guid id, CancellationToken ct)
    {
        BuildReport? existing = await reports.FindAsync(id, ct);
        if (existing is not null)
            return existing;

        // файл и метаданные берём из store по id сдачи
        Submission submission = await ServiceResponse.ReadJsonAsync<Submission>(
            store.GetAsync($"/internal/submissions/{id}", ct), "Store", ct);
        byte[] file = await ServiceResponse.ReadFileAsync(
            store.GetAsync($"/internal/artifacts/{id}", ct), "Store", ct);

        CheckResult result = BuildCheck.Run(submission.FileName, file);
        BuildReport report = new(submission, result.Success ? "succeeded" : "failed",
            result.Success, [result.Detail], DateTimeOffset.UtcNow);
        return await reports.SaveAsync(report, ct);
    }
}
