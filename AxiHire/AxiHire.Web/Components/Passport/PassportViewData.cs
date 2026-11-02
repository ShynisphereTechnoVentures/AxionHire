using AxiHire.Application.DTOs;

namespace AxiHire.Web.Components.Passport;

public sealed record PassportMetric(string Label, decimal Value, string Suffix, string Source, string Kind = "Calculated score");
public sealed record PassportSkill(string Name, int Score, int Confidence, string Source, int Mentor, int Ai);
public sealed record PassportEvidence(string Title, string Category, string Source, string Status, string Detail, DateTime At, int? Score = null, int? Confidence = null);
public sealed record PassportSeries(string Name, string[] Labels, decimal[] Values);
public sealed class PassportViewData
{
    public bool IsDemo { get; init; }
    public string Name { get; init; } = "Student";
    public string Headline { get; init; } = "Learning, building and growing";
    public int Completion { get; init; }
    public List<PassportMetric> Overview { get; init; } = [];
    public List<PassportMetric> Learning { get; init; } = [];
    public List<PassportMetric> Coding { get; init; } = [];
    public List<PassportMetric> Career { get; init; } = [];
    public List<PassportSkill> Skills { get; init; } = [];
    public List<PassportEvidence> Evidence { get; init; } = [];
    public List<PassportSeries> Trends { get; init; } = [];
    public List<(string Name, int Value)> Modules { get; init; } = [];
    public List<(string Name, int Value)> Languages { get; init; } = [];
    public List<(string Name, int Value)> Difficulty { get; init; } = [];
    public List<(string Name, string Detail, string Status)> Assignments { get; init; } = [];
    public List<(string Name, string Detail, string Status)> Schedule { get; init; } = [];
    public List<(string Name, string Detail, string Status)> Submissions { get; init; } = [];
    public List<(string Name, string Detail, string Status)> Applications { get; init; } = [];
    public List<(string Name, int Value)> Roles { get; init; } = [];
    public List<string> Gaps { get; init; } = [];
    public List<string> Recommendations { get; init; } = [];
    public List<AxiPassportScoreContributionDto> Contributions { get; init; } = [];
    public string Consent { get; init; } = "Sharing is managed in your student workspace.";

