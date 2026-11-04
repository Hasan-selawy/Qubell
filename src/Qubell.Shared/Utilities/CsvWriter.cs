namespace Qubell.Shared.Utilities;

public static class CsvWriter
{
    public static string Cell(string? value)
    {
        value ??= "";
        if (value.Length > 0 && (value[0] is '\t' or '\r' or '\n' || value.TrimStart().FirstOrDefault() is '=' or '+' or '-' or '@')) { value = "'" + value; }
        return "\"" + value.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
    }
    public static string Row(IEnumerable<string?> cells) => string.Join(',', cells.Select(Cell)) + "\r\n";
}
