# Student data parameters and digital profile specification

## Scope and cadence vocabulary

This document is the current product/data contract for student information from **AxiPlus**, **AxiForge**, **AxiHire/AxiPassport**, and shared **AxiCore identity**.

Cadence means when the underlying value is captured or recalculated:

- **Once / on change** — collected at registration/onboarding and changed only when the student or an authorized operator edits it.
- **Per event** — append or update whenever the activity happens (class, lesson, submission, assessment, application, verification, etc.).
- **Weekly rollup** — aggregate event data into a week for trends and interventions.
- **Monthly rollup** — aggregate weekly/event data for long-term trends and reporting.
- **Per module/track** — calculate at module/track assignment, completion, examination, or advancement.
- **On demand / sync** — calculate when the Passport is refreshed. The current analytics cache is reused for up to six hours; product-change events can trigger synchronization.
- **Per job** — calculate only against a particular employer-selected role and weights.

The weekly and monthly values below are display rollups. The source of truth remains the append-only event records wherever possible.

## 1. Student parameters, source, meaning, and cadence

### A. Shared identity and access

| Parameter | System/source | Meaning | Cadence |
|---|---|---|---|
| AxiCore user ID | AxiCore Identity | Permanent cross-product person key used to join Plus, Forge, and Hire | Once |
| Email / normalized email | AxiCore Identity; mirrored in Plus/Hire | Login and primary communication identity; currently also used as the fallback Plus-to-Passport match | Once / on change |
| Account status | AxiCore Identity | Active, disabled, locked, or other access state | On change |
| Product access | AxiCore Identity | Whether the person can access AxiPlus, AxiForge, and AxiHire | On change |
| Role/permissions | AxiCore Identity | Student/candidate access and permitted actions | On change |
| Created/updated/last-login timestamps | AxiCore Identity | Account provenance and recent access—not a capability or commitment score | Per event / on change |

### B. Personal, contact, education, and enrollment

| Parameters | System/source | Meaning | Cadence |
|---|---|---|---|
| Full/display name, profile photo, date of birth, gender, nationality, preferred language | AxiHire Passport; name/gender also in AxiPlus | Personal identity and presentation | Once / on change |
| Mobile number, email address, current address, permanent address | AxiHire Passport; basic contact also in AxiPlus | Contact details | Once / on change |
| Emergency-contact name, relationship, phone, email | AxiHire Passport | Safety/administrative contact; private and not employer-facing | Once / on change |
| Student ID number, college ID number | AxiHire Passport | Institutional identifiers | Once / on change |
| College name / college or university | AxiPlus registration and AxiHire Passport | Current institution | Once / term change |
| Highest qualification, current qualification, school, higher-secondary school, diploma, degree, branch/specialization | AxiHire Passport | Education history and current study | Once / on change |
| Admission year, expected graduation year, graduation year, CGPA/percentage, backlogs | AxiHire Passport | Academic standing and timeline | Term/semester or on change |
| Joined date | AxiPlus | Date the student entered the learning program | Once |
| Current track and track metadata | AxiPlus | Active curriculum/career path | Per track assignment/change |
| Batch, cohort, schedule/timetable | AxiPlus | Delivery group and planned learning activities | On allocation; timetable weekly/on change |
| Academic state/history | AxiPlus | State transitions and reason, actor, and time | Per state change |
| Reallocation history | AxiPlus | From/to batch and track, repeated module, reason, type, actor, time | Per reallocation |

### C. AxiPlus learning, delivery, and academic evidence

