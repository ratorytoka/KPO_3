using Build.Shared;
using Build.Store;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddProblemDetails();
builder.Services.AddSingleton(new ArtifactStore(
    Path.GetFullPath(builder.Configuration["DataDirectory"] ?? "data/store")));

var app = builder.Build();
app.UseExceptionHandler();

app.MapPost("/internal/submissions", async ([FromForm] string? student, [FromForm] string? assignmentId,
    IFormFile? file, ArtifactStore store, CancellationToken ct) =>
{
    if (file is null)
        return Results.Problem(detail: "Выберите файл для сдачи.", statusCode: 400);

    student = student?.Trim() ?? "";
    assignmentId = assignmentId?.Trim() ?? "";
    string fileName = SubmissionRules.FileName(file.FileName);
    string? error = SubmissionRules.Validate(student, assignmentId, fileName);
    if (error is not null)
        return Results.Problem(detail: error, statusCode: 400);

    if (file.Length > SubmissionRules.MaxFileSize)
        return Results.Problem(detail: "Размер файла превышает 10 МиБ.", statusCode: 413);

    Submission submission = await store.SaveAsync(student, assignmentId, fileName, file, ct);
    return Results.Created($"/internal/submissions/{submission.Id}", submission);
}).DisableAntiforgery();

app.MapGet("/internal/submissions/{id:guid}", async (Guid id, ArtifactStore store, CancellationToken ct) =>
{
    Submission? submission = await store.FindAsync(id, ct);
    return submission is null
        ? Results.Problem(detail: "Сдача не найдена.", statusCode: 404)
        : Results.Ok(submission);
});

app.MapGet("/internal/artifacts/{id:guid}", (Guid id, ArtifactStore store) =>
{
    string path = store.ArtifactPath(id);
    return File.Exists(path)
        ? Results.File(path, "application/octet-stream")
        : Results.Problem(detail: "Артефакт не найден.", statusCode: 404);
});

app.Run();
