# ADR-009: Tenant-aware AI retrieval
**Status:** accepted (owner 2026-12-03: recommended options) · **Source:** architecture doc section 21.

## Decision
Retrieval is filtered by tenant and user permissions before context is sent to the model.

## Why
Prevents the AI feature from becoming a cross-tenant data disclosure path.

## Trade-off
More complex retrieval metadata and authorization logic; requires dedicated security tests.

## How we check it
(a test or review step is added here when the decision is implemented)
