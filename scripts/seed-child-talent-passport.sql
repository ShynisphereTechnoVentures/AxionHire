-- Creates/updates the linked Child demo Talent Passport after AxiPlus synchronization.
-- Development/demo data only. Production candidate consent must be collected through the UI.
DO $$
DECLARE
    child_candidate uuid;
BEGIN
    SELECT "Id" INTO child_candidate
    FROM "CandidatePassportSnapshots"
    WHERE lower("EmailAddress") = 'child@axiplus.com';

    IF child_candidate IS NULL THEN
        RAISE EXCEPTION 'Run AxiHire candidate synchronization before this script.';
    END IF;

    UPDATE "CandidatePassportSnapshots" SET
        "DisplayName" = 'Child Student',
        "Headline" = 'Aspiring .NET full-stack developer | Evidence-backed learner',
        "PrimarySkill" = 'C# and ASP.NET Core',
        "SkillSummary" = 'C#, OOP, ASP.NET Core, Blazor, REST APIs, PostgreSQL, Git, debugging and unit testing',
        "ReadinessScore" = 78,
        "VerificationStatus" = 'Mentor Verified',
        "MobileNumber" = '+91 90000 12345',
        "CurrentAddress" = 'Chennai, Tamil Nadu',
        "PermanentAddress" = 'Chennai, Tamil Nadu',
        "PreferredLanguage" = 'English, Tamil',
        "StudentIdNumber" = 'AXI-CHILD-2026',
        "HighestQualification" = 'Undergraduate',
        "CurrentQualification" = 'B.Sc. Computer Science',
        "CollegeOrUniversity" = 'Axionora Partner College',
        "Degree" = 'B.Sc. Computer Science',
        "BranchOrSpecialization" = 'Software Development',
        "ExpectedGraduationYear" = 2027,
        "CgpaOrPercentage" = '8.2 CGPA',
        "CurrentStatus" = 'Student / Fresher',
        "DesiredJobRole" = 'Junior .NET Developer',
        "PreferredTechnologyStack" = '.NET, Blazor, PostgreSQL, Azure',
        "PreferredIndustry" = 'Software and Education Technology',
        "PreferredLocation" = 'Chennai, Bengaluru or Remote',
        "WorkPreference" = 'Hybrid / Remote',
        "WillingToRelocate" = true,
        "ProgrammingLanguages" = 'C#, JavaScript, SQL',
        "Frameworks" = 'ASP.NET Core, Blazor',
        "Databases" = 'PostgreSQL, SQL fundamentals',
        "CloudPlatforms" = 'Azure fundamentals',
        "Tools" = 'Git, GitHub, Visual Studio, Postman',
        "Certifications" = 'AxiPlus Foundation Track - In Progress',
        "PreviousProjects" = 'Student Learning Tracker; REST API Practice Project',
        "GitHubProfile" = 'https://github.com/axionora/child-student',
        "PortfolioWebsite" = 'https://portfolio.axionora.local/child-student',
        "LinkedInProfile" = 'https://linkedin.com/in/axionora-child-student',
        "ResumeUploaded" = true,
        "PortfolioAvailable" = true,
        "MockInterviewCompleted" = true,
        "InternshipCompleted" = false,
        "TermsAccepted" = true,
        "PrivacyConsent" = true,
        "DataProcessingConsent" = true,
        "EducationVerificationConsent" = true,
        "EmploymentVerificationConsent" = true,
        "EmployerProfileSharingConsent" = true,
        "CommunicationPreferences" = 'Email and platform notifications',
        "DataSharingPreferences" = 'Verified employers only',
        "PersonalIdentityStatus" = 'Platform Observed',
        "VerifiedIdentityStatus" = 'Mentor Verified',
        "DynamicProfessionalStatus" = 'Actively Learning',
        "UpdatedAt" = now()
    WHERE "Id" = child_candidate;

    INSERT INTO "TalentEvidenceRecords"
        ("Id", "CandidatePassportSnapshotId", "Category", "CompetencyKey", "Title", "Detail", "EvidenceType", "ConfidenceLevel", "SourceProduct", "Evaluator", "Score", "ObservationCount", "DurationMinutes", "AttemptCount", "HintsUsed", "IntegrityStatus", "ArtifactUrl", "MetadataJson", "CandidateConsent", "ObservedAt", "ValidUntil")
    SELECT gen_random_uuid(), child_candidate, v.category, v.competency, v.title, v.detail,
           v.evidence_type, v.confidence, v.source_product, v.evaluator, v.score,
           v.observations, v.duration_minutes, v.attempts, v.hints, v.integrity,
           v.artifact_url, '{}', true, now(), now() + interval '12 months'
    FROM (VALUES
        ('Technical', 'csharp', 'C# Programming Fundamentals', 'Variables, input/output, conditions, loops and functions demonstrated in coding practice.', 'CodingAssessment', 'Platform Observed', 'AxiForge', 'Automated test runner', 82, 4, 18, 2, 0, 'Authorship Observed', '/practice/csharp-welcome-badge'),
        ('ProblemSolving', 'solution_accuracy', 'Verified Coding Challenge', 'Welcome Badge challenge accepted with 4 of 4 test cases.', 'TestResult', 'Platform Observed', 'AxiForge', 'Local validation engine', 100, 4, 12, 2, 0, 'No similarity concern', '/practice/csharp-welcome-badge'),
        ('Learning', 'course_progress', 'AxiPlus Foundation Progress', 'Consistent lesson, module and practice participation.', 'LearningRecord', 'Platform Observed', 'AxiPlus', 'Learning platform', 76, 12, 480, 1, 1, 'Verified account activity', '/student/modules'),
        ('Reliability', 'attendance', 'Attendance and Timeliness', 'Regular attendance and on-time learning activity.', 'AttendanceRecord', 'Mentor Verified', 'AxiPlus', 'Assigned mentor', 88, 10, NULL, NULL, NULL, 'Mentor reviewed', '/student/dashboard'),
        ('Project', 'full_stack_project', 'Student Learning Tracker', 'Built a small Blazor and REST API learning tracker with PostgreSQL.', 'ProjectReview', 'Mentor Verified', 'AxiPlus', 'Project mentor', 79, 3, 720, 2, 2, 'Repository reviewed', 'https://github.com/axionora/child-student'),
        ('Communication', 'technical_explanation', 'Technical Presentation', 'Explained API request flow and database relationships in a mentor review.', 'Presentation', 'Mentor Verified', 'AxiPlus', 'Communication mentor', 74, 2, 20, 1, 0, 'Recorded with consent', '/evidence/presentation'),
        ('LearningAgility', 'feedback_application', 'Applied Mentor Feedback', 'Reduced hints and corrected implementation after structured review.', 'ProgressObservation', 'Mentor Verified', 'AxiPlus', 'Assigned mentor', 84, 4, NULL, 2, 1, 'Longitudinal observation', '/student/progress'),
        ('WorkplaceReadiness', 'delivery', 'Workplace Readiness', 'Demonstrated task updates, Git usage, documentation and blocker escalation.', 'MentorEvaluation', 'Mentor Verified', 'AxiPlus', 'Assigned mentor', 77, 5, NULL, NULL, NULL, 'Structured rubric', '/student/readiness')
    ) AS v(category, competency, title, detail, evidence_type, confidence, source_product, evaluator, score, observations, duration_minutes, attempts, hints, integrity, artifact_url)
    WHERE NOT EXISTS (
        SELECT 1 FROM "TalentEvidenceRecords" e
        WHERE e."CandidatePassportSnapshotId" = child_candidate AND e."Title" = v.title
    );

    INSERT INTO "AxiHireUserCredentials"
        ("Id", "UserName", "NormalizedUserName", "Email", "NormalizedEmail", "DisplayName", "Role", "PasswordHash", "PasswordSalt", "CandidatePassportSnapshotId", "RecruiterOrganizationId", "IsActive", "MustChangePassword", "CreatedAt", "LastLoginAt")
    SELECT gen_random_uuid(), 'child', 'CHILD', 'child@axiplus.com', 'CHILD@AXIPLUS.COM',
           'Child Student', 'Student', source."PasswordHash", source."PasswordSalt",
           child_candidate, NULL, true, false, now(), NULL
    FROM "AxiHireUserCredentials" source
    WHERE source."UserName" = 'student1'
      AND NOT EXISTS (SELECT 1 FROM "AxiHireUserCredentials" x WHERE x."NormalizedUserName" = 'CHILD');
END $$;
