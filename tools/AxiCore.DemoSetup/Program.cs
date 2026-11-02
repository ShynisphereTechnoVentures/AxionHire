using System.Security.Cryptography;
using System.Text.Json;
using AxiCore.Identity;
using AxiCore.Persistence;
using AxiForge.API.Seed;
using AxiForge.Infrastructure.Data;
using AxiHire.Domain.Entities;
using AxiHire.Infrastructure.Data;
using AxiPlus.Domain.Entities;
using AxiPlus.Domain.Enums;
using AxiPlus.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Npgsql;

if (!args.Contains("--local-demo")) throw new InvalidOperationException("Run explicitly with --local-demo from the repository root.");
var root = Directory.GetCurrentDirectory();
IConfiguration Config(string product) => new ConfigurationBuilder().SetBasePath(Path.Combine(root, product, product + ".API"))
    .AddJsonFile("appsettings.json").AddJsonFile("appsettings.Development.json", true).Build();
string Connection(IConfiguration config, string name)
{
    var value = config.GetConnectionString(name) ?? throw new InvalidOperationException("Missing local connection " + name);
    var settings = new NpgsqlConnectionStringBuilder(value);
    if (settings.Host is not ("localhost" or "127.0.0.1" or "::1"))
        throw new InvalidOperationException("Demo setup only supports loopback PostgreSQL.");
    return value;
}
var plusConfig = Config("AxiPlus");
await using var core = new AxiCoreDbContext(new DbContextOptionsBuilder<AxiCoreDbContext>().UseNpgsql(Connection(plusConfig, "AxiCoreDb")).Options);
await using var plus = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(Connection(plusConfig, "DefaultConnection")).Options);
await using var forge = new AxiForgeDbContext(new DbContextOptionsBuilder<AxiForgeDbContext>().UseNpgsql(Connection(Config("AxiForge"), "AxiForgeDb")).Options);
await using var hire = new AxiHireDbContext(new DbContextOptionsBuilder<AxiHireDbContext>().UseNpgsql(Connection(Config("AxiHire"), "AxiHireDb")).Options);
await core.Database.EnsureCreatedAsync();
await plus.Database.MigrateAsync();
await LegacyMigrationAdopter.MigrateAsync(forge, "20260821060421_InitialAxiForgeSchema", "CodingProblems");
await LegacyMigrationAdopter.MigrateAsync(hire, "20260821060454_InitialAxiHireSchema", "CandidatePassportSnapshots");
if (!await forge.CodingProblems.AnyAsync()) await AxiForgePracticeSeeder.SeedAsync(forge);

