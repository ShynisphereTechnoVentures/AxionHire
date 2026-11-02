using System.Net;
using System.Net.Http.Json;
using AxiForge.Domain;
using AxiForge.Domain.Entities;
using AxiForge.Infrastructure.Content;
using AxiForge.Infrastructure.Data;
using AxiPlus.API.Controllers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AxiCore.Priority0.Tests;

public sealed class ProblemAuthoringTests
{
    [Fact]
    public async Task Csharp_backfill_is_idempotent_and_preserves_custom_content()
    {
        using var store = new SubmissionTestStore();
        await using var db = store.CreateContext();
        var problems = FoundationProblemLibrary.Read().ToList();
        foreach (var problem in problems)
        {
            var starters = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string,string>>(problem.StarterCodeByLanguage)!;
            Assert.Contains("csharp", starters.Keys);
            starters.Remove("csharp");
            problem.StarterCode = starters["python"];
            problem.StarterCodeByLanguage = System.Text.Json.JsonSerializer.Serialize(starters);
        }
        problems[0].StarterCodeByLanguage = "{\"csharp\":\"// custom starter\"}";
        problems[1].TestCases[0].ExpectedOutput = "customized answer";
        db.CodingProblems.AddRange(problems);
        await db.SaveChangesAsync();
        Assert.Equal(48, await FoundationProblemLibrary.AddCSharpStartersAsync(db));
        Assert.Equal(0, await FoundationProblemLibrary.AddCSharpStartersAsync(db));
        Assert.Equal("{\"csharp\":\"// custom starter\"}", problems[0].StarterCodeByLanguage);
        Assert.DoesNotContain("csharp", problems[1].StarterCodeByLanguage);
        Assert.Contains("public class Program", problems[2].StarterCode);
        Assert.Equal(255, await db.CodingTestCases.CountAsync());
    }

    [Fact]
    public async Task Validated_library_has_50_problems_and_import_preserves_edits()
    {
        using var store = new SubmissionTestStore();
        await using var db = store.CreateContext();
        var library = FoundationProblemLibrary.Read();
        Assert.Equal(50, library.Count);
        Assert.All(library, p =>
        {
            Assert.Empty(ProblemAuthoringValidation.Validate(p, true));
            Assert.True(p.TestCases.Count(t => t.IsHidden) >= 3);
            Assert.True(p.TestCases.Count(t => !t.IsHidden) >= 2);
        });
        Assert.Equal(50, await FoundationProblemLibrary.ImportAsync(db));
        var first = await db.CodingProblems.FirstAsync();
        first.Title = "Admin edit retained";
        await db.SaveChangesAsync();
        Assert.Equal(0, await FoundationProblemLibrary.ImportAsync(db));
        Assert.Equal("Admin edit retained", (await db.CodingProblems.FindAsync(first.Id))!.Title);
        Assert.Equal(50, await db.CodingProblems.CountAsync());
        Assert.Equal(255, await db.CodingTestCases.CountAsync());
    }

    [Theory]
    [InlineData("hidden")]
    [InlineData("sample")]
    [InlineData("limits")]
    [InlineData("starter")]
    [InlineData("order")]
    [InlineData("conflicting")]
    [InlineData("statement")]
    public void Publication_rejects_invalid_content(string defect)
    {
        var p = FoundationProblemLibrary.Read()[0];
        switch (defect)
        {
            case "hidden": p.TestCases.RemoveAll(t => t.IsHidden); break;
            case "sample": p.TestCases.RemoveAll(t => !t.IsHidden); break;
            case "limits": p.TimeLimitMilliseconds = 10001; break;
            case "starter": p.StarterCodeByLanguage = "[]"; break;
            case "order": p.TestCases[1].Order = p.TestCases[0].Order; break;
            case "conflicting": p.TestCases[1].Input = p.TestCases[0].Input; break;
            case "statement": p.Description = ""; break;
        }
        Assert.NotEmpty(ProblemAuthoringValidation.Validate(p, true));
    }

    [Fact]
    public async Task Save_and_approval_enforce_validation_and_roles()
    {
        using var apps = new SecurityApiFactories();
        var (client, services) = apps.Get("Plus");
        var p = FoundationProblemLibrary.Read()[0];
        var dto = Request(p);
        const string url = "/api/admin-portal/axiforge/problems";
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync(url, dto)).StatusCode);
        client.DefaultRequestHeaders.Authorization = SecurityApiFactories.Token("Student");
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync(url, dto)).StatusCode);
        client.DefaultRequestHeaders.Authorization = SecurityApiFactories.Token("Admin");
        var invalid = dto with { TestCases = dto.TestCases.Where(t => !t.IsHidden).ToList() };
        var rejected = await client.PostAsJsonAsync(url, invalid);
        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
        Assert.Contains("hidden", await rejected.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync(url, dto)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync(url, dto)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync(url, dto with { Id = Guid.NewGuid(), Slug = "missing-id" })).StatusCode);
        Guid legacyId;
        using (var scope = services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AxiForgeDbContext>();
            var legacy = new CodingProblem { Slug = "unsafe-draft", Title = "Unsafe draft", Topic = "Arrays", IsPublished = false, ApprovalStatus = "Draft" };
            legacyId = legacy.Id; db.CodingProblems.Add(legacy); await db.SaveChangesAsync();
        }
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync($"{url}/{legacyId}/approve", null)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync($"{url}/{legacyId}/submit-approval", null)).StatusCode);
        using var verify = services.CreateScope();
        var stored = await verify.ServiceProvider.GetRequiredService<AxiForgeDbContext>().CodingProblems.FindAsync(legacyId);
        Assert.False(stored!.IsPublished);
    }

    private static SaveAxiForgeProblemDto Request(CodingProblem p) => new(null, p.Slug, p.Title, p.Description,
        p.InputFormat, p.OutputFormat, p.Constraints, p.Examples, p.Explanation, p.Difficulty, p.Topic,
        p.Tags, p.ClassTags, p.CompanyTags, p.StarterCode, p.StarterCodeByLanguage, p.ExpectedOutput,
        p.TimeLimitMilliseconds, p.MemoryLimitKb, true, "Approved",
        p.TestCases.Select(t => new SaveAxiForgeTestCaseDto(t.Input, t.ExpectedOutput, t.IsHidden, t.Order)).ToList());
}