    public static PassportViewData From(AxiPassportAnalyticsDto p, CandidateDetailDto candidate,
        IEnumerable<JobPostingDto> jobs, IEnumerable<JobApplicationDto> applications) => new()
    {
        Name = candidate.DisplayName, Headline = candidate.Headline, Completion = p.Executive.ProfileCompletionPercent,
        Overview = [new("Employability", p.Executive.EmployabilityScore / 10m, "/ 100", "AxiHire"), new("Attendance", p.Academic.AttendancePercent, "%", "AxiPlus", "Observed data"), new("Problems solved", p.Coding.ProblemsSolved, "", "AxiForge", "Observed data"), new("Track progress", p.Academic.CompletionRatePercent, "%", "AxiPlus")],
        Learning = [new("Courses completed", p.Academic.CoursesCompleted, $"/ {p.Academic.CoursesEnrolled}", "AxiPlus", "Observed data"), new("Attendance", p.Academic.AttendancePercent, "%", "AxiPlus", "Observed data"), new("Learning hours", p.Academic.TotalLearningHours, "h", "AxiPlus", "Observed data"), new("Assessment average", p.Academic.AverageAssessmentScore, "%", "AxiPlus")],
        Coding = [new("Problems solved", p.Coding.ProblemsSolved, "", "AxiForge", "Observed data"), new("Submissions", p.Coding.TotalSubmissions, "", "AxiForge", "Observed data"), new("Accuracy", p.Coding.AccuracyPercent, "%", "AxiForge"), new("Test pass rate", p.Coding.TestCasePassRatePercent, "%", "AxiForge")],
        Career = [new("Placement readiness", p.Executive.PlacementReadinessPercent, "%", "AxiHire"), new("Technical score", p.Career.TechnicalScore, "/ 100", "AxiHire"), new("Soft skills", p.Career.SoftSkillScore, "/ 100", "AxiHire"), new("Profile completion", p.Executive.ProfileCompletionPercent, "%", "AxiHire")],
        Skills = p.Skills.Select(s => new PassportSkill(s.SkillName, s.SkillLevel, s.ConfidencePercent, s.VerificationSource, s.MentorRating, s.AiRating)).ToList(),
        Modules = p.Academic.ModulePerformance.Select(m => (m.Label, m.Score)).ToList(),
        Languages = Distribution(p.Coding.LanguageDistribution),
        Difficulty = Distribution(p.Coding.DifficultyDistribution),
        Trends = [new("Learning activity over time", [], []), Chart(p, "Coding Progress Trend"), Chart(p, "Academic Trends")],
        Evidence = p.Timeline.Select(e => new PassportEvidence(e.Title, e.Source == "AxiPlus" ? "Learning" : e.Source == "AxiForge" ? "Coding" : "Career", e.Source, "Recorded", e.Detail, e.At))
            .Concat(p.Profile.Documents.Select(d => new PassportEvidence(d.FileName, "Documents", "AxiHire", d.VerificationStatus, d.DocumentType, d.UploadedAt))).OrderByDescending(x => x.At).ToList(),
        Roles = jobs.Take(6).Select(j => (j.Title, j.MatchScore)).ToList(),
        Applications = applications.Select(a => (a.JobTitle, a.OrganizationName, a.Status)).ToList(),
        Gaps = p.Career.SkillGaps.ToList(), Recommendations = p.TalentPassport.EmployerSummary.TrainingAreas.ToList(),
        Contributions = p.ScoreBreakdown,
        Consent = p.Profile.EmployerProfileSharingConsent ? "Employer profile sharing is enabled. Manage access in your student workspace." : "Employer profile sharing is off. Your profile is private unless you grant access."
    };

    private static List<(string Name, int Value)> Distribution(List<AxiPassportTableRowDto> rows)
    {
        var total = rows.Sum(r => Math.Max(0, r.Score));
        return rows.Select(r => (r.Label, total == 0 ? 0 : (int)Math.Round(Math.Max(0, r.Score) * 100m / total))).ToList();
    }

    private static PassportSeries Chart(AxiPassportAnalyticsDto passport, string name)
    {
        var chart = passport.Charts.FirstOrDefault(c => c.Name == name);
        return new(name, chart?.Points.Select(x => x.Label).ToArray() ?? [], chart?.Points.Select(x => x.Value).ToArray() ?? []);
    }

