using Build.Shared;

namespace Build.Store;

internal sealed class ArtifactStore(string directory)
{
    public async Task<Submission> SaveAsync(
        string student, string assignmentId, string fileName, IFormFile file, CancellationToken ct)
    {
        Guid id = Guid.NewGuid();
        Submission submission = new(id, student, assignmentId, fileName, file.Length, DateTimeOffset.UtcNow);
        string pending = Path.Combine(directory, $".pending-{id}");
        Directory.CreateDirectory(pending);

        try
        {
            await using (FileStream output = File.Create(Path.Combine(pending, "artifact.bin")))
            {
                await file.CopyToAsync(output, ct);
            }

            await JsonFiles.WriteAsync(Path.Combine(pending, "submission.json"), submission, ct);
            // файл и метаданные становятся доступны вместе
            Directory.Move(pending, Path.Combine(directory, id.ToString()));
            return submission;
        }
        finally
        {
            if (Directory.Exists(pending))
                Directory.Delete(pending, recursive: true);
        }
    }

    public Task<Submission?> FindAsync(Guid id, CancellationToken ct)
    {
        return JsonFiles.ReadAsync<Submission>(Path.Combine(directory, id.ToString(), "submission.json"), ct);
    }

    public string ArtifactPath(Guid id)
    {
        return Path.Combine(directory, id.ToString(), "artifact.bin");
    }
}
