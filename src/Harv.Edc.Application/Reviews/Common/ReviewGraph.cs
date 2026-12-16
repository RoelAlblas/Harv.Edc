using Harv.Edc.Application.Abstractions;
using Harv.Edc.Domain.Common;
using Harv.Edc.Domain.Documents;
using Harv.Edc.Domain.Reviews;

namespace Harv.Edc.Application.Reviews;

internal static class ReviewGraph
{
    public static async Task<(ControlledDocument Document, Revision Revision)?> LoadRevisionAsync(
        IRepository<ControlledDocument> documents,
        Guid documentId,
        Guid revisionId,
        CancellationToken cancellationToken)
    {
        var document = await documents.GetByIdAsync(documentId, cancellationToken);
        var revision = document?.Revisions.FirstOrDefault(candidate => candidate.Id == revisionId);
        return document is null || revision is null ? null : (document, revision);
    }

    public static async Task<(ControlledDocument Document, Revision Revision, Review Review)?> LoadAsync(
        IRepository<ControlledDocument> documents,
        IRepository<Review> reviews,
        Guid documentId,
        Guid revisionId,
        Guid reviewId,
        CancellationToken cancellationToken)
    {
        if (await LoadRevisionAsync(documents, documentId, revisionId, cancellationToken) is not { } graph)
            return null;

        var review = await reviews.GetByIdAsync(reviewId, cancellationToken);
        return review is null || review.SubjectType != SubjectType.Revision || review.SubjectId != revisionId
            ? null
            : (graph.Document, graph.Revision, review);
    }
}
