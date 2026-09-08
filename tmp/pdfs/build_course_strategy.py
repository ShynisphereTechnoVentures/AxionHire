from pathlib import Path
from reportlab.lib import colors
from reportlab.lib.enums import TA_CENTER, TA_LEFT
from reportlab.lib.pagesizes import A4
from reportlab.lib.styles import getSampleStyleSheet, ParagraphStyle
from reportlab.lib.units import mm
from reportlab.platypus import (
    SimpleDocTemplate, Paragraph, Spacer, PageBreak, Table, TableStyle,
    KeepTogether, HRFlowable
)
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.pdfbase import pdfmetrics

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "output" / "pdf" / "axionora_full_stack_course_curriculum_and_teaching_strategy.pdf"
OUT.parent.mkdir(parents=True, exist_ok=True)

NAVY = colors.HexColor("#10243E")
BLUE = colors.HexColor("#176B87")
TEAL = colors.HexColor("#2AA198")
GOLD = colors.HexColor("#F2B84B")
INK = colors.HexColor("#243447")
MUTED = colors.HexColor("#60758A")
PALE = colors.HexColor("#EAF3F5")
LIGHT = colors.HexColor("#F6F8FA")
WHITE = colors.white
GREEN = colors.HexColor("#2E8B57")

font_regular = "Helvetica"
font_bold = "Helvetica-Bold"
for path, name in [
    (Path("C:/Windows/Fonts/aptos.ttf"), "Aptos"),
    (Path("C:/Windows/Fonts/aptosbd.ttf"), "Aptos-Bold"),
]:
    if path.exists():
        pdfmetrics.registerFont(TTFont(name, str(path)))
        if "Bold" in name:
            font_bold = name
        else:
            font_regular = name

styles = getSampleStyleSheet()
styles.add(ParagraphStyle(name="CoverTitle", fontName=font_bold, fontSize=28, leading=33, textColor=WHITE, alignment=TA_LEFT, spaceAfter=12))
styles.add(ParagraphStyle(name="CoverSub", fontName=font_regular, fontSize=13, leading=19, textColor=colors.HexColor("#DCEAF2"), spaceAfter=10))
styles.add(ParagraphStyle(name="H1x", fontName=font_bold, fontSize=20, leading=25, textColor=NAVY, spaceBefore=4, spaceAfter=10))
styles.add(ParagraphStyle(name="H2x", fontName=font_bold, fontSize=13.5, leading=18, textColor=BLUE, spaceBefore=9, spaceAfter=6))
styles.add(ParagraphStyle(name="H3x", fontName=font_bold, fontSize=10.5, leading=14, textColor=NAVY, spaceBefore=6, spaceAfter=3))
styles.add(ParagraphStyle(name="Bodyx", fontName=font_regular, fontSize=9.2, leading=13.2, textColor=INK, spaceAfter=6))
styles.add(ParagraphStyle(name="Smallx", fontName=font_regular, fontSize=7.6, leading=10.2, textColor=MUTED))
styles.add(ParagraphStyle(name="TableHead", fontName=font_bold, fontSize=7.7, leading=9.3, textColor=WHITE))
styles.add(ParagraphStyle(name="TableBody", fontName=font_regular, fontSize=7.4, leading=9.6, textColor=INK))
styles.add(ParagraphStyle(name="Callout", fontName=font_bold, fontSize=10.5, leading=15, textColor=NAVY, leftIndent=8, rightIndent=8, spaceBefore=5, spaceAfter=5))

