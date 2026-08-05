# AxiPassport Analytics Calculation

This document explains how AxiPassport builds the recruiter-facing passport, where each source field lives, and which results are calculated and stored in AxiHire.

## Data Ownership

| Area | Source of Truth | Used For | Stored In AxiHire? |
| --- | --- | --- | --- |
| Account, email, product access | `AxiCoreDb` | Identity, active products, entitlement evidence | No |
| Student, track, batch, attendance, modules, assignments | `AxiPlusDb` | Learning progress, academic reports, behaviour signals | No |
| Coding submissions, problems, assessments, roadmaps | `AxiForgeDb` | Technical skill evidence, coding analytics, assessment scores | No |
| AxiPassport profile, documents, verification items | `AxiHireDb` | Personal profile, verification trail, recruiter-safe evidence | Yes |
| Calculated passport analytics snapshot | `AxiHireDb` | Cached dashboard result and score history | Yes |

AxiPassport does not copy raw AxiPlus or AxiForge activity into AxiHire. It reads those databases, calculates the dashboard payload, and stores only the calculated snapshot in `AxiPassportAnalyticsSnapshots`.

## Calculated Snapshot

Each recalculation stores:

| Column | Purpose |
| --- | --- |
| `CandidatePassportSnapshotId` | Links to the AxiPassport profile |
| `AxiCoreUserId` | Links the calculation to the shared identity |
| `CalculationVersion` | Version of the formula set |
| `EmployabilityScore` | 0-1000 executive score |
| `PlacementReadinessPercent` | 0-100 readiness |
| `ProfileCompletionPercent` | 0-100 profile completion |
| `TrustScore` | 0-100 verification trust |
| `SnapshotJson` | Full calculated dashboard payload |
| `CalculatedAt` | Calculation timestamp |

## Executive Score

Employability score is a 0-1000 score:

| Component | Weight |
| --- | ---: |
| Placement readiness | 30% |
| Skill confidence | 20% |
| Industry readiness | 20% |
| Learning maturity | 10% |
| Professional maturity | 10% |
| Trust score | 10% |

Placement readiness is calculated from technical score, professional maturity, commitment, trust, and profile completion.

## Major Metrics

| Metric | Calculation |
| --- | --- |
| Profile completion | Completed required profile/evidence fields divided by total expected fields |
| Academic completion | Completed AxiPlus modules divided by assigned modules |
| Attendance | Present = 100%, Late = 50%, Absent = 0% |
| Learning hours | Attended live-class duration plus completed lesson count |
| Coding accuracy | Accepted submissions divided by all submissions |
| Test pass rate | Passed test cases divided by total test cases |
| Runtime efficiency | Accepted runtime compared against problem time limit |
| Code quality | Weighted blend of accuracy, test pass rate, and runtime efficiency |
| Commitment | Weighted evidence model using attendance, assignment completion, coding effort, roadmap ownership, and recent learning activity |
| Discipline | Weighted evidence model using attendance reliability, punctuality, deadline timeliness, and missed-assignment avoidance |
| Trust score | Identity trust and evidence strength average |
| Career probability | Technical score, soft skill score, completion, and coding accuracy |

## Behaviour And Commitment Algorithm

Current calculation version: `2026.07.20.1`.

AxiPassport calculates behaviour only from connected evidence. It does not mark a student down for sources that were never assigned or never connected. For example, if a student has no AxiPlus assignments yet, assignment completion is not included in the weighted average. If assignments are assigned, submitted, missed, or late, they become part of the score.

### Source Inputs

| Signal | Source | Fields Used |
| --- | --- | --- |
| Attendance reliability | `AxiPlusDb.Attendances` | `Status`, `CreatedAt` |
| Assignment follow-through | `AxiPlusDb.Assignments`, `AxiPlusDb.AssignmentSubmissions` | `DueAt`, `IsPublished`, `SubmittedAt`, `Status`, `Feedback` |
| Lesson consistency | `AxiPlusDb.StudentLessonProgresses` | `Status`, `IsCompleted`, `CreatedAt`, `ReviewedAt` |
| Coding effort | `AxiForgeDb.CodingSubmissions` | `SubmittedAt`, `Status`, `PassedTests`, `TotalTests`, `Language` |
| Assessment discipline | `AxiForgeDb.AssessmentAttempts` | `StartedAt`, `SubmittedAt`, `Score`, `Status` |
| Roadmap ownership | `AxiForgeDb.StudentRoadmaps` | `ProgressPercentage`, `EnrolledAt` |

### Commitment Score

Commitment is a 0-100 score. Only available factors are included.

| Factor | Weight | Meaning |
| --- | ---: | --- |
| Attendance commitment | 20% | Attendance percentage from AxiPlus |
| Assignment follow-through | 25% | Submitted assigned work divided by published assigned work |
| Coding effort | 20% | Submission volume, accepted problems, test pass rate, and active coding days |
| Roadmap ownership | 15% | Average AxiForge roadmap progress |
| Recent learning activity | 20% | Active days in last 30 days plus recency of latest activity |

