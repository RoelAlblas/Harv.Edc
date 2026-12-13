# ADR-014: UTC Storage and Client-Local Date/Time Display

## Context

EDC timestamps must be consistent across storage, APIs, and clients. Users in different time zones need to see timestamps in a familiar local time and date format without changing the recorded instant.

## Decision

Persist all date-time timestamps in UTC. APIs serialize timestamps as ISO 8601 UTC values with a `Z` suffix. The frontend converts each timestamp to the client’s configured time zone and formats it using the client’s locale, such as the browser’s time-zone and locale settings. Time-zone conversion and culture-specific formatting are separate concerns: the time zone determines the displayed local time, while the locale determines its presentation.

Calendar dates that do not represent a time instant must use a date-only value and must not be converted as UTC timestamps.

## Consequences

- Stored timestamps and API values have a consistent, unambiguous UTC meaning.
- The same instant may appear as different local times or date formats for different clients.
- Daylight-saving transitions are handled by the client’s time-zone rules when displaying timestamps.
- Server-side code must not reinterpret client-local timestamps as UTC without an explicit offset or time-zone context.
- Date-only business values remain stable across time zones.

## Current implementation

A Blazor WebAssembly frontend now exists, but controlled-document and Revision timestamps and their client-local display are not yet implemented. This ADR defines the target behavior for those EDC features.
