using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

// Compiles and invokes checked-in trusted reference solutions only. Never accepts student code.
public class LibraryValidation
{
    public static void Main()
    {
        var folder = Path.Combine(Directory.GetCurrentDirectory(), "content/axiforge/foundation-v1");
        var manifest = File.ReadAllBytes(Path.Combine(folder, "problems.json"));
        using var doc = JsonDocument.Parse(manifest);
        var results = new List<object>();
        int cases = 0;
        foreach (var problem in doc.RootElement.EnumerateArray())
        {
            string slug = problem.GetProperty("slug").GetString();
            var type = Assembly.GetExecutingAssembly().GetType("Reference_" + slug.Replace('-', '_'))
                ?? throw new InvalidOperationException("Missing C# solution: " + slug);
            var solve = type.GetMethod("Solve");
            int passed = 0;
            foreach (var test in problem.GetProperty("testCases").EnumerateArray())
            {
                using var input = JsonDocument.Parse(test.GetProperty("input").GetString());
                string actual = JsonSerializer.Serialize(solve.Invoke(null, new object[] { input.RootElement }));
                string expected = test.GetProperty("expectedOutput").GetString();
                if (actual != expected) throw new InvalidOperationException($"{slug} case {test.GetProperty("order")}: expected {expected}, got {actual}");
                passed++;
            }
            cases += passed;
            results.Add(new { slug, passed, referenceSha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Path.Combine(folder, slug + ".cs")))).ToLowerInvariant() });
        }
        if (results.Count != 50 || cases != 255) throw new InvalidOperationException("Unexpected library size.");
        var reportPath = Path.Combine(folder, "validation.json");
        var report = JsonNode.Parse(File.ReadAllText(reportPath));
        var hash = Convert.ToHexString(SHA256.HashData(manifest)).ToLowerInvariant();
        if (report["manifestSha256"].GetValue<string>() != hash) throw new InvalidOperationException("Run Python validation first for the current manifest.");
        report["csharp"] = JsonSerializer.SerializeToNode(new { runtime = ".NET 9", problemCount = results.Count, caseCount = cases, judge0Validated = false, results });
        File.WriteAllText(reportPath, report.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + "\n");
        Console.WriteLine($"PASS: C# reference solutions for {results.Count} problems / {cases} cases on .NET 9. Judge0 pending.");
    }
}