| Parameter | Meaning | Capture cadence | Display rollup |
|---|---|---|---|
| Track enrollment/advancement | Current path and movement between tracks | Per track event | Track-wise + timeline |
| Module assigned, unlocked, status, progress %, completed, completion time | Module access and completion state | Per lesson/progression event | Module/track; weekly trend |
| Exam-passed flag and exam-attempt count | Fast module progression summary | Per exam attempt | Module-wise |
| Lesson status, completed flag, created/reviewed time | Lesson engagement and mentor-reviewed completion | Per lesson/review | Weekly + module |
| Reviewed content-block IDs and last-block-reviewed time | Granular reviewed lesson evidence | Per block review | Lesson/module |
| Mentor remarks and reviewer | Human feedback with provenance | Per review | Latest + history |
| Class/session date, start/end time, lesson/batch | Scheduled teaching event and duration | Per session | Weekly/monthly |
| Attendance status: present, late, absent | Actual class participation | Per class | Weekly/monthly/track |
| Participation % | `(present + late) / total × 100` | Calculated | Weekly/monthly/track |
| Strict attendance % | `present / total × 100` | Calculated | Weekly/monthly/track |
| Passport weighted attendance % | Present = 1, late = 0.5, absent = 0 | On Passport sync | Current + monthly trend |
| Learning hours | Attended session duration plus completed-lesson proxy currently used by Passport | Per event; calculated on sync | Weekly/monthly/track |
| Assignment assigned/title/due date/published status | Required student work | Per assignment | Weekly/module |
| Submission link, notes, status, submitted time | Student delivery artifact and state | Per submission/resubmission | Weekly/module |
| Assignment feedback/review status | Mentor evaluation | Per review | Weekly/module |
| On-time, late, overdue, and missed assignment counts/rates | Delivery discipline | Calculated from due/submitted times | Weekly/monthly |
| Examination title, passing score, duration, maximum attempts | Assessment rules | Per module exam definition | Module-wise |
| Exam attempt number, score, correct answers, total questions, pass result, answers, start/submission time | Append-only module assessment evidence | Per attempt | Module/track + trend |
| Course/module enrolled and completed counts, completion rate | Academic progress summary | On sync | Current, monthly, track |
| Average assessment score | Mean of connected assessment-attempt scores in current Passport logic | On sync | Current + monthly/track |
| Performance review: reviewer, risk, strengths, improvement areas, note, review time | Human academic review | Recommended monthly and at intervention | History + current |
| Recovery plan: module, reason, actions, status, due/completed time | Corrective learning plan | Per intervention | Active plan + history |
| Support tickets, meetings, notifications | Student support and communication workflow | Per event | Current/open + history; not a capability score |
| Internship application, status, start/completion, supervisor/feedback, deliverables | Workplace-learning evidence | Per lifecycle event | Current + timeline |
| Certificate type/title/issuer/code/issue/expiry/evidence/revocation | Credential | Per certificate event | Credential list |

### D. AxiForge practice, assessment, and roadmap evidence

| Parameter | Meaning | Capture cadence | Display rollup |
|---|---|---|---|
| Problem ID/title/topic/difficulty/time limit | Context for a coding challenge | Per problem version | By topic/difficulty |
| Submission ID and submitted time | Immutable practice attempt | Per submission | Weekly/monthly timeline |
| Language/language ID | Language used for an attempt | Per submission | Language distribution |
| Source code | Submitted artifact; sensitive and shown only in evidence detail | Per submission | Do not expose by default |
| Status, output, error | Judge result and diagnostics | Per submission | Attempt history |
| Passed tests / total tests | Functional correctness evidence | Per submission | Test-case pass-rate trend |
| Runtime milliseconds and memory KB | Execution efficiency evidence | Per submission | Trend and accepted-attempt detail |
| Judge tokens/raw result | Technical audit data | Per submission | Internal only |
| Problems solved | Distinct problems with an accepted/passed submission | On sync | Weekly/monthly/current |
| Total submissions | All attempts, including failures | On sync | Weekly/monthly/current |
| Accuracy/acceptance rate | Accepted submissions / all submissions | On sync | Weekly/monthly/current |
| Problem completion rate | Distinct accepted problems / distinct attempted problems | Calculated | Weekly/monthly |
| Test-case pass rate | Sum passed tests / sum total tests | On sync | Weekly/monthly/current |
| Runtime efficiency | Accepted runtime compared with problem time limit | On sync | Current + trend |
| Code quality score | Current derived blend: 35% accuracy, 45% test pass, 20% runtime | On sync | Current; show formula/source |
| Refactoring score | Current proxy combining accuracy and submission volume | On sync | Current; label as inferred |
| Architecture score | Current proxy combining quality and topic variety | On sync | Current; label as inferred |
| Documentation score | Current proxy based on code-comment presence and quality | On sync | Current; label as inferred |
| Difficulty and language distribution | Solved count by difficulty; submissions by language | On sync | Current + monthly |
| Assessment template/title | Assessment context | Per assigned assessment | Assessment history |
| Assessment started/expires/submitted times, score, status, answers | Timed assessment evidence | Per attempt | Weekly/module/track |
| Roadmap/template, enrollment time, progress % | Practice roadmap participation | Per roadmap/progress event | Weekly/current |
| Roadmap step and completion time, linked coding submission | Evidence that a roadmap step was completed | Per step | Roadmap + timeline |
| Bookmark | Student-saved practice item | Per add/remove | Personal view only |

