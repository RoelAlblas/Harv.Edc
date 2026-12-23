using Harv.Edc.Contracts.Distributions;

namespace Harv.Edc.Clients.Blazor.Pages;

public partial class RevisionDetails
{
    private async Task LoadDistributionsAsync()
    {
        if (_revision is null) return;
        _distributionsError = null;
        try
        {
            _distributions = await DistributionsClient.ListAsync(_revision.Id);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _distributions = null;
            _distributionsError = "DistributionLoadFailed";
        }
    }

    private async Task BeginDistributeAsync()
    {
        _distributing = true;
        _selectedRecipientIds = [];
        _distributionNote = null;
        _formError = null;
        await LoadEmployeesAsync();
    }

    private Task DistributeAsync()
    {
        var recipientIds = _selectedRecipientIds.ToList();
        if (recipientIds.Count == 0 || _revision is null)
        {
            _formError = "RecipientsRequired";
            return Task.CompletedTask;
        }
        return RunBusyAsync(async () =>
        {
            await DistributionsClient.CreateAsync(_revision.Id, recipientIds, _distributionNote);
            _distributing = false;
        }, error => _distributionsActionError = error, "DistributionActionFailed");
    }

    private void ToggleReceiptSignature(Guid distributionId, bool signed)
    {
        if (signed) _signedReceipts.Add(distributionId);
        else _signedReceipts.Remove(distributionId);
    }

    private Task ConfirmReceiptAsync(DistributionResult distribution) =>
        RunBusyAsync(async () =>
        {
            await DistributionsClient.ConfirmAsync(distribution.Id);
            _signedReceipts.Remove(distribution.Id);
        }, error => _distributionsActionError = error, "DistributionActionFailed");
}