tracks = [
    {
        "name": "Track 1 - Professional & Digital Foundations",
        "weeks": "Weeks 1-4",
        "purpose": "Build learning habits, computational thinking, tool confidence, communication, and evidence discipline before specialization.",
        "modules": [
            ("M1. Learning Launch & Developer Mindset", [
                "Program orientation, outcomes, baseline diagnostic, and personal goal plan",
                "How software teams work: roles, lifecycle, agile rituals, and professional conduct",
                "Computational thinking: decomposition, patterns, abstraction, and algorithms",
                "Learning system setup: study calendar, reflection log, portfolio, and evidence rules",
            ]),
            ("M2. Computer, Web & Command-Line Essentials", [
                "Files, folders, paths, permissions, processes, and safe workstation habits",
                "Internet and web fundamentals: client, server, HTTP, DNS, browser, and API",
                "Command-line navigation, file operations, environment variables, and troubleshooting",
                "Developer setup lab: editor, browser tools, terminal, extensions, and workspace hygiene",
            ]),
            ("M3. Programming Logic with JavaScript", [
                "Values, variables, data types, operators, input/output, and debugging",
                "Conditions, loops, truth tables, and tracing program flow",
                "Functions, parameters, return values, scope, and clean naming",
                "Arrays, objects, simple algorithms, and a console mini-project",
            ]),
            ("M4. Git, Collaboration & Communication", [
                "Git concepts: repository, commit, branch, merge, and history",
                "GitHub workflow: clone, push, pull request, issue, and code review etiquette",
                "Technical communication: questions, status updates, demos, and documentation",
                "Foundation checkpoint: team challenge, demo, retrospective, and growth plan",
            ]),
        ],
    },
    {
        "name": "Track 2 - Frontend Web Engineering",
        "weeks": "Weeks 5-10",
        "purpose": "Create accessible, responsive, interactive interfaces and connect them to real APIs using maintainable frontend practices.",
        "modules": [
            ("M5. Semantic HTML & Accessibility", [
                "Document structure, semantic elements, links, media, tables, and forms",
                "Form labels, validation, keyboard navigation, landmarks, and accessible names",
                "Metadata, SEO basics, performance-aware assets, and browser inspection",
                "Build: accessible multi-page personal profile and project showcase",
            ]),
            ("M6. CSS Foundations & Responsive Design", [
                "Cascade, specificity, box model, units, typography, color, and spacing",
                "Flexbox and Grid for common page and component layouts",
                "Responsive design, breakpoints, mobile-first styling, and fluid media",
                "Build: responsive product landing page from a design brief",
            ]),
            ("M7. JavaScript for the Browser", [
                "DOM selection, traversal, events, forms, and dynamic rendering",
                "Modern JavaScript: destructuring, spread, modules, array methods, and errors",
                "State in the browser, local storage, validation, and reusable UI functions",
                "Build: task or habit tracker with persistence and accessible interactions",
            ]),
            ("M8. APIs & Asynchronous Interfaces", [
                "JSON, REST conventions, request methods, status codes, and API documentation",
                "Promises, async/await, fetch, loading states, retries, and failure handling",
                "Authentication concepts, safe client storage, CORS, and basic security boundaries",
                "Build: data dashboard consuming a public or AxiCore training API",
            ]),
            ("M9. Component-Based Frontend", [
                "Component thinking, props/parameters, composition, and design-system basics",
                "Routing, forms, validation, state flow, and reusable service layers",
                "Testing UI behavior, browser debugging, performance, and accessibility audit",
                "Build: multi-page learner dashboard with reusable components",
            ]),
            ("M10. Frontend Quality & Showcase", [
                "Requirements to user stories, acceptance criteria, and task breakdown",
                "Code organization, linting, formatting, review checklist, and refactoring",
                "Deployment fundamentals, environment configuration, and release verification",
                "Frontend capstone review: live demo, code walk-through, and portfolio write-up",
            ]),
        ],
    },
    {
        "name": "Track 3 - Backend, Data & Cloud Engineering",
        "weeks": "Weeks 11-18",
        "purpose": "Design secure APIs, model relational data, implement business workflows, test services, and deploy production-shaped applications.",
        "modules": [
            ("M11. C# & Object-Oriented Programming", [
                "C# types, control flow, methods, collections, exceptions, and debugging",
                "Classes, interfaces, encapsulation, inheritance, composition, and SOLID thinking",
                "LINQ, asynchronous programming, nullable safety, and clean error handling",
                "Build: domain-driven console application with tests and documentation",
            ]),
            ("M12. ASP.NET Core Web APIs", [
                "HTTP API design, controllers/endpoints, DTOs, validation, and dependency injection",
                "Service layers, mapping, configuration, logging, and standardized errors",
                "OpenAPI, pagination, filtering, versioning, and idempotent workflows",
                "Build: course or practice-management API with documented endpoints",
            ]),
            ("M13. SQL & Relational Data Modeling", [
                "Tables, keys, relationships, constraints, normalization, and data integrity",
                "SELECT, JOIN, GROUP BY, subqueries, aggregates, and query reasoning",
                "Indexes, transactions, isolation concepts, query plans, and safe migrations",
                "Lab: design and query a learning-platform PostgreSQL database",
            ]),
            ("M14. EF Core & Persistence", [
                "DbContext, entities, mappings, relationships, and repository boundaries",
                "Migrations, seed data, tracking, transactions, concurrency, and performance",
                "Query projection, pagination, audit metadata, and soft-delete patterns",
                "Build: persistent API with integration tests and repeatable database setup",
            ]),
            ("M15. Identity, Security & Authorization", [
                "Authentication vs authorization, identity lifecycle, cookies, tokens, and sessions",
                "Role, policy, ownership, and tenant-aware authorization",
                "OWASP risks: injection, XSS, CSRF, broken access control, secrets, and logging",
                "Security lab: threat model, abuse tests, audit events, and remediation report",
            ]),
            ("M16. Architecture, Testing & Observability", [
                "Clean Architecture, domain boundaries, contracts, and dependency direction",
                "Unit, integration, contract, and end-to-end test strategy",
                "Structured logging, correlation IDs, health checks, metrics, and diagnostics",
                "Quality gate: automated tests, code review, performance check, and release decision",
            ]),
            ("M17. Containers, CI/CD & Cloud", [
                "Containers, images, Dockerfiles, Compose, networking, and persistent storage",
                "CI pipeline stages: restore, build, test, scan, package, and artifact handling",
                "Cloud concepts, managed PostgreSQL, app hosting, configuration, and secrets",
                "Deploy: full-stack application with smoke test, rollback plan, and runbook",
            ]),
            ("M18. Full-Stack Integration Sprint", [
                "Integration contract, frontend-backend coordination, and vertical slicing",
                "Real-time updates, background jobs, file storage, and notification patterns",
                "Defect triage, performance tuning, accessibility, and security regression",
                "Sprint review: stakeholder demo, technical retrospective, and evidence capture",
            ]),
        ],
    },
    {
        "name": "Track 4 - Career Readiness, Capstone & Placement",
        "weeks": "Weeks 19-24",
        "purpose": "Convert technical learning into credible project evidence, interview performance, professional communication, and verified job readiness.",
        "modules": [
            ("M19. DSA & Problem-Solving Practice", [
                "Complexity intuition, arrays, strings, hashing, and two-pointer patterns",
                "Stacks, queues, recursion, searching, sorting, and debugging strategies",
                "Trees, graphs, and dynamic-programming awareness at entry level",
                "Timed coding assessment, explanation review, and targeted remediation plan",
            ]),
            ("M20. System Design & Engineering Decisions", [
                "Requirements, constraints, quality attributes, and design tradeoffs",
                "API, data, caching, messaging, storage, and scaling fundamentals",
                "Security, reliability, observability, and failure-mode thinking",
                "Design review: present a small-system architecture and defend decisions",
            ]),
            ("M21. Capstone Discovery & Build", [
                "Problem discovery, user research, scope, success metrics, and proposal",
                "Architecture, backlog, delivery plan, risk register, and definition of done",
                "Two build iterations with mentor reviews, tests, deployment, and documentation",
                "Final capstone demo, technical defense, retrospective, and handover package",
            ]),
            ("M22. Resume, Portfolio & Professional Brand", [
                "Evidence-based resume, skills matrix, achievement statements, and tailoring",
                "GitHub and portfolio curation, case study writing, and project storytelling",
                "Professional networking, job search workflow, outreach, and application tracking",
                "Portfolio panel review and recruiter-safe AxiPassport verification",
            ]),
            ("M23. Interview & Workplace Communication", [
                "Behavioral answers using situation-action-result and reflective evidence",
                "Technical explanation, code walk-through, debugging aloud, and clarification",
                "AI interview rehearsal, mentor mock interview, feedback, and second attempt",
                "Workplace writing, meetings, conflict, feedback, ownership, and escalation",
            ]),
            ("M24. Readiness Validation & Transition", [
                "Final technical, aptitude, communication, and project-readiness assessments",
                "Gap analysis, targeted practice sprint, and verified improvement evidence",
                "Hiring simulation: application, take-home task, interview loop, and debrief",
                "90-day employment learning plan, alumni practice routine, and graduation review",
            ]),
        ],
    },
]

