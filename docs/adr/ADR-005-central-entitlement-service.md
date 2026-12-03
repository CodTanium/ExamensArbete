# ADR-005: Central entitlement service
**Status:** accepted (owner 2026-12-03: recommended options) · **Source:** architecture doc section 21.

## Decision
Feature access and usage limits are evaluated centrally.

## Why
Avoids scattering plan checks throughout controllers and UI components.

## Trade-off
Requires clear caching and subscription-state consistency rules.

## How we check it
(a test or review step is added here when the decision is implemented)