Commitment levels:

| Score | Level |
| ---: | --- |
| 85-100 | Exceptional Commitment |
| 70-84 | Strong Commitment |
| 50-69 | Developing Commitment |
| 25-49 | At Risk Commitment |
| 0-24 | Insufficient Commitment Evidence |

### Behaviour Scores

| Score | Formula |
| --- | --- |
| Discipline | Attendance percentage, punctuality, on-time submissions, and missed-assignment avoidance |
| Learning consistency | Module completion, lesson completion, roadmap progress, recent activity, and activity streak |
| Professional behaviour | Discipline, assignment completion, reviewed submissions, assessment score, and recent activity |
| Engagement momentum | Active days in last 30 days plus recency of latest activity |
| Timeliness | On-time submitted assignments divided by submitted assignments |
| Effort | Coding submission volume, solved problems, test pass rate, and active coding days |
| Adaptability | Roadmap progress, language variety, assessment score, and recent activity |
| Problem solving | Code quality, test pass rate, solved problems, and assessment score |

### Risk Score

Risk is also 0-100, but higher means more risk.

| Factor | Weight |
| --- | ---: |
| Low commitment gap | 35% |
| Absence rate | 25% |
| Missed overdue assignment rate | 25% |
| Inactivity risk | 15% |

Risk levels:

| Risk Score | Level |
| ---: | --- |
| 0-25 | Low Risk |
| 26-50 | Moderate Risk |
| 51-75 | High Risk |
| 76-100 | Critical Risk |

### Behaviour Output

The API returns:

| Field | Meaning |
| --- | --- |
| `CommitmentScore` | Final 0-100 commitment score |
| `CommitmentLevel` | Human-readable commitment band |
| `DisciplineScore` | Attendance and deadline reliability |
| `LearningConsistency` | Completion, roadmap, and activity rhythm |
| `EngagementMomentum` | Recent activity strength |
| `TimelinessScore` | On-time assignment behaviour |
| `EffortScore` | Coding practice effort |
| `RiskScore` | 0-100 risk score where higher is worse |
| `RiskLevel` | Low, moderate, high, or critical risk |
| `BehaviourSummary` | Employer/student friendly summary |
| `NextBestAction` | Recommended next improvement action |
| `CommitmentSignals` | Weighted evidence rows used in commitment |
| `BehaviourSignals` | Evidence rows used in behaviour analysis |

## Verification Levels

| Status | Meaning |
| --- | --- |
| Self-Declared | Student entered the detail |
| Verification Requested | Student consented and verification is pending |
| Document Verified | Team verified uploaded documents |
| Institution Verified | College/institution confirmed |
| Employer Verified | Employer confirmed |
| Platform Generated | Produced from AxiPlus/AxiForge activity |

## Visible Dashboard Sections

The AxiHire UI now displays:

| Section | Main Data |
| --- | --- |
| Executive Dashboard | Employability, readiness, skill confidence, maturity, leadership, trust |
| Personal Profile | Contact, education, links, resume, portfolio |
| Academic Reports | Courses, modules, attendance, learning hours, average marks |
| Technical Skills | Skill confidence, source, last verified |
| Practical Experience | Projects, internship evidence, verification items |
| Coding Analytics | Problems solved, accuracy, test pass rate, runtime, quality |
| Behaviour Analytics | Commitment, discipline, consistency, adaptability, problem solving |
| Career Readiness | Resume, LinkedIn, GitHub, portfolio, interview, technical score |
| Trust Verification | Documents, verification table, evidence strength |
| Recruiter Dashboard | Hiring recommendation, job fit, learning ability, reliability |
| Analytics Dashboard | Score breakdown, source coverage, timeline, charts |

## Missing Evidence Handling

If a signal does not exist yet, AxiPassport does not invent it. The dashboard shows the section and marks the source as unavailable in Source Coverage. Examples:

| Signal | Current Handling |
| --- | --- |
| AI interview scoring | Uses mock-interview completion if available; detailed scoring awaits AI interview module |
| Video/body-language analytics | Marked unavailable until a video interview source exists |
| Employer feedback | Uses AxiHire verification items when present |
| Mentor rating | Uses available verification/assignment evidence; dedicated mentor scoring can be added later |
| Internship productivity | Uses internship completion and documents until internship task tracking exists |

## API Endpoints

| Endpoint | Purpose |
| --- | --- |
| `GET /api/passport/candidates/{candidateId}/analytics?refresh=false` | Returns calculated passport analytics for AxiHire candidate view |
| `GET /api/passport/users/{axiCoreUserId}/analytics?refresh=false` | Returns calculated passport analytics by shared identity |

Use `refresh=true` to force recalculation and save a new snapshot.
