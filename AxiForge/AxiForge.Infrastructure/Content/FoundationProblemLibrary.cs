using System.Security.Cryptography;
using System.Text.Json;
using AxiForge.Domain;
using AxiForge.Domain.Entities;
using AxiForge.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AxiForge.Infrastructure.Content;

public static class FoundationProblemLibrary
{
    public static IReadOnlyList<CodingProblem> Read()
    {
        var assembly = typeof(FoundationProblemLibrary).Assembly;
        using var manifest = assembly.GetManifestResourceStream("AxiForge.Foundation.Problems")!;
        using var bytes = new MemoryStream(); manifest.CopyTo(bytes);
        using var validation = JsonDocument.Parse(assembly.GetManifestResourceStream("AxiForge.Foundation.Validation")!);
        var hash = Convert.ToHexString(SHA256.HashData(bytes.ToArray()));
        if (!hash.Equals(validation.RootElement.GetProperty("manifestSha256").GetString(), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Problem library changed after validation. Run validate-forge-library.py.");
        if (!validation.RootElement.TryGetProperty("csharp", out var csharp) ||
            csharp.GetProperty("problemCount").GetInt32() != 50 || csharp.GetProperty("caseCount").GetInt32() != 255)
            throw new InvalidOperationException("Run AxiForge.CSharpValidation before importing C# content.");
        var problems = JsonSerializer.Deserialize<List<CodingProblem>>(bytes.ToArray(), new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        if (problems.Count != 50 || problems.Select(p => p.Slug).Distinct().Count() != 50)
            throw new InvalidOperationException("Foundation library must contain 50 distinct problems.");
        foreach (var problem in problems)
        {
            var errors = ProblemAuthoringValidation.Validate(problem, true);
            if (errors.Count > 0) throw new InvalidOperationException($"{problem.Slug}: {string.Join(" ", errors)}");
            problem.ApprovedBy = "Foundation v1: local reference validation; Judge0 pending";
            problem.ApprovedAt = DateTime.UtcNow;
        }
        return problems;
    }

    // Explicit import only. Existing slugs and submission history are never rewritten.
    public static async Task<int> ImportAsync(AxiForgeDbContext db, CancellationToken ct = default)
    {
        var problems = Read();
        var existing = await db.CodingProblems.Select(p => p.Slug).ToListAsync(ct);
        var additions = problems.Where(p => !existing.Contains(p.Slug)).ToList();
        db.CodingProblems.AddRange(additions);
        await db.SaveChangesAsync(ct);
        return additions.Count;
    }

    // Add a missing language only to unchanged library problems. Preserve custom starters and edits.
    public static async Task<int> AddCSharpStartersAsync(AxiForgeDbContext db, CancellationToken ct = default)
    {
        var library = Read().ToDictionary(p => p.Slug);
        var slugs = library.Keys.ToArray();
        var existing = await db.CodingProblems.Include(p => p.TestCases).Where(p => slugs.Contains(p.Slug)).ToListAsync(ct);
        int updated = 0;
        foreach (var problem in existing)
        {
            var seed = library[problem.Slug];
            if (problem.Title != seed.Title || problem.Description != seed.Description ||
                problem.InputFormat != seed.InputFormat || problem.OutputFormat != seed.OutputFormat ||
                problem.Constraints != seed.Constraints ||
                !problem.TestCases.OrderBy(t => t.Order).Select(t => (t.Input, t.ExpectedOutput, t.IsHidden, t.Order))
                    .SequenceEqual(seed.TestCases.OrderBy(t => t.Order).Select(t => (t.Input, t.ExpectedOutput, t.IsHidden, t.Order))))
                continue;
            Dictionary<string, string>? starters;
            try { starters = JsonSerializer.Deserialize<Dictionary<string, string>>(problem.StarterCodeByLanguage); }
            catch (JsonException) { continue; }
            if (starters is null || starters.ContainsKey("csharp")) continue;
            var seedStarters = JsonSerializer.Deserialize<Dictionary<string, string>>(seed.StarterCodeByLanguage)!;
            starters["csharp"] = seedStarters["csharp"];
            if (problem.StarterCode == seedStarters["python"]) problem.StarterCode = seedStarters["csharp"];
            problem.StarterCodeByLanguage = JsonSerializer.Serialize(starters);
            updated++;
        }
        await db.SaveChangesAsync(ct);
        return updated;
    }
}
