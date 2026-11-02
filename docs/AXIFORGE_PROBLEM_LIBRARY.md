# Foundation v1: authoring and 50 original problems

The library in `content/axiforge/foundation-v1` contains 50 original statements covering arrays,
strings, hashing, prefix sums, two pointers, binary search, sliding windows, stacks, sorting,
intervals, greedy algorithms, dynamic programming and graphs. No platform statements or test
datasets were copied. These are original teaching presentations of standard algorithms.

Each problem includes explicit input/output rules, constraints, two examples, a solution
explanation with complexity, C# and Python starter code, trusted reference solutions in both languages, and
at least two sample plus three hidden cases. Input/output uses compact JSON consistently;
students must print quoted strings and lowercase JSON booleans/null where appropriate.
C# is the default language in practice. C# references and starters use `System.Text.Json`
and are validated locally on .NET 9. The chosen Judge0 C# runtime must support these APIs;
older Mono-only configurations are not sufficient. Provider runtime verification is pending.

## Validation and import

From the repository root:

```powershell
python scripts/build-forge-library.py
python scripts/validate-forge-library.py
dotnet run --project tools/AxiForge.CSharpValidation -c Release
dotnet run --project tools/AxiForge.LibraryImport -c Release -- --local
```

The Python validator executes only repository-owned reference code, in separate Python processes,
against independently written expected answers, with a five-second timeout per case. Never
use it to run student submissions. `validation.json` records the manifest and reference hashes,
case counts, and that Judge0 validation is still pending. The importer checks the manifest hash
and all publication rules before writing. It accepts only loopback PostgreSQL, uses one database
save, skips existing slugs, and does not rewrite content or student submission history.
The application does not import this pack automatically at startup. Rebuild the .NET projects
after regenerating content because the manifest and report are embedded resources.

The C# validator compiles all 50 reference solutions and checks 255 fixtures using .NET 9,
then adds C# results and source hashes to the same report. Both validators must pass before import.
To add C# to the previously imported Python library, run:

```powershell
dotnet run --project tools/AxiForge.LibraryImport -c Release -- --local --add-csharp
```

This adds only missing C# starters to unchanged library statements/tests. Existing C# code,
customized problem content, and submission history are preserved. Repeating it is safe.

This is local correctness validation, not a Judge0 integration or sandbox validation. The
current reference fixture set has 255 cases. Broader randomized testing and live judge runs
should be added as the bank evolves. No student results are fabricated by the import.

## Authoring

Use AxiPlus `/admin/axiforge` with an Admin or SuperAdmin account. The editor supports statement
preview, formats, limits, language starters, multiline test cases, case removal, sample/hidden
counts, draft saving, submission for approval, approval and archive.

Save checks slug uniqueness, valid difficulty, bounded limits, starter JSON, unique positive
test order and inconsistent answers for identical input. Publish and approval additionally
require all statement fields, explanation, starter code, at least one sample and one hidden
case. The approval endpoint independently checks these requirements, including older drafts.
Invalid content receives HTTP 400 validation details; duplicate slugs receive 409; updates to
missing IDs receive 404. Drafts can remain incomplete. Existing generic bundle imports stop
on invalid problems; earlier successfully imported items in that bundle can remain saved.

Publishing indicates editorial readiness, not proof of execution in every language. Configure
Judge0 and run reference submissions through the actual queue before production release.
