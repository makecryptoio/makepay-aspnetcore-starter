# Security Policy

## Supported Versions

The `main` branch receives security fixes until versioned releases begin.

## Reporting a Vulnerability

Email security reports to `info@makepay.io`.

Please include affected endpoint names, reproduction steps, expected impact, and any relevant request or response examples with secrets removed.

## Secret Handling

- Keep `MakePay__KeySecret` and `MakePay__WebhookSecret` server-side only.
- Do not expose MakePay partner credentials to browser JavaScript or mobile clients.
- Verify webhooks against the exact raw body before parsing JSON.
- Store production secrets in a managed secret store for your hosting platform.
