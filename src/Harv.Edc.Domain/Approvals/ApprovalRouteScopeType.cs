namespace Harv.Edc.Domain.Approvals;

public enum ApprovalRouteScopeType
{
    /// <summary>Route belongs to a project; usable for documents in that project.</summary>
    Project,

    /// <summary>Route is globally available, e.g. for subjects that are not project-bound.</summary>
    Global
}