Failed attempts and resubmissions must remain visible in evidence history because improvement is itself a useful signal.

### E. AxiHire/AxiPassport declared professional profile

| Parameters | Meaning | Cadence |
|---|---|---|
| Headline, primary skill, skill summary | Candidate positioning summary | Once / on change |
| Current status, employment status, hired-at, current/previous companies, job title | Current professional status/history | On change; hiring event |
| Years of experience, employment type, industry, current salary, expected salary, notice period | Employment details and availability | On change; salary is private/restricted |
| Work location and work mode | Current work arrangement | On change |
| Desired job role, preferred technology stack/industry/location, work preference, relocation willingness, preferred company size, preferred joining date | Job preferences | On change; reconfirm monthly while searching |
| Programming languages, frameworks, databases, cloud platforms, tools | Self-declared technical inventory | On change; verify continuously with evidence |
| Certifications, previous projects | Declared credentials/work | Per addition/change |
| GitHub, portfolio, LinkedIn, Stack Overflow, Kaggle, Behance/Dribbble links | External professional presence | On change; validate periodically |
| Resume uploaded, portfolio available, mock interview completed, internship completed | Career-readiness facts | Per event/change |
| Verification status; personal/verified/dynamic status | Provenance and trust state | Per verification/sync |
| Last synced at | Freshness of the Passport | Every synchronization |

### F. Documents, verification, consent, and evidence provenance

| Parameter | Meaning | Cadence |
|---|---|---|
| Document type, filename, URL, upload time, verification status | Supporting document and state | Per upload/status change |
| Verification information name, status, source, verifier, time, method, notes | Audit trail for a verified claim | Per verification event |
| Government ID type/reference | Identity evidence reference; mask in UI | Once / replacement |
| Terms accepted, privacy consent, data-processing consent | Legal basis and platform agreement | Once per policy version / withdrawal |
| Education and employment verification consents | Permission to verify those records | On grant/withdrawal |
| Employer-profile-sharing consent | Permission to expose Passport to employers | On grant/withdrawal; check at every share |
| Communication/marketing/data-sharing preferences | Contact and sharing controls | On change |
| Evidence category and competency key | Classification of a capability observation | Per evidence item |
| Evidence title/detail/type/source product/evaluator | What was observed, where, and by whom | Per evidence item |
| Score and observation count | Result and sample size | Per evidence item |
| Duration, attempts, hints used | Assistance/effort context | Per evidence item |
| Integrity status | Not checked, verified, suspected issue, etc. | Per evidence/review |
| Artifact URL and metadata | Link and structured provenance | Per evidence item |
| Candidate consent, observed-at, valid-until | Sharing permission, age, and validity | Per evidence/change |

Only consented evidence may appear in an employer-facing Passport. Missing evidence is **Not measured**, never zero.

### G. Derived Passport analytics

All items in this section are calculated **on demand/synchronization**, stored as a versioned snapshot, and should also be rolled up monthly for trends. The current cache can be reused for six hours.

