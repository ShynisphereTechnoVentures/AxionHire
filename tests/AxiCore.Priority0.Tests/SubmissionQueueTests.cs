using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using AxiForge.Application.DTOs.Coding;
using AxiForge.Application.Interfaces;
using AxiForge.Domain.Entities;
using AxiForge.Infrastructure.Data;
using AxiForge.Infrastructure.Options;
using AxiForge.Infrastructure.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace AxiCore.Priority0.Tests;

internal sealed class SubmissionTestStore : IDisposable
{
    private readonly SqliteConnection connection = new("Data Source=:memory:");
    public SubmissionTestStore() { connection.Open(); using var db = CreateContext(); db.Database.EnsureCreated(); }
    public AxiForgeDbContext CreateContext(params IInterceptor[] interceptors) => new(
        new DbContextOptionsBuilder<AxiForgeDbContext>().UseSqlite(connection).AddInterceptors(interceptors).Options);
    public void Dispose() => connection.Dispose();
}

public sealed class SubmissionQueueTests
{
    private static CodingPracticeService Service(AxiForgeDbContext db) => new(db, Options.Create(new Judge0Options()), NullLogger<CodingPracticeService>.Instance);
    private static SubmissionProcessor Worker(AxiForgeDbContext db, IJudge0Client? judge = null) => new(db, judge ?? new StubJudge(), Options.Create(new SubmissionQueueOptions()));

    [Fact]
    public async Task Custom_runs_are_ungraded_owner_only_and_idempotent_by_input()
    {
        using var store = new SubmissionTestStore();
        await using var db = store.CreateContext();
        var (account, problem) = await Seed(db);
        var service = Service(db);
        var request = new CreateSubmissionRequestDto { ProblemId = problem.Id, SourceCode = "custom source", Language = "csharp", UseSampleOnly = true, CustomInput = "42", RequestId = Guid.NewGuid() };
        var queued = await service.SubmitAsync(account, request, default);
        Assert.Equal(1, queued.TotalTests);
        request.CustomInput = "43";
        await Assert.ThrowsAsync<SubmissionConflictException>(() => service.SubmitAsync(account, request, default));
        request.UseSampleOnly = false;
        await Assert.ThrowsAsync<ArgumentException>(() => service.SubmitAsync(account, request, default));
        Assert.True(await Worker(db).ProcessNextAsync(default));
        var result = await service.GetSubmissionAsync(account, queued.Id, default);
        Assert.Equal("Run Completed", result!.Status);
        Assert.True(result.IsCustomRun);
        Assert.Equal("custom source", result.SourceCode);
        Assert.Null(await service.GetSubmissionAsync(Guid.NewGuid(), queued.Id, default));
        Assert.Empty(await db.StudentRoadmapStepProgress.ToListAsync());
        Assert.Null(Assert.Single(await service.GetMySubmissionsAsync(account, default, problem.Id)).SourceCode);
        Assert.Empty(await service.GetMySubmissionsAsync(account, default, Guid.NewGuid()));
    }
    private static async Task<(Guid Account, CodingProblem Problem)> Seed(AxiForgeDbContext db)
    {
        var account = Guid.NewGuid();
        var problem = new CodingProblem { Slug = "sum", Title = "Sum" };
        problem.TestCases.Add(new CodingTestCase { Input = "1 2", ExpectedOutput = "3", Order = 1 });
        problem.TestCases.Add(new CodingTestCase { Input = "7 9", ExpectedOutput = "16", IsHidden = true, Order = 2 });
        var template = new RoadmapTemplate { Slug = "basics", Title = "Basics" };
        db.CodingProblems.Add(problem);
        db.RoadmapSteps.Add(new RoadmapStep { RoadmapTemplate = template, Problem = problem });
        db.StudentRoadmaps.Add(new StudentRoadmap { AccountId = account, RoadmapTemplate = template });
        await db.SaveChangesAsync();
        return (account, problem);
    }
    private static CreateSubmissionRequestDto Request(Guid problem, bool samples = false) => new()
    { ProblemId = problem, SourceCode = "original solution", Language = "csharp", UseSampleOnly = samples, RequestId = Guid.NewGuid() };

