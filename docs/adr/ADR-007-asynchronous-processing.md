# ADR-007: Asynchronous processing
**Status:** accepted (owner 2026-12-03: recommended options) · **Source:** architecture doc section 21.

## Decision
Use background workers and introduce a message broker when justified.

## Why
Keeps long-running document, integration, and AI tasks out of request-response paths.

## Trade-off
Requires retries, idempotency, monitoring, and dead-letter handling.

## How we check it
(a test or review step is added here when the decision is implemented)
