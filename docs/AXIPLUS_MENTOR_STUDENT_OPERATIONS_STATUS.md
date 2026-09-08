# AxiPlus Mentor and Student Operations Status

Date: August 19, 2026

## Status

The mentor and student operations slice described in `AxiPlus/ROADMAP.md` is implemented in the current codebase. The older roadmap status of `Partial` is historical and should not be used as the current implementation status.

## Completed workflows

| Workflow | Implementation evidence |
| --- | --- |
| Main/Assistant Mentor batch access | Assigned main and assistant mentor IDs are enforced by mentor services and batch queries. |
| Batch schedules and live classes | Mentor dashboard and portal services expose assigned batches and scheduled sessions. |
| Assignment ownership | Assignments store creator, assigned mentor, and source role. |
| Assignment publishing and review | Mentor portal API, service, and dashboard support creation and submission review. |
| Attendance marking | Assigned mentors can record student attendance. |
| Attendance disputes | Students submit discrepancies; mentors review them; admin can audit the queue. |
| Student follow-up | Mentors create meeting requests; students accept, reject, or reschedule; mentors record called/completed follow-up. |
| Student review summary | Mentor reports include attendance, assignments, projects, module progress, examination placeholders, and risk indicators. |
| Support operations | Student tickets and mentor responses are available, with administrative visibility. |
| Mentor profile | Mentor profile information is displayed in the mentor portal. |
| Salary slips | Admin can add salary-slip records and mentors can view their salary-slip list. |
| Student notifications | Meeting and operational actions create student-visible notifications where applicable. |

## Main Mentor and Assistant Mentor boundary

Both roles operate only on batches to which they are assigned. Assignment records retain the originating role so Main Mentor oversight and later audit do not depend on UI text or inferred ownership.

Future permission refinements may add a formal approval stage for work delegated from a Main Mentor to an Assistant Mentor, but this is an enhancement rather than a missing daily-operations workflow.

## Next implementation slice

The first confirmed functional gap is the examination/progression engine:

- Replace `StudentModule.ExamPassed` and `ExamAttempts` as boolean/counter placeholders with persisted attempts and results.
- Use database-authored questions rather than hardcoded question seeds.
- Calculate module eligibility from completion, attendance, assignments/projects, and assessment result.
- Unlock the next module only after the configured rules pass.
- Preserve attempt history for AxiPassport evidence.

## Verification

The solution must continue to pass:

```powershell
dotnet build .\AxiCore.sln --no-restore
```
