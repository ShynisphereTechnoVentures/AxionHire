# Local demo workspace

Run from the repository root: `dotnet run --project tools/AxiCore.DemoSetup -c Release -- --local-demo`.
The command only accepts loopback PostgreSQL connections. It creates dedicated demo accounts and a demo track, reuses existing published content, and can be rerun without duplicating demo records. It renews the explicit demo entitlement for 90 days. Existing account passwords are not reset.

Credentials are generated into `.local/demo-accounts.json`, which is git-ignored. Use the student email and password in all three products; select Student in AxiHire.

- AxiPlus: http://localhost:5099
- AxiForge: http://localhost:5242
- AxiHire: http://localhost:5268

The demo contains 25 modules, 97 lessons, three assignments, one five-question exam, three weekly timetable entries, five sessions with two sample attendance records, a welcome notification, a support ticket, and a private unverified AxiHire profile. The other catalog tracks with module outlines have not been populated with new lessons.

Sample attendance is not an achievement. No payment, certification, employer-sharing consent, or verified assessment result is fabricated. External payment, email, calendar and execution services still require their own configuration.
