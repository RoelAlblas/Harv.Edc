# ADR-020: C# File and Type Naming

## Context

Vertical slices introduce multiple small types per feature. Keeping source file names aligned with their primary types makes navigation and code review more predictable.

## Decision

Name each C# source file after its primary declared class, record, interface, enum, or struct. Prefer one primary type per file. When a file currently contains multiple public types, split them into separately named files rather than choosing an arbitrary collective file name.

## Consequences

- Types are easier to locate by name in the repository and IDE.
- File renames may accompany type refactoring and should not change behavior.
- Small related types may reside in separate files; feature-folder organization keeps them grouped.

## Current implementation

Project application inputs and handlers are in individually named files, and `AuthToken` is separated from `IAuthenticator`. Existing files should follow this convention as they are touched.