def P(text, style="Bodyx"):
    return Paragraph(text, styles[style])

def header_footer(canvas, doc):
    canvas.saveState()
    if doc.page > 1:
        canvas.setStrokeColor(colors.HexColor("#D8E2EA"))
        canvas.line(18*mm, 15*mm, 192*mm, 15*mm)
        canvas.setFont(font_regular, 7.5)
        canvas.setFillColor(MUTED)
        canvas.drawString(18*mm, 10*mm, "Axionora Full-Stack Career Program | Curriculum & Teaching Strategy")
        canvas.drawRightString(192*mm, 10*mm, f"Page {doc.page}")
    canvas.restoreState()

def section_title(n, title, subtitle=None):
    out = [P(f"{n}. {title}", "H1x"), HRFlowable(width="100%", thickness=2, color=TEAL, spaceAfter=8)]
    if subtitle:
        out.append(P(subtitle, "Bodyx"))
    return out

def module_block(module, index):
    name, lessons = module
    data = [[P("Lesson", "TableHead"), P("Lesson title and focus", "TableHead"), P("Evidence produced", "TableHead")]]
    evidence = ["Guided lab + reflection", "Practice submission", "Applied build artifact", "Checkpoint/demo + feedback"]
    for i, lesson in enumerate(lessons, 1):
        data.append([P(f"{index}.{i}", "TableBody"), P(lesson, "TableBody"), P(evidence[i-1], "TableBody")])
    table = Table(data, colWidths=[13*mm, 119*mm, 42*mm], repeatRows=1)
    table.setStyle(TableStyle([
        ("BACKGROUND", (0,0), (-1,0), BLUE), ("TEXTCOLOR", (0,0), (-1,0), WHITE),
        ("GRID", (0,0), (-1,-1), 0.35, colors.HexColor("#CAD7DF")),
        ("VALIGN", (0,0), (-1,-1), "TOP"), ("LEFTPADDING", (0,0), (-1,-1), 5),
        ("RIGHTPADDING", (0,0), (-1,-1), 5), ("TOPPADDING", (0,0), (-1,-1), 4),
        ("BOTTOMPADDING", (0,0), (-1,-1), 4),
        ("BACKGROUND", (0,1), (-1,-1), colors.white),
        ("ROWBACKGROUNDS", (0,1), (-1,-1), [colors.white, LIGHT]),
    ]))
    return KeepTogether([P(name, "H2x"), table, Spacer(1, 6)])

story = []