Directory.CreateDirectory(Path.Combine(root, ".local"));
var secretPath = Path.Combine(root, ".local", "demo-accounts.json");
var secrets = File.Exists(secretPath) ? JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(secretPath))! : new();
string Secret(string email)
{
    if (!secrets.TryGetValue(email, out var value))
    {
        secrets[email] = value = "Demo!" + Convert.ToHexString(RandomNumberGenerator.GetBytes(10));
        File.WriteAllText(secretPath, JsonSerializer.Serialize(secrets, new JsonSerializerOptions { WriteIndented = true }));
    }
    return value;
}
async Task<AxiCoreUser> Account(string email, string name, string roleName)
{
    var account = await core.Users.SingleOrDefaultAsync(x => x.Email == email);
    if (account is null)
    {
        account = new AxiCoreUser { Email = email, FullName = name, PasswordHash = BCrypt.Net.BCrypt.HashPassword(Secret(email)),
            IsActive = true, EmailConfirmed = true, MustResetPassword = false };
        var role = await core.Roles.SingleOrDefaultAsync(x => x.Name == roleName) ?? new AxiCoreRole { Name = roleName };
        core.Users.Add(account);
        core.UserRoles.Add(new AxiCoreUserRole { User = account, Role = role });
        await core.SaveChangesAsync();
    }
    else if (account.FullName != name || !secrets.ContainsKey(email))
        throw new InvalidOperationException("Existing demo email is not owned by this setup. No password was changed.");
    return account;
}
var studentUser = await Account("demo.student@axicore.example", "Demo Student - Testing Only", "Student");
var mentor = await Account("demo.mentor@axicore.example", "Demo Mentor - Testing Only", "MainMentor");
var expires = DateTime.UtcNow.AddDays(90);
foreach (var product in new[] { "AxiPlus", "AxiForge", "AxiHire" })
{
    var access = await core.UserProductAccess.SingleOrDefaultAsync(x => x.UserId == studentUser.Id && x.ProductCode == product);
    if (access is null) { access = new AxiCoreProductAccess { UserId = studentUser.Id, ProductCode = product }; core.UserProductAccess.Add(access); }
    access.Status = AxiCoreProductAccessStatuses.Active; access.ExpiresAt = expires; access.GrantedAt = DateTime.UtcNow;
}
await core.SaveChangesAsync();
var track = await plus.Tracks.SingleOrDefaultAsync(x => x.Name == "[DEMO] Complete learning workspace");
if (track is null)
{
    track = new Track { Name = "[DEMO] Complete learning workspace", Level = "Demo", IsActive = true,
        BatchPrefix = "DEMO", CourseDuration = "90-day testing access", CreatedAt = DateTime.UtcNow };
    plus.Tracks.Add(track); await plus.SaveChangesAsync();
}
var batch = await plus.Batches.SingleOrDefaultAsync(x => x.Name == "DEMO-FULL-ACCESS");
if (batch is null)
{
    batch = new Batch { Id = Guid.NewGuid(), Name = "DEMO-FULL-ACCESS", TrackId = track.Id, Level = "Demo",
        Capacity = 10, CurrentStrength = 1, IsActive = true, CreatedAt = DateTime.UtcNow, MentorId = mentor.Id };
    plus.Batches.Add(batch); await plus.SaveChangesAsync();
}
var student = await plus.Students.SingleOrDefaultAsync(x => x.UserId == studentUser.Id);
if (student is null)
{
    student = new Student { UserId = studentUser.Id, FullName = studentUser.FullName, Email = studentUser.Email,
        BatchId = batch.Id, TrackId = track.Id, JoinedDate = DateTime.UtcNow, CollegeName = "Demo Learning Lab" };
    plus.Students.Add(student); await plus.SaveChangesAsync();
}
batch.TrackId = track.Id;
student.TrackId = track.Id;
var billing = await plus.StudentBillingAccounts.SingleOrDefaultAsync(x => x.StudentId == student.Id);
if (billing is null) { billing = new StudentBillingAccount { StudentId = student.Id }; plus.StudentBillingAccounts.Add(billing); }
billing.MonthlyFee = 4999; billing.Status = BillingStatus.Active; billing.NextDueDate = expires; billing.GraceEndsAt = expires;
billing.AutoPayEnabled = false;
// A local demo entitlement is an explicit grant, not a payment or a paid subscription.
var demoModule = await plus.Modules.SingleOrDefaultAsync(x => x.Title == "[DEMO] Developer onboarding");
if (demoModule is null)
{
    demoModule = new AxiPlus.Domain.Entities.Module { Title = "[DEMO] Developer onboarding", Description = "Practice the application workflow using clearly labeled sample data.",
        IsActive = true, IsPublished = true, Order = 999 };
    plus.Modules.Add(demoModule); await plus.SaveChangesAsync();
}
var lesson = await plus.Lessons.SingleOrDefaultAsync(x => x.LessonCode == "AXICORE-DEMO-START");
if (lesson is null)
{
    lesson = new Lesson { ModuleId = demoModule.Id, LessonCode = "AXICORE-DEMO-START", Title = "[DEMO] Your first developer workflow",
        Description = "Set a learning goal, implement a small program, review it, and submit evidence.",
        Content = "1. Write a C# program that reads two integers and prints their sum.\n2. Test zero, negative, and positive values.\n3. Commit the program with a README explaining how to run it.\n4. Write a SQL SELECT query that filters a Students table by batch.\n5. Submit your repository URL and a short reflection.\nThis is a demo exercise; no certification or verified score is implied.",
        IsPublished = true, Status = "Published", PublishedAt = DateTime.UtcNow, Order = 1, EstimatedDurationMinutes = 45,
        LearningOutcomesJson = "[\"Practice C# input and output\",\"Explain basic testing\",\"Use Git and SQL\"]" };
    plus.Lessons.Add(lesson); await plus.SaveChangesAsync();
}
var modules = await plus.Modules.Where(x => x.IsPublished && plus.Lessons.Any(l => l.ModuleId == x.Id && l.IsPublished)).ToListAsync();
foreach (var module in modules)
{
    if (!await plus.TrackModules.AnyAsync(x => x.TrackId == track.Id && x.ModuleId == module.Id))
        plus.TrackModules.Add(new TrackModule { TrackId = track.Id, ModuleId = module.Id, Order = module.Order });
}
foreach (var module in modules)
{
    if (!await plus.StudentModules.AnyAsync(x => x.StudentId == student.Id && x.ModuleId == module.Id))
        plus.StudentModules.Add(new StudentModule { StudentId = student.Id, ModuleId = module.Id,
            IsUnlocked = true, Status = ModuleStatus.Active, AssignedAt = DateTime.UtcNow });
}
var lessons = await plus.Lessons.Where(x => x.IsPublished && modules.Select(m => m.Id).Contains(x.ModuleId)).ToListAsync();
foreach (var item in lessons)
{
    if (!await plus.StudentLessonProgresses.AnyAsync(x => x.StudentId == student.Id && x.LessonId == item.Id))
        plus.StudentLessonProgresses.Add(new StudentLessonProgress { StudentId = student.Id,
            LessonId = item.Id, Status = LessonStatus.Pending });
}
if (!await plus.ModuleExaminations.AnyAsync(x => x.ModuleId == demoModule.Id))
{
    var exam = new ModuleExamination { ModuleId = demoModule.Id, Title = "[DEMO] Developer workflow check", IsPublished = true,
        PassingScore = 70, DurationMinutes = 15, MaximumAttempts = 5 };
    var questions = new[] {
        ("Which command records staged Git changes?", "git commit", new[] { "git commit", "git status", "git log" }),
        ("Which SQL keyword reads rows?", "SELECT", new[] { "SELECT", "DROP", "DELETE" }),
        ("Which test input checks a boundary?", "Zero", new[] { "Zero", "Only random positive numbers", "No input" }),
        ("What should a README include?", "Run instructions", new[] { "Run instructions", "Passwords", "Private keys" }),
        ("Where should credentials be stored?", "A secret store", new[] { "A secret store", "Public source code", "A screenshot in the repository" }) };
    for (var i = 0; i < questions.Length; i++)
        exam.Questions.Add(new ModuleExaminationQuestion { QuestionText = questions[i].Item1, CorrectAnswer = questions[i].Item2,
            OptionsJson = JsonSerializer.Serialize(questions[i].Item3), Explanation = questions[i].Item2, Order = i + 1 });
    plus.ModuleExaminations.Add(exam);
}
if (!await plus.Assignments.AnyAsync(x => x.BatchId == batch.Id))
{
    for (var i = 0; i < 3; i++)
        plus.Assignments.Add(new Assignment { BatchId = batch.Id, LessonId = lesson.Id,
            Title = new[] { "[DEMO] C# and Git exercise", "[DEMO] SQL and API lab", "[DEMO] Portfolio capstone" }[i],
            Description = "Complete the lesson exercise, add run instructions and test evidence, and submit your own repository. Demo workflow only.",
            DueAt = DateTime.UtcNow.AddDays(3 + i * 7), AssignedMentorUserId = mentor.Id, CreatedByUserId = mentor.Id, SourceRole = "MainMentor" });
}
if (!await plus.BatchTimetableEntries.AnyAsync(x => x.BatchId == batch.Id))
    foreach (var day in new[] { DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday })
        plus.BatchTimetableEntries.Add(new BatchTimetableEntry { BatchId = batch.Id, DayOfWeek = day,
            StartTime = new TimeOnly(18, 0), EndTime = new TimeOnly(19, 30), Title = "[DEMO] Guided practice and review",
            Format = "Workshop", Purpose = "Practice, get feedback, and improve", Location = "Demo classroom", ActivityType = TimetableActivityType.Class });
