namespace Build.Shared;

public sealed record Submission(
    Guid Id, string Student, string AssignmentId, string FileName, long Size, DateTimeOffset SubmittedAt);

public sealed record BuildReport(
    Submission Submission, string Status, bool Success, string[] Details, DateTimeOffset CheckedAt);

public sealed record AssignmentSummary(
    string AssignmentId, int Total, int Succeeded, int Failed, BuildReport[] Reports);

public static class SubmissionRules
{
    public const long MaxFileSize = 10 * 1024 * 1024;

    public static string FileName(string value) => Path.GetFileName(value.Replace('\\', '/'));

    public static bool ValidAssignmentId(string? value)
    {
        return !string.IsNullOrEmpty(value)
            && value.Length <= 80
            && char.IsLetterOrDigit(value[0])
            && value.All(c => char.IsLetterOrDigit(c) || c == '-' || c == '_' || c == '.');
    }

    public static string? Validate(string? student, string? assignmentId, string? fileName)
    {
        if (string.IsNullOrWhiteSpace(student) || student.Length > 120)
            return "Укажите имя студента длиной до 120 символов.";

        if (!ValidAssignmentId(assignmentId))
            return "Укажите ID задания (до 80 символов): буквы, цифры, дефис, точка или подчёркивание. Первый символ — буква или цифра.";

        if (string.IsNullOrWhiteSpace(fileName) || fileName.Length > 255 || fileName.Any(char.IsControl))
            return "Выберите файл с корректным именем.";

        return null;
    }
}