# Cover
cover = Table([[P("AXIONORA", "CoverSub")], [P("Full-Stack Career Program", "CoverTitle")],
               [P("Tracks, modules, lessons, curriculum development plan, and teaching strategy", "CoverSub")],
               [Spacer(1, 13*mm)],
               [P("A 24-week mentor-led pathway connecting AxiPlus learning, AxiForge practice and assessment, and AxiHire-ready evidence.", "CoverSub")],
               [Spacer(1, 50*mm)],
               [P("Version 1.0  |  August 2026", "CoverSub")]], colWidths=[174*mm])
cover.setStyle(TableStyle([("BACKGROUND", (0,0), (-1,-1), NAVY), ("BOX", (0,0), (-1,-1), 0, NAVY),
                           ("LEFTPADDING", (0,0), (-1,-1), 14*mm), ("RIGHTPADDING", (0,0), (-1,-1), 14*mm),
                           ("TOPPADDING", (0,0), (-1,-1), 8*mm), ("BOTTOMPADDING", (0,0), (-1,-1), 8*mm)]))
story += [Spacer(1, 8*mm), cover, PageBreak()]

story += section_title("1", "Executive Summary")
story.append(P("This plan defines a coherent, job-aligned learning journey for beginner and early-career learners. It contains <b>4 tracks, 24 modules, and 96 lessons</b>. The design starts with professional and digital foundations, moves through frontend and backend engineering, and finishes with capstone delivery and placement readiness."))
call = Table([[P("Design principle", "TableHead"), P("How it appears in the program", "TableHead")],
              [P("Teach", "TableBody"), P("Mentor-led explanation, modeling, worked examples, and guided practice in AxiPlus.", "TableBody")],
              [P("Train", "TableBody"), P("Deliberate coding practice, roadmaps, timed assessments, and retries in AxiForge.", "TableBody")],
              [P("Prove", "TableBody"), P("Reviewed assignments, deployed projects, interview evidence, and verified readiness signals for AxiPassport/AxiHire.", "TableBody")]], colWidths=[34*mm, 140*mm])
call.setStyle(TableStyle([("BACKGROUND",(0,0),(-1,0),NAVY),("GRID",(0,0),(-1,-1),0.4,colors.HexColor("#CCD8E0")),("VALIGN",(0,0),(-1,-1),"TOP"),("ROWBACKGROUNDS",(0,1),(-1,-1),[PALE,colors.white]),("LEFTPADDING",(0,0),(-1,-1),6),("RIGHTPADDING",(0,0),(-1,-1),6),("TOPPADDING",(0,0),(-1,-1),6),("BOTTOMPADDING",(0,0),(-1,-1),6)]))
story += [Spacer(1,4), call, P("Recommended operating model: three mentor touchpoints per week, daily short practice, one reviewed artifact each week, and a checkpoint at the end of every module. Learners who do not meet mastery receive a focused remediation loop before accumulating further gaps.", "Callout")]

story += section_title("2", "Program Outcomes & Graduate Profile")
outcomes = [
    "Build and deploy accessible, responsive web interfaces connected to APIs.",
    "Design, implement, secure, test, and document ASP.NET Core APIs backed by PostgreSQL.",
    "Use Git and team workflows to plan, review, integrate, and release software safely.",
    "Solve entry-level coding problems and explain reasoning, complexity, and tradeoffs.",
    "Diagnose defects using logs, tests, browser tools, and structured debugging methods.",
    "Present projects, write professional documentation, and respond constructively to feedback.",
    "Demonstrate job readiness through traceable assignments, assessments, interviews, and project evidence.",
]
for i, x in enumerate(outcomes, 1): story.append(P(f"<b>{i}.</b> {x}"))
story.append(P("Entry assumption: no professional coding experience is required. Learners need basic computer literacy and approximately 15-18 hours per week. A baseline diagnostic places experienced learners into acceleration or challenge activities without removing required evidence checks."))

story += [PageBreak()] + section_title("3", "Curriculum Architecture")
overview = [[P("Track", "TableHead"), P("Timing", "TableHead"), P("Modules", "TableHead"), P("Primary outcome", "TableHead")]]
for t in tracks:
    overview.append([P(t["name"], "TableBody"), P(t["weeks"], "TableBody"), P(str(len(t["modules"])), "TableBody"), P(t["purpose"], "TableBody")])
tbl = Table(overview, colWidths=[55*mm, 25*mm, 18*mm, 76*mm], repeatRows=1)
tbl.setStyle(TableStyle([("BACKGROUND",(0,0),(-1,0),NAVY),("GRID",(0,0),(-1,-1),0.35,colors.HexColor("#CBD6DE")),("VALIGN",(0,0),(-1,-1),"TOP"),("ROWBACKGROUNDS",(0,1),(-1,-1),[colors.white,LIGHT]),("LEFTPADDING",(0,0),(-1,-1),5),("RIGHTPADDING",(0,0),(-1,-1),5),("TOPPADDING",(0,0),(-1,-1),5),("BOTTOMPADDING",(0,0),(-1,-1),5)]))
story += [tbl, Spacer(1,8), P("Suggested weekly rhythm", "H2x")]
rhythm = [[P("Touchpoint", "TableHead"), P("Format", "TableHead"), P("Purpose", "TableHead")],
          [P("Class A", "TableBody"), P("90 min mentor-led", "TableBody"), P("Concept model, worked example, retrieval practice, guided lab", "TableBody")],
          [P("Class B", "TableBody"), P("90 min workshop", "TableBody"), P("Paired practice, debugging, code review, targeted coaching", "TableBody")],
          [P("Class C", "TableBody"), P("90 min studio", "TableBody"), P("Project integration, demo, feedback, planning", "TableBody")],
          [P("Daily", "TableBody"), P("30-45 min", "TableBody"), P("AxiForge roadmap practice, spaced retrieval, or coding problem", "TableBody")],
          [P("Weekly", "TableBody"), P("2-4 hr", "TableBody"), P("Reviewed assignment or project increment plus reflection", "TableBody")]]
