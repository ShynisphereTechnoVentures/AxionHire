using AxiCore.Diagnostics;
using AxiForge.Application.DTOs.Assessments;
using AxiForge.Application.Interfaces;
using AxiForge.Domain.Entities;
using AxiForge.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AxiForge.Infrastructure.Services;

public sealed class AssessmentService : IAssessmentService
{
    private readonly AxiForgeDbContext _context;
    private readonly ILogger<AssessmentService> _logger;

    /// <summary>
    /// Initializes a new instance of AssessmentService.
    /// </summary>
    public AssessmentService(AxiForgeDbContext context, ILogger<AssessmentService> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Gets published assessment templates.
    /// Returns assessment cards for the student assessment list.
    /// </summary>
    public async Task<List<AssessmentTemplateDto>> GetTemplatesAsync(CancellationToken cancellationToken)
    {
        using var trace = FunctionTrace.Enter(_logger, nameof(AssessmentService), nameof(GetTemplatesAsync));
        try
        {
            return await _context.AssessmentTemplates
                .Include(x => x.Questions)
                .Where(x => x.IsPublished)
                .OrderBy(x => x.Title)
                .Select(x => new AssessmentTemplateDto
                {
                    Id = x.Id,
                    Slug = x.Slug,
                    Title = x.Title,
                    Description = x.Description,
                    DurationMinutes = x.DurationMinutes,
                    QuestionCount = x.Questions.Count
                })
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            trace.Exception(ex);
            throw;
        }
    }

    /// <summary>
    /// Gets one assessment template with questions.
    /// Returns questions without correct answers so students can take the assessment.
    /// </summary>
    public async Task<AssessmentDetailDto?> GetTemplateAsync(Guid assessmentId, CancellationToken cancellationToken)
    {
        using var trace = FunctionTrace.Enter(_logger, nameof(AssessmentService), nameof(GetTemplateAsync));
        try
        {
            var assessment = await _context.AssessmentTemplates
                .Include(x => x.Questions)
                .FirstOrDefaultAsync(x => x.Id == assessmentId && x.IsPublished, cancellationToken);

            return assessment == null ? null : ToDetail(assessment);
        }
        catch (Exception ex)
        {
            trace.Exception(ex);
            throw;
        }
    }

    /// <summary>
    /// Submits an assessment attempt for scoring.
    /// Returns scored result so the student can see readiness feedback.
    /// </summary>
    public async Task<AssessmentSessionDto> StartAsync(Guid accountId, Guid assessmentId, CancellationToken cancellationToken)
    {
        var assessment = await _context.AssessmentTemplates.Include(x => x.Questions)
            .FirstAsync(x => x.Id == assessmentId && x.IsPublished, cancellationToken);
        var now = DateTime.UtcNow;
        var attempt = new AssessmentAttempt
        {
            AccountId = accountId,
            AssessmentTemplateId = assessment.Id,
            StartedAt = now,
            ExpiresAt = now.AddMinutes(Math.Clamp(assessment.DurationMinutes, 1, 240)),
            Status = "Started"
        };
        _context.AssessmentAttempts.Add(attempt);
        await _context.SaveChangesAsync(cancellationToken);
        return new AssessmentSessionDto { AttemptId = attempt.Id, StartedAt = attempt.StartedAt, ExpiresAt = attempt.ExpiresAt, Assessment = ToDetail(assessment) };
    }

    /// <summary>
    /// Submits data for AssessmentService.
    /// </summary>
    public async Task<AssessmentResultDto> SubmitAsync(
        Guid accountId,
        SubmitAssessmentRequestDto request,
        CancellationToken cancellationToken)
    {
        using var trace = FunctionTrace.Enter(_logger, nameof(AssessmentService), nameof(SubmitAsync));
        try
        {
            var assessment = await _context.AssessmentTemplates
                .Include(x => x.Questions)
                .FirstAsync(x => x.Id == request.AssessmentTemplateId, cancellationToken);

            var attempt = await _context.AssessmentAttempts.Include(x => x.Answers)
                .SingleAsync(x => x.Id == request.AttemptId && x.AccountId == accountId && x.AssessmentTemplateId == assessment.Id, cancellationToken);
            if (attempt.SubmittedAt.HasValue) throw new InvalidOperationException("Assessment attempt is already submitted.");
            if (DateTime.UtcNow > attempt.ExpiresAt)
            {
                attempt.Status = "Expired"; await _context.SaveChangesAsync(cancellationToken);
                throw new InvalidOperationException("Assessment time has expired.");
            }

            var answers = assessment.Questions
                .OrderBy(x => x.Order)
                .Select(question =>
                {
                    request.Answers.TryGetValue(question.Id, out var selected);
                    selected ??= string.Empty;
                    return new AssessmentAnswer
                    {
                        AssessmentQuestionId = question.Id,
                        SelectedOption = selected.Trim().ToUpperInvariant(),
                        IsCorrect = selected.Trim().Equals(question.CorrectOption, StringComparison.OrdinalIgnoreCase)
                    };
                })
                .ToList();

            var correct = answers.Count(x => x.IsCorrect);
            var total = assessment.Questions.Count;
            var score = total == 0 ? 0 : (correct * 100) / total;

            attempt.SubmittedAt = DateTime.UtcNow;
            attempt.Score = score;
            attempt.Status = score >= assessment.PassingScore ? "Passed" : "Needs Practice";
            attempt.Answers = answers;
            await _context.SaveChangesAsync(cancellationToken);

            return ToResult(attempt, assessment.Title, correct, total);
        }
        catch (Exception ex)
        {
            trace.Exception(ex);
            throw;
        }
    }

    /// <summary>
    /// Gets previous assessment results for the authenticated student.
    /// Returns recent scores for readiness tracking.
    /// </summary>
    public async Task<List<AssessmentResultDto>> GetMyResultsAsync(Guid accountId, CancellationToken cancellationToken)
    {
        using var trace = FunctionTrace.Enter(_logger, nameof(AssessmentService), nameof(GetMyResultsAsync));
        try
        {
            return await _context.AssessmentAttempts
                .Include(x => x.AssessmentTemplate)
                .Include(x => x.Answers)
                .Where(x => x.AccountId == accountId)
                .OrderByDescending(x => x.StartedAt)
                .Take(20)
                .Select(x => new AssessmentResultDto
                {
                    AttemptId = x.Id,
                    Title = x.AssessmentTemplate.Title,
                    Score = x.Score,
                    CorrectAnswers = x.Answers.Count(a => a.IsCorrect),
                    TotalQuestions = x.Answers.Count,
                    Status = x.Status
                })
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            trace.Exception(ex);
            throw;
        }
    }

    /// <summary>
    /// Performs the to detail operation for AssessmentService.
    /// </summary>
    private static AssessmentDetailDto ToDetail(AssessmentTemplate assessment)
    {
        Console.WriteLine("Entering -> AssessmentService.cs -> ToDetail");
        try
        {
            return new AssessmentDetailDto
            {
                Id = assessment.Id,
                Slug = assessment.Slug,
                Title = assessment.Title,
                Description = assessment.Description,
                DurationMinutes = assessment.DurationMinutes,
                QuestionCount = assessment.Questions.Count,
                Questions = assessment.Questions
                    .OrderBy(x => x.Order)
                    .Select(x => new AssessmentQuestionDto
                    {
                        Id = x.Id,
                        Prompt = x.Prompt,
                        OptionA = x.OptionA,
                        OptionB = x.OptionB,
                        OptionC = x.OptionC,
                        OptionD = x.OptionD,
                        Order = x.Order
                    })
                    .ToList()
            };
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Exception -> AssessmentService.cs -> ToDetail -> {ex.Message}");
            throw;
        }
        finally
        {
            Console.WriteLine("Exiting -> AssessmentService.cs -> ToDetail");
        }
    }

    /// <summary>
    /// Performs the to result operation for AssessmentService.
    /// </summary>
    private static AssessmentResultDto ToResult(
        AssessmentAttempt attempt,
        string title,
        int correct,
        int total)
    {
        Console.WriteLine("Entering -> AssessmentService.cs -> ToResult");
        try
        {
            return new AssessmentResultDto
            {
                AttemptId = attempt.Id,
                Title = title,
                Score = attempt.Score,
                CorrectAnswers = correct,
                TotalQuestions = total,
                Status = attempt.Status
            };
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Exception -> AssessmentService.cs -> ToResult -> {ex.Message}");
            throw;
        }
        finally
        {
            Console.WriteLine("Exiting -> AssessmentService.cs -> ToResult");
        }
    }
}
