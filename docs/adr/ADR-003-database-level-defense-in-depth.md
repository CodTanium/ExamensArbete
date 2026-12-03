# ADR-003: Database-level defense in depth
**Status:** accepted (owner 2026-12-03: recommended options) · **Source:** architecture doc section 21.

## Decision
Evaluate and implement SQL Server Row-Level Security in addition to application-level tenant scoping.

## Why
Adds protection against accidental omission of tenant predicates.

## Trade-off
More complex connection/session-context configuration; must be tested with connection pooling and all data-access paths.

## How we check it
(a test or review step is added here when the decision is implemented)