rt = Table(rhythm, colWidths=[28*mm, 38*mm, 108*mm], repeatRows=1)
rt.setStyle(TableStyle([("BACKGROUND",(0,0),(-1,0),BLUE),("GRID",(0,0),(-1,-1),0.35,colors.HexColor("#CBD6DE")),("VALIGN",(0,0),(-1,-1),"TOP"),("LEFTPADDING",(0,0),(-1,-1),5),("RIGHTPADDING",(0,0),(-1,-1),5),("TOPPADDING",(0,0),(-1,-1),5),("BOTTOMPADDING",(0,0),(-1,-1),5)]))
story.append(rt)

module_index = 1
for ti, track in enumerate(tracks, 1):
    story += [PageBreak()] + section_title(str(3+ti), track["name"], f"{track['weeks']} | {track['purpose']}")
    for module in track["modules"]:
        story.append(module_block(module, module_index))
        module_index += 1

story += [PageBreak()] + section_title("8", "Assessment, Mastery & Evidence Strategy")
assessment = [[P("Layer", "TableHead"), P("Cadence", "TableHead"), P("Evidence", "TableHead"), P("Mastery decision", "TableHead")],
              [P("Diagnostic", "TableBody"), P("Start of track", "TableBody"), P("Knowledge check + practical task", "TableBody"), P("Placement and personalized practice; not graded", "TableBody")],
              [P("Formative", "TableBody"), P("Every lesson", "TableBody"), P("Retrieval quiz, observation, code trace, exit ticket", "TableBody"), P("Mentor adapts next lesson and support groups", "TableBody")],
              [P("Practice", "TableBody"), P("Daily/weekly", "TableBody"), P("AxiForge attempts, hints, retries, accepted solutions", "TableBody"), P("Improvement history is retained, not overwritten", "TableBody")],
              [P("Module checkpoint", "TableBody"), P("Every module", "TableBody"), P("Applied task, short test, explanation/demo", "TableBody"), P("70% overall and no critical criterion below 60%", "TableBody")],
              [P("Track gate", "TableBody"), P("End of track", "TableBody"), P("Project + assessment + mentor review", "TableBody"), P("Ready, ready with conditions, or remediation required", "TableBody")],
              [P("Final validation", "TableBody"), P("Weeks 23-24", "TableBody"), P("Capstone, technical test, AI and mentor interviews", "TableBody"), P("Verified readiness profile and 90-day plan", "TableBody")]]
at = Table(assessment, colWidths=[28*mm, 28*mm, 59*mm, 59*mm], repeatRows=1)
at.setStyle(TableStyle([("BACKGROUND",(0,0),(-1,0),NAVY),("GRID",(0,0),(-1,-1),0.35,colors.HexColor("#CBD6DE")),("VALIGN",(0,0),(-1,-1),"TOP"),("ROWBACKGROUNDS",(0,1),(-1,-1),[colors.white,LIGHT]),("LEFTPADDING",(0,0),(-1,-1),5),("RIGHTPADDING",(0,0),(-1,-1),5),("TOPPADDING",(0,0),(-1,-1),5),("BOTTOMPADDING",(0,0),(-1,-1),5)]))
story += [at, P("Recommended rubric dimensions", "H2x")]
story.append(P("Use four dimensions across technical work: <b>correctness</b>, <b>quality and maintainability</b>, <b>testing and reliability</b>, and <b>explanation and professional process</b>. For projects, add accessibility, security, deployment quality, and user value. Rubrics should show observable behaviors at four levels: emerging, developing, proficient, and exemplary."))
story.append(P("Remediation loop", "H2x"))
story.append(P("Detect the exact misconception or missing prerequisite; assign a short worked example and targeted practice set; require a fresh attempt; review the learner's explanation; then record both the first and improved result. After two unsuccessful retries, schedule a mentor intervention and reduce scope to the smallest blocked skill."))

story += [PageBreak()] + section_title("9", "Teaching Strategy")
principles = [
    ("Outcome-first teaching", "Start each lesson with the job task learners will be able to perform, the evidence they will produce, and the quality bar."),
    ("I do - We do - You do", "Model expert thinking, solve a similar task together, then require an independent transfer task with fading support."),
    ("Active practice every 10-15 minutes", "Alternate short explanations with tracing, prediction, coding, discussion, debugging, or explanation."),
    ("Retrieval and spacing", "Revisit key concepts after 1 day, 1 week, and 3-4 weeks through low-stakes questions and cumulative tasks."),
    ("Worked examples to deliberate practice", "Begin with annotated examples, compare good and flawed solutions, then practice the weakest subskill."),
    ("Feedback that causes action", "Give one strength, one priority gap, and one specific next action; require the learner to use the feedback in a retry."),
    ("Teach debugging explicitly", "Mentors verbalize hypothesis formation, evidence gathering, tool selection, and confirmation rather than simply fixing code."),
    ("Inclusive cohort practice", "Use predictable routines, accessible materials, multiple explanation modes, and challenge extensions without public ranking pressure."),
]
for name, desc in principles:
    story.append(KeepTogether([P(name, "H2x"), P(desc)]))
