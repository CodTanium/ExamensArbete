# ADR-006: External billing provider
**Status:** accepted (owner 2026-12-03: recommended options) · **Source:** architecture doc section 21.

## Decision
Use a provider such as Stripe in test mode for checkout and recurring billing.

## Why
Avoids implementing payment processing and sensitive card handling.

## Trade-off
Provider webhooks, reconciliation, and provider outages must be handled.

## How we check it
(a test or review step is added here when the decision is implemented)
