# ADR-001: Modular monolith
**Status:** accepted (owner 2026-12-03: recommended options) · **Source:** architecture doc section 21.

## Decision
Build one deployable backend divided into modules.

## Why
Keeps development and deployment manageable while maintaining clear boundaries.

## Trade-off
Modules share a deployment lifecycle; boundaries must be enforced through code organization and architecture tests.

## How we check it
(a test or review step is added here when the decision is implemented)