    [Fact]
    public async Task Queue_is_durable_idempotent_and_uses_the_original_test_snapshot()
    {
        using var store = new SubmissionTestStore();
        await using var db = store.CreateContext();
        var (account, problem) = await Seed(db);
        var request = Request(problem.Id);
        var queued = await Service(db).SubmitAsync(account, request, default);
        Assert.Equal("Queued", queued.Status);
        Assert.Equal(queued.Id, (await Service(db).SubmitAsync(account, request, default)).Id);
        request.SourceCode = "different code";
        await Assert.ThrowsAsync<SubmissionConflictException>(() => Service(db).SubmitAsync(account, request, default));
        problem.TestCases.Last().ExpectedOutput = "changed after enqueue";
        await db.SaveChangesAsync();
        await using var restarted = store.CreateContext();
        var judge = new StubJudge();
        Assert.True(await Worker(restarted, judge).ProcessNextAsync(default));
        Assert.Equal("16", judge.Cases!.Last().ExpectedOutput);
        Assert.False(await Worker(restarted).ProcessNextAsync(default));
        var result = (await Service(restarted).GetSubmissionAsync(account, queued.Id, default))!;
        Assert.Equal("Accepted", result.Status);
        Assert.NotNull(result.CompletedAt);
        Assert.Null(await Service(restarted).GetSubmissionAsync(Guid.NewGuid(), queued.Id, default));
        Assert.Single(await restarted.StudentRoadmapStepProgress.ToListAsync());
        Assert.Equal(100, (await restarted.StudentRoadmaps.SingleAsync()).ProgressPercentage);
        await Service(restarted).SubmitAsync(account, Request(problem.Id), default);
        await Worker(restarted).ProcessNextAsync(default);
        Assert.Single(await restarted.StudentRoadmapStepProgress.ToListAsync());
    }

    [Theory]
    [InlineData("Wrong Answer", 1)]
    [InlineData("Accepted", 1)]
    [InlineData("Judge Unavailable", 0)]
    public async Task Failed_or_incomplete_verdicts_never_credit_progress(string verdict, int passed)
    {
        using var store = new SubmissionTestStore();
        await using var db = store.CreateContext();
        var (account, problem) = await Seed(db);
        var queued = await Service(db).SubmitAsync(account, Request(problem.Id), default);
        await Worker(db, new StubJudge(verdict, passed)).ProcessNextAsync(default);
        Assert.Empty(await db.StudentRoadmapStepProgress.ToListAsync());
        Assert.NotEqual("Accepted", (await Service(db).GetSubmissionAsync(account, queued.Id, default))!.Status);
    }

    [Fact]
    public async Task Provider_failures_retry_only_to_the_configured_limit()
    {
        using var store = new SubmissionTestStore();
        await using var db = store.CreateContext();
        var (account, problem) = await Seed(db);
        var queued = await Service(db).SubmitAsync(account, Request(problem.Id), default);
        var judge = new StubJudge { Fail = true };
        for(var attempt = 1; attempt <= 3; attempt++)
        {
            Assert.True(await Worker(db, judge).ProcessNextAsync(default));
            db.ChangeTracker.Clear();
            var row = await db.CodingSubmissions.SingleAsync();
            Assert.Equal(attempt, row.Attempts);
            Assert.Equal(attempt < 3 ? "Queued" : "Judge Unavailable", row.Status);
            row.AvailableAt = DateTime.UtcNow.AddMinutes(-1);
            await db.SaveChangesAsync();
        }
        Assert.False(await Worker(db, judge).ProcessNextAsync(default));
        Assert.Empty(await db.StudentRoadmapStepProgress.ToListAsync());
    }

    [Fact]
    public async Task Expired_worker_cannot_overwrite_a_recovered_result()
    {
        using var store = new SubmissionTestStore();
        await using var first = store.CreateContext();
        var (account, problem) = await Seed(first);
        await Service(first).SubmitAsync(account, Request(problem.Id), default);
        var delayed = new DelayedJudge();
        var processing = Worker(first, delayed).ProcessNextAsync(default);
        await delayed.Started.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await using var second = store.CreateContext();
        Assert.False(await Worker(second).ProcessNextAsync(default));
        await second.CodingSubmissions.ExecuteUpdateAsync(u => u.SetProperty(x => x.LeaseExpiresAt, DateTime.UtcNow.AddMinutes(-1)));
        Assert.True(await Worker(second).ProcessNextAsync(default));
        delayed.Release.SetResult();
        await processing;
        second.ChangeTracker.Clear();
        Assert.Equal("Accepted", (await second.CodingSubmissions.SingleAsync()).Status);
        Assert.Single(await second.StudentRoadmapStepProgress.ToListAsync());
    }

    [Fact]
    public async Task Credit_failure_rolls_back_verdict_and_progress_together()
    {
        using var store = new SubmissionTestStore();
        await using var db = store.CreateContext();
        var (account, problem) = await Seed(db);
        await Service(db).SubmitAsync(account, Request(problem.Id), default);
        await using(var failing = store.CreateContext(new RejectCredit()))
            await Assert.ThrowsAsync<InvalidOperationException>(() => Worker(failing).ProcessNextAsync(default));
        db.ChangeTracker.Clear();
        Assert.Equal("Running", (await db.CodingSubmissions.SingleAsync()).Status);
        Assert.Empty(await db.StudentRoadmapStepProgress.ToListAsync());
        await db.CodingSubmissions.ExecuteUpdateAsync(u => u.SetProperty(x => x.LeaseExpiresAt, DateTime.UtcNow.AddMinutes(-1)));
        await Worker(db).ProcessNextAsync(default);
        Assert.Equal("Accepted", (await db.CodingSubmissions.SingleAsync()).Status);
        Assert.Single(await db.StudentRoadmapStepProgress.ToListAsync());
    }

