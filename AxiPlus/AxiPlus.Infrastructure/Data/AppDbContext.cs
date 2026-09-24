using AxiPlus.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AxiPlus.Infrastructure.Data;

public class AppDbContext : DbContext
{
    /// <summary>
    /// Initializes a new instance of AppDbContext.
    /// </summary>
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Student> Students => Set<Student>();
    public DbSet<GuardianStudentLink> GuardianStudentLinks => Set<GuardianStudentLink>();

    public DbSet<Batch> Batches => Set<Batch>();

    public DbSet<BatchTimetableEntry> BatchTimetableEntries =>
        Set<BatchTimetableEntry>();

    public DbSet<AdminNotification> AdminNotifications =>
        Set<AdminNotification>();

    public DbSet<Session> Sessions => Set<Session>();

    public DbSet<Attendance> Attendances => Set<Attendance>();

    public DbSet<Assignment> Assignments => Set<Assignment>();

    public DbSet<AssignmentSubmission> AssignmentSubmissions => Set<AssignmentSubmission>();

    public DbSet<StudentNotification> StudentNotifications => Set<StudentNotification>();

    public DbSet<SupportTicket> SupportTickets => Set<SupportTicket>();

    public DbSet<MentorProfile> MentorProfiles => Set<MentorProfile>();

    public DbSet<SalarySlip> SalarySlips => Set<SalarySlip>();

    public DbSet<MeetingRequest> MeetingRequests => Set<MeetingRequest>();

    public DbSet<AttendanceDiscrepancy> AttendanceDiscrepancies =>
        Set<AttendanceDiscrepancy>();

    public DbSet<StudentBillingAccount> StudentBillingAccounts =>
        Set<StudentBillingAccount>();

    public DbSet<StudentPayment> StudentPayments => Set<StudentPayment>();

    public DbSet<Track> Tracks => Set<Track>();

    public DbSet<Module> Modules => Set<Module>();

    public DbSet<Lesson> Lessons => Set<Lesson>();

    public DbSet<LessonVersion> LessonVersions => Set<LessonVersion>();

    public DbSet<ModuleResource> ModuleResources => Set<ModuleResource>();

    public DbSet<TrackModule> TrackModules => Set<TrackModule>();


    public DbSet<ModuleExamination> ModuleExaminations => Set<ModuleExamination>();

    public DbSet<ModuleExaminationQuestion> ModuleExaminationQuestions => Set<ModuleExaminationQuestion>();

    public DbSet<ModuleExaminationAttempt> ModuleExaminationAttempts => Set<ModuleExaminationAttempt>();

    public DbSet<StudentAcademicStateHistory> StudentAcademicStateHistories => Set<StudentAcademicStateHistory>();

    public DbSet<StudentPerformanceReview> StudentPerformanceReviews => Set<StudentPerformanceReview>();

    public DbSet<StudentRecoveryPlan> StudentRecoveryPlans => Set<StudentRecoveryPlan>();

    public DbSet<StudentReallocationHistory> StudentReallocationHistories => Set<StudentReallocationHistory>();
    public DbSet<InternshipOpportunity> InternshipOpportunities => Set<InternshipOpportunity>();
    public DbSet<InternshipApplication> InternshipApplications => Set<InternshipApplication>();
    public DbSet<PlacementOpportunity> PlacementOpportunities => Set<PlacementOpportunity>();
    public DbSet<PlacementApplication> PlacementApplications => Set<PlacementApplication>();
    public DbSet<StudentCertificate> StudentCertificates => Set<StudentCertificate>();
    /// <summary>
    /// Performs the on model creating operation for AppDbContext.
    /// </summary>
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        builder.Entity<GuardianStudentLink>().Property(x => x.ConsentReference).HasMaxLength(500);
        builder.Entity<GuardianStudentLink>().HasIndex(x => new { x.GuardianUserId, x.StudentId })
            .IsUnique().HasFilter("\"RevokedAt\" IS NULL");
    }

    public DbSet<LessonLiveClass> LessonLiveClasses => Set<LessonLiveClass>();

    public DbSet<StudentLessonProgress> StudentLessonProgresses => Set<StudentLessonProgress>();

    public DbSet<StudentModule> StudentModules => Set<StudentModule>();


}