story.append(P("Standard 90-minute class design", "H2x"))
classplan = [[P("Minutes", "TableHead"), P("Learning event", "TableHead"), P("Mentor behavior", "TableHead")],
             [P("0-10", "TableBody"), P("Retrieval warm-up + goal", "TableBody"), P("Check prior learning; expose misconceptions without grading pressure", "TableBody")],
             [P("10-25", "TableBody"), P("Concept model", "TableBody"), P("Explain with one concrete example and think aloud", "TableBody")],
             [P("25-45", "TableBody"), P("Guided practice", "TableBody"), P("Question, prompt, and fade support; sample every learner", "TableBody")],
             [P("45-70", "TableBody"), P("Independent/pair challenge", "TableBody"), P("Coach from evidence; avoid taking over the keyboard", "TableBody")],
             [P("70-82", "TableBody"), P("Review and compare", "TableBody"), P("Discuss alternatives, defects, quality, and tradeoffs", "TableBody")],
             [P("82-90", "TableBody"), P("Exit ticket + next action", "TableBody"), P("Capture confidence, misconception, and assigned practice", "TableBody")]]
cp = Table(classplan, colWidths=[22*mm, 54*mm, 98*mm], repeatRows=1)
cp.setStyle(TableStyle([("BACKGROUND",(0,0),(-1,0),BLUE),("GRID",(0,0),(-1,-1),0.35,colors.HexColor("#CBD6DE")),("VALIGN",(0,0),(-1,-1),"TOP"),("ROWBACKGROUNDS",(0,1),(-1,-1),[colors.white,LIGHT]),("LEFTPADDING",(0,0),(-1,-1),5),("RIGHTPADDING",(0,0),(-1,-1),5),("TOPPADDING",(0,0),(-1,-1),5),("BOTTOMPADDING",(0,0),(-1,-1),5)]))
story.append(cp)

story += [PageBreak()] + section_title("10", "Course Development Strategy")
devphases = [[P("Phase", "TableHead"), P("Activities", "TableHead"), P("Exit criteria", "TableHead")],
             [P("1. Discover", "TableBody"), P("Validate learner personas, hiring roles, baseline skills, constraints, language needs, and target outcomes.", "TableBody"), P("Approved learner profile and role competency map", "TableBody")],
             [P("2. Map", "TableBody"), P("Convert competencies into track outcomes, module outcomes, prerequisite graph, assessments, and evidence.", "TableBody"), P("Curriculum map with no unassessed critical outcome", "TableBody")],
             [P("3. Prototype", "TableBody"), P("Build one representative module including lesson plans, labs, assignment, rubric, and mentor guide.", "TableBody"), P("Internal teach-through and technical validation pass", "TableBody")],
             [P("4. Produce", "TableBody"), P("Create learner notes, slides, demos, starter code, solution code, tests, quizzes, captions, and accessibility checks.", "TableBody"), P("Module package meets definition of ready", "TableBody")],
             [P("5. Pilot", "TableBody"), P("Run with a small cohort; observe time-on-task, misconceptions, completion, rubric reliability, and learner feedback.", "TableBody"), P("Pilot issues triaged; critical defects resolved", "TableBody")],
             [P("6. Launch", "TableBody"), P("Train mentors, publish content, configure AxiForge roadmaps/assessments, and monitor early delivery.", "TableBody"), P("Operational readiness and support ownership confirmed", "TableBody")],
             [P("7. Improve", "TableBody"), P("Review data each cohort, refresh tooling quarterly, and run employer/graduate review twice yearly.", "TableBody"), P("Versioned change log with outcome impact", "TableBody")]]
dt = Table(devphases, colWidths=[28*mm, 93*mm, 53*mm], repeatRows=1)
dt.setStyle(TableStyle([("BACKGROUND",(0,0),(-1,0),NAVY),("GRID",(0,0),(-1,-1),0.35,colors.HexColor("#CBD6DE")),("VALIGN",(0,0),(-1,-1),"TOP"),("ROWBACKGROUNDS",(0,1),(-1,-1),[colors.white,LIGHT]),("LEFTPADDING",(0,0),(-1,-1),5),("RIGHTPADDING",(0,0),(-1,-1),5),("TOPPADDING",(0,0),(-1,-1),5),("BOTTOMPADDING",(0,0),(-1,-1),5)]))
story += [dt, P("Definition of ready for every module", "H2x")]
ready = ["Measurable module and lesson outcomes mapped to graduate competencies.", "Prerequisites and diagnostic questions identified.", "Mentor guide includes timing, misconceptions, prompts, demo script, and fallback activity.", "Learner materials include accessible notes, lab instructions, starter assets, and extension tasks.", "Assessment, rubric, expected answer/solution, and retry path are validated.", "AxiForge roadmap items, tags, difficulty, evidence events, and analytics fields are configured.", "All code builds, tests pass, links work, examples are secure, and delivery time is pilot-checked."]
for x in ready: story.append(P(f"- {x}"))