    public static PassportViewData Demo() => new()
    {
        IsDemo = true, Name = "Aarav Mehta", Headline = "Full-Stack Developer in Training", Completion = 85,
        Overview = [new("Employability",78,"/ 100","AxiHire"),new("Attendance",92,"%","AxiPlus","Observed data"),new("Problems solved",46,"","AxiForge","Observed data"),new("Track progress",68,"%","AxiPlus")],
        Learning = [new("Weeks active",12,"","AxiPlus","Observed data"),new("Attendance",92,"%","AxiPlus","Observed data"),new("Learning hours",48,"h","AxiPlus","Observed data"),new("Assignments",8,"/ 12","AxiPlus","Observed data")],
        Coding = [new("Problems solved",46,"","AxiForge","Observed data"),new("Submissions",67,"","AxiForge","Observed data"),new("Accuracy",69,"%","AxiForge"),new("Test pass rate",81,"%","AxiForge")],
        Career = [new("Placement readiness",77,"%","AxiHire"),new("Technical score",79,"/ 100","AxiForge"),new("Soft skills",72,"/ 100","AxiHire"),new("Profile completion",85,"%","AxiHire")],
        Skills = [new("Technical capability",79,82,"AxiForge",82,79),new("Problem solving",82,85,"AxiForge",85,78),new("Communication",72,68,"AxiHire",72,68),new("Professional indicators",76,78,"AxiHire",78,72),new("Commitment & consistency",84,87,"AxiPlus",84,85),new("Learning agility",86,84,"AxiPlus",92,89),new("Workplace readiness",74,71,"AxiHire",80,74)],
        Modules = [("HTML & CSS",100),("JavaScript",84),("React",42),("Backend development",0)],
        Languages = [("JavaScript",54),("C#",28),("Python",18)], Difficulty = [("Easy",52),("Medium",35),("Hard",13)],
        Trends = [new("Weekly progress", ["W1","W2","W3","W4","W5","W6","W7","W8","W9","W10","W11","W12"], [35,38,49,52,59,65,72,80,80,85,85,89]),new("Coding practice",["W1","W2","W3","W4","W5","W6","W7","W8","W9","W10","W11","W12"],[1,3,1,3,5,7,8,11,7,7,9,12]),new("Attendance",["W1","W2","W3","W4","W5","W6","W7","W8"],[85,92,96,90,82,89,90,94])],
        Assignments = [("Portfolio landing page","Responsive web design","Submitted"),("JavaScript DOM project","Interactive application","In progress"),("React components","Reusable UI components","Not started"),("API integration","Connect your application","Not started")],
        Schedule = [("React fundamentals","Monday · 10:00–11:30","Class"),("Backend concepts","Tuesday · 10:00–11:30","Class"),("Project work session","Wednesday · 14:00–16:00","Workshop"),("Career talk: Tech roles","Thursday · 16:00–17:00","Mentoring")],
        Submissions = [("Two Sum","JavaScript · 11/11 tests · 56 ms","Accepted"),("Valid Parentheses","Python · 11/11 tests · 42 ms","Accepted"),("Merge Sorted Array","C# · 8/11 tests · 120 ms","Wrong answer"),("Fetch User Data","JavaScript · 9/14 tests · 210 ms","Runtime error"),("DOM Toggle","JavaScript · 11/11 tests · 48 ms","Accepted")],
        Applications = [("Frontend Developer","Horizon Tech","Interview"),("Junior Full-Stack Developer","Northstar Labs","Screening"),("Software Engineer Intern","Bright Apps","Applied")],
        Roles = [("Frontend Developer",84),("Junior Full-Stack Developer",79)], Gaps = ["System design","DevOps basics","Database optimization","Technical communication"],
        Recommendations = ["Complete system design fundamentals","Build and deploy a full-stack project","Practice one more mock interview"],
        Evidence = [new("Data structures assignment reviewed","Learning","AxiPlus","Verified","Data Structures · Assignment reviewed by a mentor.",new(2025,5,10),88,82),new("Coding problem accepted","Coding","AxiForge","Verified","Algorithms · All 11 test cases passed.",new(2025,4,28),100,95),new("Module exam passed","Assessments","AxiPlus","Proctored","Web Development · 60 minutes · Attempt 1 of 3 · No hints used.",new(2025,4,15),78,88),new("Mentor skill verification","Skills","AxiHire","Verified","Full-stack development · Mentor observation.",new(2025,4,3),null,90),new("Internship project","Projects","AxiHire","Verified","Full-stack development · Project review.",new(2025,3,20),92,80),new("Certificate issued","Credentials","AxiPlus","Verified","Full-stack development · Completion credential.",new(2025,2,12),null,100)],
        Contributions = [new(){Area="Frontend development",Score=85,Weight=25,WeightedPoints=21,Source="AxiForge"},new(){Area="Backend development",Score=78,Weight=20,WeightedPoints=16,Source="AxiForge"},new(){Area="Problem solving",Score=82,Weight=20,WeightedPoints=16,Source="AxiForge"},new(){Area="Communication",Score=70,Weight=15,WeightedPoints=11,Source="AxiHire"},new(){Area="Team collaboration",Score=75,Weight=10,WeightedPoints=8,Source="AxiHire"},new(){Area="Learning agility",Score=80,Weight=10,WeightedPoints=8,Source="AxiPlus"}],
        Consent = "Demo sharing is off. This sample profile is not published to employers."
    };
}
