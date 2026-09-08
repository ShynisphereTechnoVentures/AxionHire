using System.Text.Json;
using AxiPlus.Application.DTOs.Examinations;
using AxiPlus.Application.Interfaces;
using AxiPlus.Domain.Entities;
using AxiPlus.Domain.Enums;
using AxiPlus.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AxiPlus.Infrastructure.Services;

public sealed class ModuleExaminationService(AppDbContext context) : IModuleExaminationService
{
    /// <summary>
    /// Retrieves for student for ModuleExaminationService.
    /// </summary>
    public async Task<ModuleExaminationDto?> GetForStudentAsync(Guid userId, int moduleId, CancellationToken cancellationToken = default)
    {
        var student = await context.Students.AsNoTracking().SingleOrDefaultAsync(x => x.UserId == userId, cancellationToken);
        if (student is null) return null;
        var exam = await context.ModuleExaminations.AsNoTracking().Include(x => x.Questions)
            .SingleOrDefaultAsync(x => x.ModuleId == moduleId && x.IsPublished, cancellationToken);
        if (exam is null) return null;
        var studentModule = await context.StudentModules.AsNoTracking().SingleOrDefaultAsync(x => x.StudentId == student.Id && x.ModuleId == moduleId, cancellationToken);
        var attempts = await context.ModuleExaminationAttempts.CountAsync(x => x.StudentId == student.Id && x.ModuleExaminationId == exam.Id, cancellationToken);
        var eligible = studentModule is { IsUnlocked: true } && studentModule.ProgressPercentage >= 100 && attempts < exam.MaximumAttempts;
        return Map(exam, attempts, eligible, EligibilityMessage(studentModule, attempts, exam.MaximumAttempts));
    }

    /// <summary>
    /// Submits data for ModuleExaminationService.
    /// </summary>
    public async Task<ModuleExaminationResultDto?> SubmitAsync(Guid userId, int moduleId, SubmitModuleExaminationDto request, CancellationToken cancellationToken = default)
    {
        var student = await context.Students.SingleOrDefaultAsync(x => x.UserId == userId, cancellationToken);
        var exam = await context.ModuleExaminations.Include(x => x.Questions).SingleOrDefaultAsync(x => x.ModuleId == moduleId && x.IsPublished, cancellationToken);
        if (student is null || exam is null) return null;
        var studentModule = await context.StudentModules.SingleOrDefaultAsync(x => x.StudentId == student.Id && x.ModuleId == moduleId, cancellationToken);
        var priorAttempts = await context.ModuleExaminationAttempts.CountAsync(x => x.StudentId == student.Id && x.ModuleExaminationId == exam.Id, cancellationToken);
        if (studentModule is null || !studentModule.IsUnlocked || studentModule.ProgressPercentage < 100)
            throw new InvalidOperationException("Complete all module lessons before taking the examination.");
        if (priorAttempts >= exam.MaximumAttempts) throw new InvalidOperationException("Maximum examination attempts reached.");

        var totalMarks = Math.Max(1, exam.Questions.Sum(x => Math.Max(1, x.Marks)));
        var earned = exam.Questions.Where(q => request.Answers.TryGetValue(q.Id, out var answer) && string.Equals(answer.Trim(), q.CorrectAnswer.Trim(), StringComparison.OrdinalIgnoreCase)).Sum(x => Math.Max(1, x.Marks));
        var score = (int)Math.Round(earned * 100d / totalMarks);
        var passed = score >= exam.PassingScore;
        var attempt = new ModuleExaminationAttempt { ModuleExaminationId = exam.Id, StudentId = student.Id, AttemptNumber = priorAttempts + 1, Score = score, CorrectAnswers = exam.Questions.Count(q => request.Answers.TryGetValue(q.Id, out var a) && string.Equals(a.Trim(), q.CorrectAnswer.Trim(), StringComparison.OrdinalIgnoreCase)), TotalQuestions = exam.Questions.Count, Passed = passed, AnswersJson = JsonSerializer.Serialize(request.Answers), SubmittedAt = DateTime.UtcNow };
        context.ModuleExaminationAttempts.Add(attempt);
        studentModule.ExamAttempts = attempt.AttemptNumber;
        studentModule.ExamPassed |= passed;
        var unlocked = false;
        if (passed)
        {
            studentModule.IsCompleted = true; studentModule.Status = ModuleStatus.Completed; studentModule.CompletedAt ??= DateTime.UtcNow;
            var ordered = await context.TrackModules.Where(x => x.TrackId == student.TrackId).OrderBy(x => x.Order).Select(x => x.ModuleId).ToListAsync(cancellationToken);
            var index = ordered.IndexOf(moduleId);
            if (index >= 0 && index + 1 < ordered.Count)
            {
                var next = await context.StudentModules.SingleOrDefaultAsync(x => x.StudentId == student.Id && x.ModuleId == ordered[index + 1], cancellationToken);
                if (next is not null) { next.IsUnlocked = true; if (next.Status == ModuleStatus.Locked) next.Status = ModuleStatus.Active; unlocked = true; }
            }
        }
        await context.SaveChangesAsync(cancellationToken);
        return new ModuleExaminationResultDto { AttemptId = attempt.Id, Score = score, PassingScore = exam.PassingScore, Passed = passed, AttemptNumber = attempt.AttemptNumber, NextModuleUnlocked = unlocked, Message = passed ? "Examination passed." : "Passing score not reached." };
    }

