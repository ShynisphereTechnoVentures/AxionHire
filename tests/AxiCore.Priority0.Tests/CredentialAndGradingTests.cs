using System.Security.Cryptography;
using System.Text;
using AxiForge.Application.DTOs.Coding;
using AxiForge.Application.Interfaces;
using AxiForge.Domain.Entities;
using AxiForge.Infrastructure.Data;
using AxiForge.Infrastructure.Options;
using AxiForge.Infrastructure.Services;
using AxiHire.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace AxiCore.Priority0.Tests;

public sealed class CredentialAndGradingTests
{
    [Fact]
    public void New_passwords_use_salted_pbkdf2_and_reject_wrong_passwords()
    {
        var first = AxiHireCredentialHasher.HashPassword("Valid-password-123");
        var second = AxiHireCredentialHasher.HashPassword("Valid-password-123");
        Assert.NotEqual(first.Hash, second.Hash);
        Assert.False(AxiHireCredentialHasher.NeedsRehash(first.Hash));
        Assert.True(AxiHireCredentialHasher.VerifyPassword("Valid-password-123", first.Hash, first.Salt));
        Assert.False(AxiHireCredentialHasher.VerifyPassword("wrong", first.Hash, first.Salt));
        Assert.False(AxiHireCredentialHasher.VerifyPassword("anything", "corrupt", "corrupt"));
    }

    [Fact]
    public void Legacy_passwords_remain_verifiable_and_require_rehash()
    {
        var salt = RandomNumberGenerator.GetBytes(32);
        var hash = Convert.ToBase64String(SHA256.HashData(salt.Concat(Encoding.UTF8.GetBytes("old-password")).ToArray()));
        Assert.True(AxiHireCredentialHasher.VerifyPassword("old-password", hash, Convert.ToBase64String(salt)));
        Assert.True(AxiHireCredentialHasher.NeedsRehash(hash));
        Assert.False(AxiHireCredentialHasher.VerifyPassword("wrong", hash, Convert.ToBase64String(salt)));
    }

    [Fact]
    public async Task Disabled_judge_cannot_accept_source_containing_expected_output()
    {
        var client = new Judge0Client(Options.Create(new Judge0Options { Enabled = false }), NullLogger<Judge0Client>.Instance);
        var request = new CreateSubmissionRequestDto { SourceCode = "// 42", Language = "csharp" };
        var cases = new[] { new CodingTestCaseDto { ExpectedOutput = "42" } };
        var result = await client.ExecuteAsync(request, cases, default);
        Assert.Equal("Judge Unavailable", result.Status);
        Assert.Equal(0, result.PassedTests);
        var local = new LocalJudge0Client(NullLogger<LocalJudge0Client>.Instance);
        Assert.Equal("Judge Unavailable", (await local.ExecuteAsync(request, cases, default)).Status);
    }

    [Theory]
    [InlineData(true, "Sample Passed", 0)]
    [InlineData(false, "Accepted", 1)]
    public async Task Only_full_accepted_runs_credit_roadmaps(bool samples, string status, int progressCount)
    {
        using var store = new SubmissionTestStore();
        await using var db = store.CreateContext();
        var account = Guid.NewGuid();
        var problem = new CodingProblem { Title = "Example" };
        problem.TestCases.Add(new CodingTestCase { ExpectedOutput = "1", IsHidden = false });
        problem.TestCases.Add(new CodingTestCase { ExpectedOutput = "2", IsHidden = true });
        var roadmap = new RoadmapTemplate { Title = "Practice" };
        db.CodingProblems.Add(problem);
        db.RoadmapSteps.Add(new RoadmapStep { RoadmapTemplate = roadmap, Problem = problem });
        db.StudentRoadmaps.Add(new StudentRoadmap { AccountId = account, RoadmapTemplate = roadmap });
        await db.SaveChangesAsync();
        var judge = new AcceptingJudge();
        var service = new CodingPracticeService(db, Options.Create(new Judge0Options()), NullLogger<CodingPracticeService>.Instance);
        var result = await service.SubmitAsync(account, new CreateSubmissionRequestDto
        {
            ProblemId = problem.Id, SourceCode = "program", UseSampleOnly = samples
        }, default);
        Assert.Equal("Queued", result.Status);
        Assert.Equal(0, judge.CaseCount);
        var worker = new SubmissionProcessor(db, judge, Options.Create(new SubmissionQueueOptions()));
        Assert.True(await worker.ProcessNextAsync(default));
        result = (await service.GetSubmissionAsync(account, result.Id, default))!;
        Assert.Equal(status, result.Status);
        Assert.Equal(samples ? 1 : 2, judge.CaseCount);
        Assert.Equal(progressCount, await db.StudentRoadmapStepProgress.CountAsync());
        Assert.Equal(status, (await db.CodingSubmissions.SingleAsync()).Status);
    }

    private sealed class AcceptingJudge : IJudge0Client
    {
        public int CaseCount { get; private set; }
        public Task<CodingSubmissionDto> ExecuteAsync(CreateSubmissionRequestDto request,
            IReadOnlyList<CodingTestCaseDto> testCases, CancellationToken cancellationToken)
        {
            CaseCount = testCases.Count;
            return Task.FromResult(new CodingSubmissionDto
            {
                Status = "Accepted", TotalTests = CaseCount, PassedTests = CaseCount
            });
        }
    }
}
