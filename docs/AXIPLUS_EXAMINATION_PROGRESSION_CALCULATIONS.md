# AxiPlus examination and progression calculations

## Examination score

Questions are stored in `ModuleExaminationQuestions`; normal product execution does not use hardcoded question arrays.

`score = round(earned question marks / total available marks × 100)`

A question earns its configured marks only when the submitted answer matches the stored correct answer after trimming and case-insensitive comparison. The attempt passes when `score >= PassingScore`.

## Eligibility

A student may submit a published module examination when:

- the module is assigned and unlocked;
- lesson progress is 100 percent; and
- previous attempts are below `MaximumAttempts`.

Failed and successful attempts are append-only. `StudentModule.ExamAttempts` and `ExamPassed` remain summary fields for fast dashboards; `ModuleExaminationAttempts` is the evidence history.

## Progression

The next ordered track module unlocks when the previous module is complete and either:

- no published examination exists for the previous module; or
- the student has passed its published examination.

This preserves existing courses that have no exam while making a published exam an explicit progression gate.

## Talent Passport evidence

Attempt number, score, question count, pass result, and timestamps are retained so the synchronization layer can publish assessment evidence without inventing results or overwriting retake history.