| Area | Parameters displayed | Meaning/source |
|---|---|---|
| Executive | Employability, placement readiness, skill confidence, industry readiness, learning maturity, professional maturity, leadership, commitment, trust, profile completion | Cross-product summary calculations; show calculation version/time |
| Academic | Courses/modules enrolled/completed, completion rate, attendance, learning hours, average assessment, GPA/percentage, module performance | AxiPlus events + Forge assessment + declared GPA |
| Coding | Problems solved, submissions, accuracy, test pass, runtime efficiency, quality, refactoring, architecture, documentation, distributions | AxiForge submissions and problem metadata |
| Behaviour | Commitment, discipline, consistency, professional behaviour, momentum, timeliness, effort, risk, evidence count/level/summary/action, collaboration, adaptability, problem solving, emotional intelligence | Derived from attendance, assignments, lessons, coding, assessments, and roadmaps; show evidence and avoid protected traits |
| Career | Resume, portfolio, LinkedIn, GitHub, interview, technical, soft skill, placement probability, suitable roles, skill gaps | Passport facts + Plus/Forge observed results |
| Trust | Verification totals, verified/requested items, documents, identity trust, evidence strength, verification table | Passport documents, consent, and verification records |
| Recruiter | Hiring recommendation, predicted job fit/learning ability, behaviour/leadership/reliability profile | Generated conclusion; clearly separate from facts |
| Skills | Skill name/level/confidence, verification source/date, projects using skill, mentor and AI ratings | Declared plus observed/verified evidence |
| Source coverage | Source, detail, availability, storage location/warning | Data freshness/completeness disclosure |
| Score breakdown | Area, weight, score, weighted points, source | Explanation of aggregate scores |
| Trends | Executive radar; academic, coding, behaviour, career, trust charts; coding progress | Snapshot and event rollups |
| Timeline | Module completions, accepted coding submissions, assessments, roadmaps, verifications | Cross-product chronological evidence |

### H. Talent Passport competencies and job-specific data

| Parameter | Meaning | Cadence |
|---|---|---|
| Technical capabilities, problem solving, communication, professional indicators, commitment/consistency, learning agility, workplace readiness | Competency-card groups | On sync; monthly trend |
| Card key/label, score, confidence %, confidence label, observation count, explanation, evidence list | Explainable competency result | On evidence change/sync |
| Projects and internships | Artifact-backed experience | Per addition/lifecycle event |
| Integrity summary: evidence, verified, proctored, suspected-issue counts, overall confidence | Strength and integrity of the evidence set | On sync |
| Strongest capabilities, training areas, interview questions, risks/uncertainties | Employer/candidate summary | On sync/per job |
| Job title and requirement weights | Employer-selected comparison context | Per job |
| Requirement competency, candidate score, confidence, weight, weighted contribution | Explainable role fit | Per job |
| Overall match %, label, strengths, training areas, questions, uncertainties | Role-specific recommendation, not a universal student rank | Per job/application |

Competency score is the observation-weighted mean of explicit scores. Evidence confidence uses source confidence, sample size, recency, and validity. Role match is the weighted mean across positive employer-selected competency weights.

## 2. Complete student digital profile display specification

### 2.1 Profile header

- Photo, display name, headline, student/candidate ID.
- Current track, batch, institution, qualification, expected graduation year.
- Primary skill, desired role, location/work-mode preference.
- Current student/employment status and open-to-work status.
- Verification badge, Passport completeness, last synchronized time, calculation version.
- Owner-visible edit controls and employer-sharing state.

### 2.2 Executive overview

- Employability, placement readiness, skill confidence, industry readiness, learning maturity, professional maturity, commitment, leadership, trust, and profile completion.
- For every score: label, value, trend, period, source products, last calculated time, confidence/evidence count, and “How calculated”.
- Data-source coverage and warnings for missing/stale systems.

### 2.3 Personal and contact information

- Date of birth, gender, nationality, language, mobile, email, current/permanent address.
- Emergency contact only for the student and authorized operations staff.
- Mask government ID and never expose it to ordinary recruiters.

