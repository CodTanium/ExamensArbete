# ADR-002: Shared database and schema with TenantId
**Status:** accepted (owner 2026-12-03: recommended options) · **Source:** architecture doc section 21.

## Decision
Start with shared SQL Server tables and TenantId on tenant-owned records.

## Why
Cost-effective and operationally simple for the initial product.

## Trade-off
Requires rigorous tenant isolation controls and tests.

## How we check it
(a test or review step is added here when the decision is implemented)
