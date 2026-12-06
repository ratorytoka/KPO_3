using Build.Shared;
using Microsoft.AspNetCore.Mvc;

namespace Build.Gateway;

internal static class SubmissionEndpoints
{
    public static void MapSubmissionEndpoints(this WebApplication app)
    {
        RouteGroupBuilder api = app.MapGroup("").WithTags("ВышBuild");
        api.MapPost("/submissions", SubmitAsync)
            .DisableAntiforgery()
            .WithSummary("Сдать работу и получить отчёт")
            .Produces<BuildReport>(201)
            .ProducesProblem(400).ProducesProblem(413)
            .ProducesProblem(502).ProducesProblem(503).ProducesProblem(504);

        api.MapGet("/submissions/{id:guid}/report", (Guid id, IHttpClientFactory clients, CancellationToken ct) =>
            GetFromAnalyzeAsync<BuildReport>($"/internal/submissions/{id}/report", clients, ct))
            .WithSummary("Получить отчёт о сдаче")
            .Produces<BuildReport>().ProducesProblem(404)
            .ProducesProblem(502).ProducesProblem(503).ProducesProblem(504);

        api.MapGet("/assignments/{assignmentId}/reports", GetSummaryAsync)
            .WithSummary("Получить отчёты и сводку по заданию")
            .Produces<AssignmentSummary>().ProducesProblem(400)
            .ProducesProblem(502).ProducesProblem(503).ProducesProblem(504);
    }

    private static async Task<IResult> SubmitAsync([FromForm] string? student, [FromForm] string? assignmentId,
        IFormFile? file, IHttpClientFactory clients, CancellationToken ct)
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

        using MultipartFormDataContent form = new();
        form.Add(new StringContent(student), "student");
        form.Add(new StringContent(assignmentId), "assignmentId");
        form.Add(new StreamContent(file.OpenReadStream()), "file", fileName);

        bool saved = false;
        try
        {
            // store возвращает id сдачи перед вызовом анализа
            using HttpClient store = clients.CreateClient("Store");
            Submission submission = await ServiceResponse.ReadJsonAsync<Submission>(
                store.PostAsync("/internal/submissions", form, ct), "Store", ct);
            saved = true;

            using HttpClient analyze = clients.CreateClient("Analyze");
            BuildReport report = await ServiceResponse.ReadJsonAsync<BuildReport>(
                analyze.PostAsync($"/internal/submissions/{submission.Id}/analyze", null, ct), "Analyze", ct);
            return Results.Created($"/submissions/{submission.Id}/report", report);
        }
        catch (ServiceException failure)
        {
            string detail = saved ? $"Сдача сохранена. {failure.Message}" : failure.Message;
            return Results.Problem(detail: detail, statusCode: failure.StatusCode);
        }
    }

    private static async Task<IResult> GetSummaryAsync(
        string assignmentId, IHttpClientFactory clients, CancellationToken ct)
    {
        if (!SubmissionRules.ValidAssignmentId(assignmentId))
            return Results.Problem(detail: "Некорректный ID задания.", statusCode: 400);

        string path = $"/internal/assignments/{Uri.EscapeDataString(assignmentId)}/reports";
        return await GetFromAnalyzeAsync<AssignmentSummary>(path, clients, ct);
    }

    private static async Task<IResult> GetFromAnalyzeAsync<T>(
        string path, IHttpClientFactory clients, CancellationToken ct)
    {
        try
        {
            using HttpClient analyze = clients.CreateClient("Analyze");
            T result = await ServiceResponse.ReadJsonAsync<T>(analyze.GetAsync(path, ct), "Analyze", ct);
            return Results.Ok(result);
        }
        catch (ServiceException error)
        {
            return Results.Problem(detail: error.Message, statusCode: error.StatusCode);
        }
    }
}
