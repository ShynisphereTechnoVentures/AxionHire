# Child Student — Three-Month Demonstration Profile

This dataset represents 12 completed learning weeks from 25 May through 16 August 2026.

## Learning history

- Month 1: Foundation track completed (orientation, programming basics, Git/GitHub, web fundamentals, aptitude and communication).
- Months 2–3: moved to the six-month Full-Stack Web Development track and completed its HTML/CSS/JavaScript module.
- 12 weekly lessons and 12 reviewed assignments provide the evidence timeline.
- 36 classes are recorded: 33 present, 2 late and 1 absent. Participation is `(present + late) / total × 100 = 97.2%`; strict present-only attendance is `33 / 36 × 100 = 91.7%`.

## Forge practice

- One verified coding problem is attached to every week.
- Weeks 2, 5, 8 and 11 record a failed first attempt followed by an accepted resubmission.
- This deliberately preserves improvement evidence rather than storing only perfect final results.
- Acceptance rate is `accepted submissions / all submissions × 100`; problem completion is `distinct problems with an accepted submission / distinct attempted problems × 100`.

## Passport calculation

The Passport analytics endpoint recalculates the student after the seed completes. Its scores use existing application services, combining AxiPlus learning/attendance/assignment evidence, AxiForge coding evidence, evidence confidence and profile completeness. The UI must display facts, observed results and calculated conclusions separately.

## Run

Copy `scripts/seed-child-three-month-history.sql` into the PostgreSQL container and execute it with `psql -U postgres -f ...`. The script is idempotent for this demonstration student.