    [Fact]
    public async Task Unpublished_problems_and_missing_hidden_tests_are_not_graded()
    {
        using var store = new SubmissionTestStore();
        await using var db = store.CreateContext();
        var (account, problem) = await Seed(db);
        problem.IsPublished = false;
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<KeyNotFoundException>(()=>Service(db).SubmitAsync(account, Request(problem.Id), default));
        problem.IsPublished = true;
        db.CodingTestCases.Remove(problem.TestCases.Last());
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<SubmissionConflictException>(()=>Service(db).SubmitAsync(account, Request(problem.Id), default));
        Assert.Empty(await db.CodingSubmissions.ToListAsync());
    }

    [Fact]
    public async Task Api_returns_202_and_only_the_owner_can_poll_without_judge_secrets()
    {
        using var factories = new SecurityApiFactories();
        var (client, services) = factories.Get("Forge");
        Guid problemId;
        using(var scope=services.CreateScope())
        {
            var db=scope.ServiceProvider.GetRequiredService<AxiForgeDbContext>();
            problemId=(await Seed(db)).Problem.Id;
        }
        var token = SecurityApiFactories.Token("Student");
        client.DefaultRequestHeaders.Authorization = token;
        using var response=await client.PostAsJsonAsync("/api/coding/submissions",Request(problemId));
        Assert.Equal(HttpStatusCode.Accepted,response.StatusCode);
        var queued=(await response.Content.ReadFromJsonAsync<CodingSubmissionDto>())!;
        Assert.Equal($"/api/coding/submissions/{queued.Id}",response.Headers.Location!.OriginalString);
        using(var scope=services.CreateScope())
        {
            var db=scope.ServiceProvider.GetRequiredService<AxiForgeDbContext>();
            var row=await db.CodingSubmissions.SingleAsync();
            row.Judge0Tokens="secret-token";row.Judge0RawResult="private-stdin";
            await db.SaveChangesAsync();
        }
        var own=await client.GetAsync(response.Headers.Location);
        Assert.Equal(HttpStatusCode.OK,own.StatusCode);
        var json=await own.Content.ReadAsStringAsync();
        Assert.DoesNotContain("secret-token",json);Assert.DoesNotContain("private-stdin",json);
        Assert.DoesNotContain("testSnapshot",json,StringComparison.OrdinalIgnoreCase);
        client.DefaultRequestHeaders.Authorization=SecurityApiFactories.Token("Student");
        Assert.Equal(HttpStatusCode.NotFound,(await client.GetAsync(response.Headers.Location)).StatusCode);
        client.DefaultRequestHeaders.Authorization=SecurityApiFactories.Token("Admin");
        Assert.Equal(HttpStatusCode.Forbidden,(await client.GetAsync(response.Headers.Location)).StatusCode);
        client.DefaultRequestHeaders.Authorization=null;
        Assert.Equal(HttpStatusCode.Unauthorized,(await client.GetAsync(response.Headers.Location)).StatusCode);
    }

    private sealed class StubJudge(string verdict="Accepted",int? passed=null):IJudge0Client
    {
        public bool Fail {get;init;}
        public IReadOnlyList<CodingTestCaseDto>? Cases {get;private set;}
        public Task<CodingSubmissionDto> ExecuteAsync(CreateSubmissionRequestDto request,IReadOnlyList<CodingTestCaseDto> cases,CancellationToken ct)
        {
            Cases=cases;
            if(Fail)throw new HttpRequestException("private provider error");
            return Task.FromResult(new CodingSubmissionDto{Status=verdict,TotalTests=cases.Count,PassedTests=passed??cases.Count});
        }
    }
    private sealed class DelayedJudge:IJudge0Client
    {
        public TaskCompletionSource Started {get;}=new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Release {get;}=new(TaskCreationOptions.RunContinuationsAsynchronously);
        public async Task<CodingSubmissionDto> ExecuteAsync(CreateSubmissionRequestDto request,IReadOnlyList<CodingTestCaseDto> cases,CancellationToken ct)
        {Started.SetResult();await Release.Task;return new(){Status="Wrong Answer",TotalTests=cases.Count};}
    }
    private sealed class RejectCredit:SaveChangesInterceptor
    {
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData data,InterceptionResult<int> result,CancellationToken ct=default)
        {
            if(data.Context!.ChangeTracker.Entries<StudentRoadmapStepProgress>().Any(x=>x.State==EntityState.Added))
                throw new InvalidOperationException("Simulated storage failure");
            return base.SavingChangesAsync(data,result,ct);
        }
    }
}
