namespace Harv.Edc.Domain.Approvals;

public enum ApprovalAdvancement
{
    None,
    NextStepStarted,
    WorkflowCompleted,
    ReturnedToDraft,
    Restarted,
    ReturnedToStep,
    Terminated
}
