# Google interview calendar

Recruiters can sync a saved interview from the existing hiring workflow using **Sync to Google Calendar**. This is one-way synchronization to a dedicated organization calendar; it is not personal-account OAuth or two-way synchronization. Changes in Google do not alter AxiHire. After rescheduling or cancellation, use Sync again.

Enable the Google Calendar API in a Google Cloud project. Create a service account and grant its email write access only to each organization's dedicated interview calendar. Configure these secrets/settings in AxiHire.API:

- `GoogleCalendar:Enabled`: `true`
- `GoogleCalendar:ServiceAccountEmail`: service account email
- `GoogleCalendar:PrivateKey`: service account PEM private key, held in a secret manager
- `GoogleCalendar:Organizations:<organization-guid>`: the corresponding calendar ID

Do not commit service account keys. The calendar ID is chosen from server configuration; the employer cannot choose another organization's calendar. The API checks employer ownership and current candidate consent before creating/updating an event. Cancellation may remove an owned event after consent was withdrawn. Events use a deterministic interview ID, preventing duplicate events on retries. Events contain the job title, time and location but no candidate email, scores or feedback. No attendees or invitation emails are added.

No real calendar has been connected or modified as part of development. Configure a test organization calendar to verify creation, repeat sync, rescheduling and cancellation before release.

References: [Google events API](https://developers.google.com/workspace/calendar/api/v3/reference/events/insert) and [service account authorization](https://developers.google.com/identity/protocols/oauth2/service-account).
