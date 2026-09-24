# Razorpay test checkout

The student navigation includes **Test payments** (`/student/test-checkout`). Prices are resolved from the API plan catalogue, never from browser input. Orders are tied to the authenticated AxiCore user. Callback verification checks HMAC-SHA256 using the stored order ID, then fetches the payment from Razorpay to verify order, amount, currency and captured status. A signed `payment.captured` webhook performs the same reconciliation when the browser closes. Duplicate callbacks do not extend access.

Set these server-side values using your secret manager or local .NET user secrets for AxiPlus.API. Never put secrets in source control or the browser:

- `Razorpay:Enabled`: `true`
- `Razorpay:KeyId`: your `rzp_test_…` key
- `Razorpay:KeySecret`: matching test secret
- `Razorpay:WebhookSecret`: a separate webhook signing secret

Environment-variable equivalents use double underscores (for example `Razorpay__KeySecret`). Configure a test-mode webhook in Razorpay for `payment.captured` pointing to `https://YOUR_API/api/payments/razorpay-test/webhook`. Enable automatic capture in the test dashboard. Use Razorpay's documented test payment methods.

Live keys are rejected even when Enabled is true. Without credentials, checkout returns 503. Test captures use the distinct `TestPaid` status (4), never `Paid`; billing dates and product entitlements remain unchanged. This deliberately does not implement live settlement or subscription activation. Status concurrency checking uses the existing status column and needs no database column change.

Provider documentation: https://razorpay.com/docs/payments/server-integration/dot-net/integration-steps/

Before considering the integration verified against Razorpay, configure test credentials and a reachable webhook, complete a successful test checkout, cancel/fail another, and replay the captured webhook. Automated tests use a fake provider and do not replace this credential-dependent check.
