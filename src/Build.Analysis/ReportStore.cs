using Build.Shared;

namespace Build.Analysis;

internal sealed class ReportStore(string directory)
{
    private readonly object _saveLock = new();

    public Task<BuildReport?> FindAsync(Guid id, CancellationToken ct)
    {
        return JsonFiles.ReadAsync<BuildReport>(ReportPath(id), ct);
    }

    public async Task<BuildReport> SaveAsync(BuildReport report, CancellationToken ct)
    {
        Directory.CreateDirectory(directory);
        Guid id = report.Submission.Id;
        string path = ReportPath(id);
        string temporary = Path.Combine(directory, $".pending-{Guid.NewGuid()}");

        try
        {
            await JsonFiles.WriteAsync(temporary, report, ct);

            // под блокировкой сохраняем один рез-т по id
            lock (_saveLock)
            {
                if (!File.Exists(path))
                {
                    File.Move(temporary, path);
                    return report;
                }
            }

            return await FindAsync(id, ct) ?? throw new IOException("Не удалось прочитать сохранённый отчёт.");
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    public async Task<AssignmentSummary> SummarizeAsync(string assignmentId, CancellationToken ct)
    {
        List<BuildReport> reports = [];
        if (Directory.Exists(directory))
        {
            foreach (string path in Directory.EnumerateFiles(directory, "*.json"))
            {
                BuildReport? report = await JsonFiles.ReadAsync<BuildReport>(path, ct);
                if (report?.Submission.AssignmentId == assignmentId)
                    reports.Add(report);
            }
        }

        BuildReport[] sorted = reports.OrderByDescending(report => report.Submission.SubmittedAt)
            .ThenBy(report => report.Submission.Id)
            .ToArray();
        int succeeded = sorted.Count(report => report.Success);
        return new AssignmentSummary(assignmentId, sorted.Length, succeeded, sorted.Length - succeeded, sorted);
    }

    private string ReportPath(Guid id) => Path.Combine(directory, $"{id}.json");
}
