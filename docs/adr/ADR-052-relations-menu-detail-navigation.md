# ADR-052: Relations Menu and Per-Aggregate Detail Pages in the UI

## Context

The Blazor client initially put related data inline on the parent page (revisions and reviews rendered inside the document details page). As aggregates gain their own detail surface this does not scale: pages grow, deep-linking to a revision is impossible, and navigation between related aggregates is inconsistent. `ProjectDetails` had already introduced a right-side relations menu; the pattern needed to become a convention.

## Decision

Detail pages follow a two-zone layout (`project-details-layout` CSS): the aggregate's own fields on the left (`project-details-main`), and a `RelationsMenu` component on the right (`project-details-relations`) listing related aggregates. Each relation entry shows a label, icon, count and rows whose first column deep-links to the related aggregate's own detail page.

- Every aggregate that is addressable gets its own `/…​/{id}` detail page (e.g. `/revisions/{id}`), so related entities are always one link away and shareable.
- List grids place their action column (details/edit/delete) as the **first** column, so row actions stay visible regardless of column count or scrolling.
- Reusable shells (`DetailEditor`, `RelationsMenu`) keep pages consistent; page-specific composition stays in the page.

## Consequences

- Navigation between document → revision → employee → project is uniform and deep-linkable.
- Pages stay focused: `DocumentDetails` shows the document plus a revisions menu; the full review workflow lives on `RevisionDetails` where it belongs.
- New relations are added by declaring a `RelationDefinition`, not by growing the main page markup.