story += [PageBreak()] + section_title("11", "Mentor Operations & Quality Assurance")
story.append(P("Mentor enablement", "H2x"))
story.append(P("Before teaching a module, mentors complete the learner task, compare solutions, rehearse the demo, review common misconceptions, and calibrate the rubric using two sample submissions. New mentors observe one class, co-teach one class, and then lead with observation feedback."))
ops = [[P("Cadence", "TableHead"), P("Review", "TableHead"), P("Owner", "TableHead"), P("Decision", "TableHead")],
       [P("After each class", "TableBody"), P("Exit tickets, attendance, blockers, pace", "TableBody"), P("Mentor", "TableBody"), P("Next-class adaptation and learner follow-up", "TableBody")],
       [P("Weekly", "TableBody"), P("Submission quality, practice attempts, at-risk learners", "TableBody"), P("Lead mentor", "TableBody"), P("Intervention, grouping, and practice changes", "TableBody")],
       [P("Per module", "TableBody"), P("Mastery distribution, rubric consistency, timing, defects", "TableBody"), P("Academic lead", "TableBody"), P("Content fix, mentor coaching, remediation pack", "TableBody")],
       [P("Per cohort", "TableBody"), P("Completion, score growth, capstone quality, interview readiness", "TableBody"), P("Program lead", "TableBody"), P("Curriculum version priorities", "TableBody")],
       [P("Twice yearly", "TableBody"), P("Tooling relevance, employer feedback, graduate outcomes", "TableBody"), P("Advisory panel", "TableBody"), P("Competency and portfolio standard refresh", "TableBody")]]
ot = Table(ops, colWidths=[28*mm, 68*mm, 34*mm, 44*mm], repeatRows=1)
ot.setStyle(TableStyle([("BACKGROUND",(0,0),(-1,0),BLUE),("GRID",(0,0),(-1,-1),0.35,colors.HexColor("#CBD6DE")),("VALIGN",(0,0),(-1,-1),"TOP"),("ROWBACKGROUNDS",(0,1),(-1,-1),[colors.white,LIGHT]),("LEFTPADDING",(0,0),(-1,-1),5),("RIGHTPADDING",(0,0),(-1,-1),5),("TOPPADDING",(0,0),(-1,-1),5),("BOTTOMPADDING",(0,0),(-1,-1),5)]))
story += [ot, P("Learner-risk triggers", "H2x")]
story.append(P("Trigger a mentor check-in when any of these occurs: two consecutive missed submissions; attendance/participation below 80%; two failed module retries; no AxiForge activity for seven days; sharp drop in assessment score; or learner-reported confidence below 2/5 twice. The intervention should identify the smallest blocked skill, agree on a short recovery plan, and set a follow-up date."))

story += [PageBreak()] + section_title("12", "Implementation Roadmap")
roadmap = [[P("Sprint", "TableHead"), P("Weeks", "TableHead"), P("Deliverable", "TableHead")],
           [P("Curriculum foundation", "TableBody"), P("1-2", "TableBody"), P("Graduate competency map, prerequisites, course calendar, assessment blueprint, content templates", "TableBody")],
           [P("Pilot package", "TableBody"), P("3-4", "TableBody"), P("Modules 1-2 fully authored; mentor teach-through; AxiPlus/AxiForge configuration", "TableBody")],
           [P("Foundation + frontend production", "TableBody"), P("5-8", "TableBody"), P("Modules 3-10, labs, rubrics, problem sets, projects, accessibility QA", "TableBody")],
           [P("Backend production", "TableBody"), P("9-13", "TableBody"), P("Modules 11-18, API/data/security labs, tests, deployment environments", "TableBody")],
           [P("Career + capstone production", "TableBody"), P("14-16", "TableBody"), P("Modules 19-24, capstone briefs, interviews, hiring simulation, portfolio review", "TableBody")],
           [P("End-to-end pilot", "TableBody"), P("17-18", "TableBody"), P("Representative learner test, mentor calibration, load/timing validation, critical fixes", "TableBody")],
           [P("Launch readiness", "TableBody"), P("19", "TableBody"), P("Content freeze, support playbook, dashboards, communications, go/no-go review", "TableBody")]]
