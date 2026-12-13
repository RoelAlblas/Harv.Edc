# ADR-005: Files Stored Outside Database

## Context

Revisions may contain large binary files, while the EDC system must retain metadata, revision history, and references to exact released content. The [bounded-context overview](../bounded-contexts.md) models a `FileReference` on a Revision but does not select a storage provider.

## Decision

Store document binaries in dedicated file or object storage, separate from the relational database. Store the file reference and business metadata in the database; a Revision must reference the exact stored file version that belongs to it. Do not store file contents as database blobs. The storage provider and its operational configuration are outside the scope of this decision.

## Consequences

- Database backups and file-storage backups must be coordinated so that references continue to resolve.
- File references must remain stable and access-controlled; released content must not be silently overwritten.
- Upload, retention, integrity checking, recovery, and orphan cleanup need explicit policies.
- Database records must not expose provider-specific storage details to the domain model.

## Current implementation

The EDC documents define `FileReference`, but the current C# projects contain no EDC file-storage adapter or file reference model. This is a target decision; no storage provider is currently implemented or selected.
