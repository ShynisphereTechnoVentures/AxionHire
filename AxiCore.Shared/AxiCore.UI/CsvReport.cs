using System.Text;
namespace AxiCore.UI;

public static class CsvReport
{
    public static string Format(IEnumerable<string> headers, IEnumerable<string[]> rows)
    {
        static string Cell(string? value)
        {
            value ??= "";
            // Prevent spreadsheet formula execution, including whitespace-prefixed formulas.
            if (value.TrimStart().StartsWith('=') || value.TrimStart().StartsWith('+') ||
                value.TrimStart().StartsWith('-') || value.TrimStart().StartsWith('@') ||
                value.StartsWith('\t') || value.StartsWith('\r')) value = "'" + value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
        var output = new StringBuilder();
        output.AppendLine(string.Join(",", headers.Select(Cell)));
        foreach (var row in rows) output.AppendLine(string.Join(",", row.Select(Cell)));
        return output.ToString();
    }
}
