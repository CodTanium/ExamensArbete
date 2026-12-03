# ADR-010: Modular growth instead of premature microservices
**Status:** accepted (owner 2026-12-03: recommended options) · **Source:** architecture doc section 21.

## Decision
Keep the initial system as a modular monolith and extract services only when justified.

## Why
Reduces distributed-systems complexity during the graduation project.

## Trade-off
Requires disciplined module boundaries and dependency management.

## How we check it
(a test or review step is added here when the decision is implemented)
