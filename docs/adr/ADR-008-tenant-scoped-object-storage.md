# ADR-008: Tenant-scoped object storage
**Status:** accepted (owner 2026-12-03: recommended options) · **Source:** architecture doc section 21.

## Decision
Store file binaries in object storage and metadata in SQL Server.

## Why
Better suited to large files and scalable storage.

## Trade-off
Requires secure URL generation, authorization, lifecycle management, and deletion handling.

## How we check it
(a test or review step is added here when the decision is implemented)
