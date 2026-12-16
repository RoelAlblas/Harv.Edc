namespace Harv.Edc.Domain.Approvals;

public enum ApprovalRejectionAction
{
    ReturnToDraft,
    RestartWorkflow,
    ReturnToStep,
    Terminate
}
