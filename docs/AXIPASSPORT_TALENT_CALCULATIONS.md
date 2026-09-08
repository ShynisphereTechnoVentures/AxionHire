# AxiPassport Talent Passport calculations

## Purpose

The Talent Passport supplements the short candidate profile with evidence-backed capability cards. It does not rank a person as generally “better.” Role fit is calculated only against an employer-selected job and employer-controlled weights.

## Evidence model

Each evidence record stores its competency, source product, score (when applicable), observation count, date, validity, evaluator, artifact link, integrity status, assistance metadata, and candidate consent. Supported confidence sources are:

| Source label | Base confidence |
| --- | ---: |
| Self-declared | 30 |
| Platform-observed | 60 |
| Mentor-verified | 75 |
| Employer-verified | 85 |
| Proctored | 92 |
| Externally certified | 96 |

Only consented records are included in the employer-facing Passport. Missing evidence produces `Not measured` and a null score; it is never converted into a zero capability score.

## Competency score

For explicit records with a score:

`competency score = weighted average(record score, weight = max(1, observation count))`

Existing AxiPlus/AxiForge analytics can supply derived evidence for competencies already observed by the platform. Explicit evidence takes priority when present, so the logic stays reusable and avoids copying analytics calculations.

## Evidence confidence

For each record:

`record confidence = base source confidence × sample factor × recency factor`

- `sample factor = min(1, 0.5 + log10(observations + 1) / 2)`
- `recency factor = 1.0` when current and observed within one year
- `recency factor = 0.85` when current but older than one year
- `recency factor = 0.60` when its validity has expired

The competency confidence is the observation-weighted average of its record confidence. Confidence describes strength of evidence, not candidate ability.

## Employer-controlled job fit

For positive employer weights:

`role match = Σ(candidate competency score × competency weight) / Σ(weights)`

A missing competency contributes no points and is also returned as an uncertainty. The response includes each requirement, candidate score, confidence, weight, weighted contribution, strengths, training areas, uncertainties, and suggested interview prompts. Default weights are used only when the employer supplies none.

Labels: 85–100 Excellent Match, 75–84 Strong Match, 60–74 Moderate Match, below 60 Limited Evidence/Match.

## Behaviour and fairness boundaries

Professional indicators use observable workplace evidence such as attendance, completion, timeliness, feedback response, verified authorship, and delivery. They must not use facial expressions, appearance, accent, caste, religion, gender, disability, health information, or unrelated social-media activity. Login duration alone is not treated as commitment.

The UI and API keep facts, observed/test results, evaluator evidence, generated recommendations, and employer-weighted role fit separate. Candidates should be able to inspect evidence, correct factual errors, withdraw appropriate sharing consent, and understand these calculations.

## API summary

- `POST /api/passport/candidates/{candidateId}/evidence`
- `DELETE /api/passport/candidates/{candidateId}/evidence/{evidenceId}`
- `POST /api/jobs/{jobId}/fit`
- `POST /api/jobs/{jobId}/compare`

The background synchronization event is queued after evidence changes so analytics and recommendations are refreshed without adding another deployment service.
