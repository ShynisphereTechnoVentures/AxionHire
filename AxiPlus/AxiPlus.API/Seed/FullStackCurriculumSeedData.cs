namespace AxiPlus.API.Seed;

/// <summary>
/// Provides the versioned 24-week full-stack curriculum used by AxiPlus.
/// </summary>
internal static class FullStackCurriculumSeedData
{
    public static readonly IReadOnlyList<CatalogTrackSeed> Tracks = BuildTracks();

    /// <summary>
    /// Builds the four ordered tracks, 24 modules, and 96 lessons from compact curriculum rows.
    /// </summary>
    private static IReadOnlyList<CatalogTrackSeed> BuildTracks()
    {
        var trackDefinitions = new[]
        {
            new TrackDefinition(
                0,
                "Foundation Track",
                ["Foundation", "Professional & Digital Foundations"],
                "Foundation",
                "FDT",
                "Entry-level technology learner",
                "4 weeks",
                "Build learning habits, computational thinking, tool confidence, communication, and evidence discipline before specialization.",
                1,
                4),
            new TrackDefinition(
                1,
                "Frontend Web Engineering",
                ["Full-Stack Web Development", "Full Stack Development"],
                "Career",
                "FWE-",
                "Junior Frontend Developer, Web Developer",
                "6 weeks",
                "Create accessible, responsive, interactive interfaces and connect them to real APIs using maintainable frontend practices.",
                5,
                10),
            new TrackDefinition(
                2,
                "Backend, Data & Cloud Engineering",
                [],
                "Career",
                "BDC-",
                ".NET Backend Developer, Full-Stack Developer",
                "8 weeks",
                "Design secure APIs, model relational data, implement business workflows, test services, and deploy production-shaped applications.",
                11,
                18),
            new TrackDefinition(
                3,
                "Career Readiness, Capstone & Placement",
                [],
                "Career",
                "CRP-",
                "Junior Full-Stack Developer, Software Engineer",
                "6 weeks",
                "Convert technical learning into credible project evidence, interview performance, professional communication, and verified job readiness.",
                19,
                24)
        };

        var modules = ParseModules();
        var lessons = ParseLessons()
            .GroupBy(x => x.ModuleNumber)
            .ToDictionary(x => x.Key, x => (IReadOnlyList<CatalogLessonSeed>)x.ToList());

        return trackDefinitions
            .Select(track => new CatalogTrackSeed(
                track.Priority,
                track.Name,
                track.Aliases,
                track.Level,
                track.BatchPrefix,
                track.TargetJobRoles,
                track.CourseDuration,
                track.Outcome,
                modules
                    .Where(x => x.Number >= track.FirstModule && x.Number <= track.LastModule)
                    .Select(module => new CatalogModuleSeed(
                        module.Number,
                        module.Title,
                        $"{module.Title}. {track.Outcome}",
                        lessons[module.Number]))
                    .ToList(),
                ReplaceModuleMappings: true))
            .ToList();
    }

    /// <summary>
    /// Parses the authoritative module list from the approved curriculum.
    /// </summary>
    private static IReadOnlyList<ModuleDefinition> ParseModules() =>
        ModuleRows
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(row => row.Split('|', 2, StringSplitOptions.TrimEntries))
            .Select(parts => new ModuleDefinition(int.Parse(parts[0]), parts[1]))
            .ToList();

    /// <summary>
    /// Parses lesson codes and titles and derives the repeated evidence pattern used by every module.
    /// </summary>
    private static IReadOnlyList<CatalogLessonSeed> ParseLessons() =>
        LessonRows
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(row => row.Split('|', 2, StringSplitOptions.TrimEntries))
            .Select(parts =>
            {
                var codeParts = parts[0].Split('.');
                var lessonOrder = int.Parse(codeParts[1]);
                return new CatalogLessonSeed(
                    int.Parse(codeParts[0]),
                    lessonOrder,
                    parts[0],
                    parts[1],
                    EvidenceFor(lessonOrder));
            })
            .ToList();

    /// <summary>
    /// Returns the evidence artifact required by each lesson position in a module.
    /// </summary>
    private static string EvidenceFor(int lessonOrder) => lessonOrder switch
    {
        1 => "Guided lab + reflection",
        2 => "Practice submission",
        3 => "Applied build artifact",
        4 => "Checkpoint/demo + feedback",
        _ => throw new InvalidOperationException($"Unsupported lesson order {lessonOrder}.")
    };