    /// <summary>
    /// Saves data for ModuleExaminationService.
    /// </summary>
    public async Task<ModuleExaminationDto> SaveAsync(SaveModuleExaminationDto request, CancellationToken cancellationToken = default)
    {
        if (!await context.Modules.AnyAsync(x => x.Id == request.ModuleId, cancellationToken)) throw new ArgumentException("Module not found.");
        if (request.Questions.Count == 0) throw new ArgumentException("At least one question is required.");
        var exam = await context.ModuleExaminations.Include(x => x.Questions).SingleOrDefaultAsync(x => x.ModuleId == request.ModuleId, cancellationToken) ?? new ModuleExamination { ModuleId = request.ModuleId };
        if (exam.Id == Guid.Empty) exam.Id = Guid.NewGuid();
        exam.Title = request.Title.Trim(); exam.PassingScore = Math.Clamp(request.PassingScore, 1, 100); exam.DurationMinutes = Math.Clamp(request.DurationMinutes, 5, 240); exam.MaximumAttempts = Math.Clamp(request.MaximumAttempts, 1, 20); exam.IsPublished = request.IsPublished;
        if (context.Entry(exam).State == EntityState.Detached) context.ModuleExaminations.Add(exam); else context.ModuleExaminationQuestions.RemoveRange(exam.Questions);
        exam.Questions = request.Questions.Select((q, i) => new ModuleExaminationQuestion { QuestionText = q.QuestionText.Trim(), OptionsJson = JsonSerializer.Serialize(q.Options), CorrectAnswer = q.CorrectAnswer.Trim(), Explanation = q.Explanation.Trim(), Marks = Math.Max(1, q.Marks), Order = i + 1 }).ToList();
        await context.SaveChangesAsync(cancellationToken);
        return Map(exam, 0, false, "Student-specific eligibility is calculated when the exam is requested.");
    }

    /// <summary>
    /// Maps data for ModuleExaminationService.
    /// </summary>
    private static ModuleExaminationDto Map(ModuleExamination exam, int attempts, bool eligible, string message) => new() { Id = exam.Id, ModuleId = exam.ModuleId, Title = exam.Title, PassingScore = exam.PassingScore, DurationMinutes = exam.DurationMinutes, MaximumAttempts = exam.MaximumAttempts, AttemptsUsed = attempts, Eligible = eligible, EligibilityMessage = message, Questions = exam.Questions.OrderBy(x => x.Order).Select(x => new ModuleExaminationQuestionDto { Id = x.Id, QuestionText = x.QuestionText, Options = JsonSerializer.Deserialize<List<string>>(x.OptionsJson) ?? new(), Marks = x.Marks, Order = x.Order }).ToList() };
    /// <summary>
    /// Performs the eligibility message operation for ModuleExaminationService.
    /// </summary>
    private static string EligibilityMessage(StudentModule? module, int attempts, int max) => module is null ? "Module is not assigned." : !module.IsUnlocked ? "Module is locked." : module.ProgressPercentage < 100 ? $"Complete module lessons ({module.ProgressPercentage:0}% complete)." : attempts >= max ? "Maximum attempts reached." : "Eligible.";
}