im = Table(roadmap, colWidths=[40*mm, 22*mm, 112*mm], repeatRows=1)
im.setStyle(TableStyle([("BACKGROUND",(0,0),(-1,0),NAVY),("GRID",(0,0),(-1,-1),0.35,colors.HexColor("#CBD6DE")),("VALIGN",(0,0),(-1,-1),"TOP"),("ROWBACKGROUNDS",(0,1),(-1,-1),[colors.white,LIGHT]),("LEFTPADDING",(0,0),(-1,-1),5),("RIGHTPADDING",(0,0),(-1,-1),5),("TOPPADDING",(0,0),(-1,-1),5),("BOTTOMPADDING",(0,0),(-1,-1),5)]))
story += [im, P("Launch success measures", "H2x")]
metrics = [[P("Measure", "TableHead"), P("Initial target", "TableHead")],
           [P("Weekly active learners", "TableBody"), P(">= 85%", "TableBody")],
           [P("Weekly assignment submission", "TableBody"), P(">= 80% on time", "TableBody")],
           [P("Module mastery after one remediation", "TableBody"), P(">= 85% of active learners", "TableBody")],
           [P("Track completion", "TableBody"), P(">= 75% of starters", "TableBody")],
           [P("Capstone deployment and defense", "TableBody"), P(">= 80% of completers", "TableBody")],
           [P("Readiness score improvement", "TableBody"), P("Median +20 points from baseline", "TableBody")],
           [P("Mentor rubric agreement", "TableBody"), P(">= 80% within one level", "TableBody")]]
mt = Table(metrics, colWidths=[100*mm, 74*mm], repeatRows=1)
mt.setStyle(TableStyle([("BACKGROUND",(0,0),(-1,0),BLUE),("GRID",(0,0),(-1,-1),0.35,colors.HexColor("#CBD6DE")),("VALIGN",(0,0),(-1,-1),"TOP"),("ROWBACKGROUNDS",(0,1),(-1,-1),[colors.white,LIGHT]),("LEFTPADDING",(0,0),(-1,-1),5),("RIGHTPADDING",(0,0),(-1,-1),5),("TOPPADDING",(0,0),(-1,-1),5),("BOTTOMPADDING",(0,0),(-1,-1),5)]))
story.append(mt)

story += [PageBreak()] + section_title("13", "Platform Mapping & Governance")
mapping = [[P("Learning activity", "TableHead"), P("Primary platform", "TableHead"), P("Recorded evidence", "TableHead")],
           [P("Classes, attendance, lessons, assignments, mentor feedback", "TableBody"), P("AxiPlus", "TableBody"), P("Participation, completion, reviewed work, mentor observations", "TableBody")],
           [P("Coding problems, roadmaps, assessments, AI interviews", "TableBody"), P("AxiForge", "TableBody"), P("Attempts, accepted solutions, scores, weak topics, interview dimensions", "TableBody")],
           [P("Verified learner profile and progress history", "TableBody"), P("AxiPassport", "TableBody"), P("Traceable skill and readiness snapshots with confidence", "TableBody")],
           [P("Recruiter-safe sharing and hiring workflow", "TableBody"), P("AxiHire", "TableBody"), P("Consent-based verified summaries and hiring interactions", "TableBody")]]
mp = Table(mapping, colWidths=[66*mm, 36*mm, 72*mm], repeatRows=1)
mp.setStyle(TableStyle([("BACKGROUND",(0,0),(-1,0),NAVY),("GRID",(0,0),(-1,-1),0.35,colors.HexColor("#CBD6DE")),("VALIGN",(0,0),(-1,-1),"TOP"),("ROWBACKGROUNDS",(0,1),(-1,-1),[colors.white,LIGHT]),("LEFTPADDING",(0,0),(-1,-1),5),("RIGHTPADDING",(0,0),(-1,-1),5),("TOPPADDING",(0,0),(-1,-1),5),("BOTTOMPADDING",(0,0),(-1,-1),5)]))
story += [mp, P("Governance rules", "H2x")]
rules = ["Every lesson, problem, assessment, and rubric has an owner, version, status, and review date.", "Scores and readiness calculations remain explainable; facts, observed results, and calculated conclusions are displayed separately.", "Failed attempts and improvement history are retained as learning evidence.", "No AI score is high-stakes by itself; mentor review is required for contested or career-critical judgments.", "Learner data is minimized, access-controlled, auditable, and shared with recruiters only through explicit safe views.", "Changes to critical outcomes or assessment standards require academic and technical approval."]
for x in rules: story.append(P(f"- {x}"))
story.append(Spacer(1,8))
end = Table([[P("Recommended next action", "TableHead")], [P("Approve the graduate profile and 24-module structure, then prototype Modules 1 and 5 end-to-end. Use the pilot to validate learner level, lesson duration, mentor workload, and evidence capture before producing the full course.", "Callout")]], colWidths=[174*mm])
end.setStyle(TableStyle([("BACKGROUND",(0,0),(-1,0),TEAL),("BACKGROUND",(0,1),(-1,1),PALE),("BOX",(0,0),(-1,-1),0.8,TEAL),("LEFTPADDING",(0,0),(-1,-1),8),("RIGHTPADDING",(0,0),(-1,-1),8),("TOPPADDING",(0,0),(-1,-1),7),("BOTTOMPADDING",(0,0),(-1,-1),7)]))
story.append(end)

doc = SimpleDocTemplate(str(OUT), pagesize=A4, rightMargin=18*mm, leftMargin=18*mm, topMargin=17*mm, bottomMargin=20*mm,
                        title="Axionora Full-Stack Career Program - Curriculum and Teaching Strategy",
                        author="Axionora")
doc.build(story, onFirstPage=header_footer, onLaterPages=header_footer)
print(OUT)
