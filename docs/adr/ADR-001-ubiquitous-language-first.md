# ADR-001: Ubiquitous Language First

## Context

The EDC domain uses concepts such as Controlled Document, Revision, Review, Approval, and Release. Inconsistent terminology across stakeholder conversations, documentation, APIs, and code would make business rules difficult to understand and maintain.

The [domain glossary](../domain-glossary.md) defines the core terms and revision statuses.

## Decision

The documented EDC glossary is the authoritative Ubiquitous Language. Use its domain terms consistently in requirements, discussions, APIs, events, and code. Agree on a term and update the glossary before introducing a new domain concept in the model. Keep the defined English terms and status names stable across all project artifacts.

## Consequences

- Domain terminology can be traced consistently from business rules to implementation.
- Glossary changes are part of domain-model changes and should be reviewed with domain stakeholders.
- Technical synonyms or translations must not create competing names for the same concept.

## Current implementation

The glossary exists, and the Domain project contains `Project` as well as user and authorization models. Controlled Document and Revision concepts remain documented but are not yet implemented in C#. This decision guides further domain-model development.
