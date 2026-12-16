namespace Harv.Edc.Domain.Common;

/// <summary>
/// The kind of entity a review or approval workflow targets.
/// New subject types plug in via an <c>IReviewSubject</c> adapter (ADR-054).
/// </summary>
public enum SubjectType
{
    Revision
}
