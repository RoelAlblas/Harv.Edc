namespace Harv.Edc.Domain.Approvals;

public enum ApprovalRejectionAction
{
    ReturnForRevision,
    RestartWorkflow,
    ReturnToStep,
    Terminate
}