if (!await plus.Sessions.AnyAsync(x => x.BatchId == batch.Id))
{
    for (var i = -2; i <= 2; i++)
    {
        var session = new Session { BatchId = batch.Id, Title = "[DEMO] Learning session " + (i + 3),
            StartTime = DateTime.UtcNow.Date.AddDays(i * 2).AddHours(12.5), EndTime = DateTime.UtcNow.Date.AddDays(i * 2).AddHours(14) };
        plus.Sessions.Add(session);
        if (i < 0) plus.Attendances.Add(new Attendance { StudentId = student.Id, SessionId = session.Id, Status = AttendanceStatus.Present });
    }
}
if (!await plus.StudentNotifications.AnyAsync(x => x.StudentId == student.Id))
    plus.StudentNotifications.Add(new StudentNotification { StudentId = student.Id, Title = "[DEMO] Welcome to all three products",
        Message = "Use the same email and password for AxiPlus, AxiForge and AxiHire Student login. Sample attendance is for testing only; no paid transaction, real meeting, or verified achievement has been created." });
if (!await plus.SupportTickets.AnyAsync(x => x.StudentId == student.Id))
    plus.SupportTickets.Add(new SupportTicket { StudentId = student.Id, Subject = "[DEMO] How to submit an assignment?",
        Message = "A sample ticket for exercising mentor support.", MentorResponse = "Add your repository URL in Assignments after completing the exercise." });
await plus.SaveChangesAsync();
if (!await hire.CandidatePassportSnapshots.AnyAsync(x => x.AxiCoreUserId == studentUser.Id))
{
    hire.CandidatePassportSnapshots.Add(new CandidatePassportSnapshot { AxiCoreUserId = studentUser.Id, DisplayName = studentUser.FullName,
        EmailAddress = studentUser.Email, Headline = "Demo account - not a real candidate", VerificationStatus = "Demo - Unverified",
        EmployerProfileSharingConsent = false, SkillSummary = "Sample profile for testing product access. No verified achievements." });
    await hire.SaveChangesAsync();
}
Console.WriteLine($"Demo ready: {studentUser.Email}; {modules.Count} accessible modules; {lessons.Count} accessible lessons.");
Console.WriteLine($"Access expires (UTC): {expires:yyyy-MM-dd}. Credentials saved locally to .local/demo-accounts.json.");


