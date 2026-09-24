# AxiHire account access

Recruiters use **Create recruiter account** on the login page (`/register/recruiter`). Registration creates an Employer credential and a new, unverified organization together in the AxiHire database. The server chooses the role and organization ID; applicants cannot assign themselves Admin, attach themselves to another organization, or mark their organization verified. Subsequent login uses their email and password. Existing recruiter credentials continue to work. Joining an existing organization is not part of self-registration.

AxiPlus and AxiForge students select **Student** on AxiHire's login page and use their existing email and password. Authentication reads the shared AxiCore user and BCrypt password, requires an active Student account and an AxiPlus/AxiForge enrollment record, and resolves the candidate passport by AxiCore user ID. A paid learning subscription does not need to remain active for job seeking. Temporary passwords must first be reset. No AxiHire password copy or new AxiCore identity is created; existing passport data and sharing consent are preserved.

Legacy AxiHire-only student passwords are no longer accepted by Student login. An existing AxiCore student must use the current shared password. The student password-change API also updates AxiCore, so the new password works across products. Recruiter password changes remain local to AxiHire.

No account for a real person has been created by this implementation. Recruiters can register themselves through the new form. These authentication changes require no database migration.