    private const string ModuleRows = """
        1|Learning Launch & Developer Mindset
        2|Computer, Web & Command-Line Essentials
        3|Programming Logic with JavaScript
        4|Git, Collaboration & Communication
        5|Semantic HTML & Accessibility
        6|CSS Foundations & Responsive Design
        7|JavaScript for the Browser
        8|APIs & Asynchronous Interfaces
        9|Component-Based Frontend
        10|Frontend Quality & Showcase
        11|C# & Object-Oriented Programming
        12|ASP.NET Core Web APIs
        13|SQL & Relational Data Modeling
        14|EF Core & Persistence
        15|Identity, Security & Authorization
        16|Architecture, Testing & Observability
        17|Containers, CI/CD & Cloud
        18|Full-Stack Integration Sprint
        19|DSA & Problem-Solving Practice
        20|System Design & Engineering Decisions
        21|Capstone Discovery & Build
        22|Resume, Portfolio & Professional Brand
        23|Interview & Workplace Communication
        24|Readiness Validation & Transition
        """;

    private const string LessonRows = """
        1.1|Program orientation, outcomes, baseline diagnostic, and personal goal plan
        1.2|How software teams work: roles, lifecycle, agile rituals, and professional conduct
        1.3|Computational thinking: decomposition, patterns, abstraction, and algorithms
        1.4|Learning system setup: study calendar, reflection log, portfolio, and evidence rules
        2.1|Files, folders, paths, permissions, processes, and safe workstation habits
        2.2|Internet and web fundamentals: client, server, HTTP, DNS, browser, and API
        2.3|Command-line navigation, file operations, environment variables, and troubleshooting
        2.4|Developer setup lab: editor, browser tools, terminal, extensions, and workspace hygiene
        3.1|Values, variables, data types, operators, input/output, and debugging
        3.2|Conditions, loops, truth tables, and tracing program flow
        3.3|Functions, parameters, return values, scope, and clean naming
        3.4|Arrays, objects, simple algorithms, and a console mini-project
        4.1|Git concepts: repository, commit, branch, merge, and history
        4.2|GitHub workflow: clone, push, pull request, issue, and code review etiquette
        4.3|Technical communication: questions, status updates, demos, and documentation
        4.4|Foundation checkpoint: team challenge, demo, retrospective, and growth plan
        5.1|Document structure, semantic elements, links, media, tables, and forms
        5.2|Form labels, validation, keyboard navigation, landmarks, and accessible names
        5.3|Metadata, SEO basics, performance-aware assets, and browser inspection
        5.4|Build: accessible multi-page personal profile and project showcase
        6.1|Cascade, specificity, box model, units, typography, color, and spacing
        6.2|Flexbox and Grid for common page and component layouts
        6.3|Responsive design, breakpoints, mobile-first styling, and fluid media
        6.4|Build: responsive product landing page from a design brief
        7.1|DOM selection, traversal, events, forms, and dynamic rendering
        7.2|Modern JavaScript: destructuring, spread, modules, array methods, and errors
        7.3|State in the browser, local storage, validation, and reusable UI functions
        7.4|Build: task or habit tracker with persistence and accessible interactions
        8.1|JSON, REST conventions, request methods, status codes, and API documentation
        8.2|Promises, async/await, fetch, loading states, retries, and failure handling
        8.3|Authentication concepts, safe client storage, CORS, and basic security boundaries
        8.4|Build: data dashboard consuming a public or AxiCore training API
        9.1|Component thinking, props/parameters, composition, and design-system basics
        9.2|Routing, forms, validation, state flow, and reusable service layers
        9.3|Testing UI behavior, browser debugging, performance, and accessibility audit
        9.4|Build: multi-page learner dashboard with reusable components
        10.1|Requirements to user stories, acceptance criteria, and task breakdown
        10.2|Code organization, linting, formatting, review checklist, and refactoring
        10.3|Deployment fundamentals, environment configuration, and release verification
        10.4|Frontend capstone review: live demo, code walk-through, and portfolio write-up
        11.1|C# types, control flow, methods, collections, exceptions, and debugging
        11.2|Classes, interfaces, encapsulation, inheritance, composition, and SOLID thinking
        11.3|LINQ, asynchronous programming, nullable safety, and clean error handling
        11.4|Build: domain-driven console application with tests and documentation
        12.1|HTTP API design, controllers/endpoints, DTOs, validation, and dependency injection
        12.2|Service layers, mapping, configuration, logging, and standardized errors
        12.3|OpenAPI, pagination, filtering, versioning, and idempotent workflows
        12.4|Build: course or practice-management API with documented endpoints
        13.1|Tables, keys, relationships, constraints, normalization, and data integrity
        13.2|SELECT, JOIN, GROUP BY, subqueries, aggregates, and query reasoning
        13.3|Indexes, transactions, isolation concepts, query plans, and safe migrations
        13.4|Lab: design and query a learning-platform PostgreSQL database
        14.1|DbContext, entities, mappings, relationships, and repository boundaries
        14.2|Migrations, seed data, tracking, transactions, concurrency, and performance
        14.3|Query projection, pagination, audit metadata, and soft-delete patterns
        14.4|Build: persistent API with integration tests and repeatable database setup
        15.1|Authentication vs authorization, identity lifecycle, cookies, tokens, and sessions
        15.2|Role, policy, ownership, and tenant-aware authorization
        15.3|OWASP risks: injection, XSS, CSRF, broken access control, secrets, and logging
        15.4|Security lab: threat model, abuse tests, audit events, and remediation report
        16.1|Clean Architecture, domain boundaries, contracts, and dependency direction
        16.2|Unit, integration, contract, and end-to-end test strategy
        16.3|Structured logging, correlation IDs, health checks, metrics, and diagnostics
        16.4|Quality gate: automated tests, code review, performance check, and release decision
        17.1|Containers, images, Dockerfiles, Compose, networking, and persistent storage
        17.2|CI pipeline stages: restore, build, test, scan, package, and artifact handling
        17.3|Cloud concepts, managed PostgreSQL, app hosting, configuration, and secrets
        17.4|Deploy: full-stack application with smoke test, rollback plan, and runbook
        18.1|Integration contract, frontend-backend coordination, and vertical slicing
        18.2|Real-time updates, background jobs, file storage, and notification patterns
        18.3|Defect triage, performance tuning, accessibility, and security regression
        18.4|Sprint review: stakeholder demo, technical retrospective, and evidence capture
        19.1|Complexity intuition, arrays, strings, hashing, and two-pointer patterns
        19.2|Stacks, queues, recursion, searching, sorting, and debugging strategies
        19.3|Trees, graphs, and dynamic-programming awareness at entry level
        19.4|Timed coding assessment, explanation review, and targeted remediation plan
        20.1|Requirements, constraints, quality attributes, and design tradeoffs
        20.2|API, data, caching, messaging, storage, and scaling fundamentals
        20.3|Security, reliability, observability, and failure-mode thinking
        20.4|Design review: present a small-system architecture and defend decisions
        21.1|Problem discovery, user research, scope, success metrics, and proposal
        21.2|Architecture, backlog, delivery plan, risk register, and definition of done
        21.3|Two build iterations with mentor reviews, tests, deployment, and documentation
        21.4|Final capstone demo, technical defense, retrospective, and handover package
        22.1|Evidence-based resume, skills matrix, achievement statements, and tailoring
        22.2|GitHub and portfolio curation, case study writing, and project storytelling
        22.3|Professional networking, job search workflow, outreach, and application tracking
        22.4|Portfolio panel review and recruiter-safe AxiPassport verification
        23.1|Behavioral answers using situation-action-result and reflective evidence
        23.2|Technical explanation, code walk-through, debugging aloud, and clarification
        23.3|AI interview rehearsal, mentor mock interview, feedback, and second attempt
        23.4|Workplace writing, meetings, conflict, feedback, ownership, and escalation
        24.1|Final technical, aptitude, communication, and project-readiness assessments
        24.2|Gap analysis, targeted practice sprint, and verified improvement evidence
        24.3|Hiring simulation: application, take-home task, interview loop, and debrief
        24.4|90-day employment learning plan, alumni practice routine, and graduation review
        """;

    private sealed record TrackDefinition(
        int Priority,
        string Name,
        IReadOnlyList<string> Aliases,
        string Level,
        string BatchPrefix,
        string TargetJobRoles,
        string CourseDuration,
        string Outcome,
        int FirstModule,
        int LastModule);

    private sealed record ModuleDefinition(int Number, string Title);
}

internal sealed record CatalogTrackSeed(
    int Priority,
    string Name,
    IReadOnlyList<string> Aliases,
    string Level,
    string BatchPrefix,
    string TargetJobRoles,
    string CourseDuration,
    string Outcome,
    IReadOnlyList<CatalogModuleSeed> Modules,
    bool ReplaceModuleMappings);

internal sealed record CatalogModuleSeed(
    int Number,
    string Title,
    string Description,
    IReadOnlyList<CatalogLessonSeed> Lessons);

internal sealed record CatalogLessonSeed(
    int ModuleNumber,
    int Order,
    string Code,
    string Title,
    string EvidenceProduced);
