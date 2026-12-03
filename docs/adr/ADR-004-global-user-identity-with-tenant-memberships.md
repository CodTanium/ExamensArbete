# ADR-004: Global user identity with tenant memberships
**Status:** accepted (owner 2026-12-03: recommended options) · **Source:** architecture doc section 21.

## Decision
A user has one global account and can belong to multiple tenants.

## Why
Matches real SaaS usage and avoids duplicate accounts.

## Trade-off
Authorization must always evaluate the active tenant membership and role.

## How we check it
(a test or review step is added here when the decision is implemented)