### 2.4 Education and Axionora enrollment

- School/college/university, qualification, degree, specialization, admission/graduation years, CGPA/percentage, backlogs.
- Join date, current and previous tracks/batches, track advancement/reallocation history.
- Current timetable and upcoming learning events in the student view.

### 2.5 Learning progress

- Track progress and ordered module cards.
- Per module: status, lock/unlock, progress, assigned/completed dates, lesson completion, exam eligibility, attempts, best/latest score, pass state.
- Per lesson: status, reviewed blocks, completion/review time, reviewer, mentor remarks.
- Weekly and monthly completion, learning-hours, and assessment trends.
- Certificates with issuer, verification code, issue/expiry/revocation state, and evidence link.

### 2.6 Attendance and discipline

- Total sessions; present, late, absent counts.
- Participation %, strict attendance %, and Passport weighted attendance %, each with its formula.
- Weekly/monthly/track trends and attendance event detail.
- Assignment assigned/submitted/reviewed/missed counts, on-time rate, open/overdue work, links, feedback, and resubmission history.
- Clearly label discipline/timeliness as derived conclusions and link to underlying evidence.

### 2.7 Assessments and examinations

- Assessment/exam title, module/track, date, attempt number, score, pass mark, correct/total, pass/fail, duration, and status.
- Full attempt history; never keep only the best attempt.
- Improvement between attempts and score trend.
- Answers/explanations only where student/mentor permissions permit.

### 2.8 Coding and problem solving

- Problems attempted/solved, submissions, acceptance/accuracy, problem completion, test pass rate, runtime/memory indicators.
- Difficulty, topic, and language distributions.
- Weekly/monthly coding activity, accepted solutions, active days, and recent streak.
- Per-attempt evidence: problem, difficulty/topic, language, status, passed/total tests, runtime, memory, timestamp, error/output as appropriate.
- Quality/refactoring/architecture/documentation scores with “inferred” label, formula, confidence, and evidence—not as unquestionable facts.
- Source code and judge raw data only in restricted evidence/audit views.

### 2.9 Skills and competency Passport

- Technical capabilities, problem solving, communication, professional indicators, commitment/consistency, learning agility, and workplace readiness.
- Each competency card must show score or Not measured, confidence, observation count, explanation, last observed date, validity, and evidence drill-down.
- Skill inventory with level, confidence, verification source/date, project use, mentor rating, and AI rating.
- Projects/internships with role, duration, contribution/deliverables, artifact, evaluator, score, confidence, and integrity state.

### 2.10 Behaviour, engagement, and support

- Commitment, discipline, consistency, professional behaviour, momentum, timeliness, effort, risk, collaboration, adaptability, problem solving, emotional intelligence.
- Evidence count, level/summary, next best action, and evidence rows behind each conclusion.
- Active performance review and recovery plan, owner, actions, due date, status, and history.
- Student-visible support tickets, meeting requests, and relevant notifications.
- Do not use appearance, facial expression, accent, caste, religion, gender, disability, health data, unrelated social media, or login duration alone.

### 2.11 Career readiness and professional presence

- Resume/portfolio availability and scores, LinkedIn/GitHub presence, mock interview and internship completion.
- Technical/soft-skill score, suitable roles, gaps, and placement probability with explanation.
- Employment history/current status, experience, industry, notice period, joining date, location/mode and job preferences.
- External profiles and project/certification evidence.
- Salary fields only for the student and explicitly authorized recruiting workflows.

### 2.12 Opportunities and hiring journey

- Internship/placement/job applications with organization, role, application date, current stage/status, and complete status history.
- Interviews with schedule, type, interviewer, result/feedback where shareable.
- Offers, accepted/rejected/joined state, dates, and documents.
- For each job: overall role match, label, employer weights, each requirement’s score/confidence/contribution, strengths, training areas, uncertainties, and suggested questions.
- Recruiter shortlist/notes/access audit remain recruiter-private unless policy says otherwise.

### 2.13 Trust, evidence, and verification

- Overall trust and evidence-strength scores.
- Verified/requested/total verification counts and document count.
- Verification table: claim, status, source, method, verifier, date, and notes where permitted.
- Document list: type, name, uploaded date, verification state; secure access rather than public URLs.
- Evidence integrity summary and each item’s source, evaluator, observation count, assistance/hints, validity, artifact, and integrity state.

### 2.14 Consent, privacy, and sharing

- Terms/privacy/data-processing acceptance with policy version and timestamp.
- Education/employment verification and employer-sharing consents.
- Communication, marketing, and data-sharing preferences.
- Who can see each section, active sharing grants, expiry/revocation, and access history.
- Student controls to correct facts, challenge verification/integrity results, withdraw sharing consent, export data, and request deletion where policy permits.

### 2.15 Trends and timeline

- Default periods: current week, previous 4/12 weeks, month, track/module, and all time.
- Academic, attendance, assignment, coding, assessment, behaviour, career-readiness, and trust trends.
- Unified timeline of enrollment/track changes, module and lesson completion, classes, assignments, exams, coding submissions, roadmap steps, credentials, internships, applications, offers, and verifications.
- Every event shows timestamp, source product, evidence status, and link to detail.

## Display and governance rules

1. Keep **declared facts**, **platform-observed facts**, **human-verified evidence**, **calculated scores**, **AI recommendations**, and **employer-weighted job fit** visually separate.
2. Show **Not measured** for missing evidence; do not convert missing evidence to zero.
3. Every calculated score needs formula/version, period, freshness, source coverage, confidence/evidence count, and drill-down.
4. Retain event and attempt history; weekly/monthly/track values are rollups, not replacements.
5. Apply role-based visibility: student/mentor/operations/recruiter views must not expose the same fields by default.
6. Employer-facing data requires active candidate consent; sensitive identity, emergency-contact, raw source-code, salary, private notes, and audit fields are restricted.
7. Use the AxiCore user ID as the canonical cross-product key. Email matching is a fallback and should not be the long-term identity join.
8. Show data freshness independently for AxiCore, AxiPlus, AxiForge, and AxiHire.
9. Never present AI recommendations or role fit as deterministic hiring decisions.
10. Preserve provenance: source product, event time, evaluator, artifact, verification/integrity state, consent, and validity.

## Recommended aggregation schedule

| Schedule | Work performed |
|---|---|
| Immediate/per event | Persist classes, attendance, lessons, assignments, submissions, assessments, coding attempts, roadmap steps, applications, documents, consent, and verification changes; enqueue Passport signal-change event |
| On Passport open/sync | Recalculate when stale or explicitly refreshed; current implementation may reuse a snapshot for six hours |
| Weekly | Materialize student trend cards, active/missed work, intervention flags, attendance, completion, coding effort, and assessment progress |
| Monthly | Freeze explainable month snapshot for trend/reporting; reconfirm job preferences while actively seeking work; run mentor performance review where applicable |
| Per module | Calculate module completion, exam eligibility/history, competency evidence, and next-module unlock |
| Per track | Calculate track completion, outcomes, advancement/reallocation, skill coverage, and certificate eligibility |
| Per job/application | Calculate employer-weighted role fit and retain the weights/version used for that decision context |

## Current implementation caveats

- Passport analytics currently reads AxiPlus student data by normalized email when building the cross-product profile. AxiCore user ID should become the direct foreign key everywhere.
- Several behaviour and coding metrics are useful proxies, not independently validated psychometrics. They must be labeled as calculated/inferred and remain explainable.
- The existing academic Passport average uses AxiForge assessment attempts; AxiPlus module-examination attempts should also be fed into the consolidated assessment history.
- Weekly/monthly/track filters are a required display/data-mart capability; the current Passport DTO primarily exposes current aggregates plus limited charts/timeline.
- The current profile DTO contains private and recruiter-facing fields together. API projections/authorization must enforce field-level visibility before broad profile sharing.
