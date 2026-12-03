using Dynamics365.PluginToolkit.Models;

namespace Dynamics365.PluginToolkit.Services;

public static class ProposalRules
{
    public static void ValidateDraft(string? title, decimal? amount, ApprovalStatus? status)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new BusinessRuleException("Enter a proposal title.");

        RequirePositiveAmount(amount);

        if (status.HasValue && status != ApprovalStatus.Draft)
            throw new BusinessRuleException("New proposals must start in Draft.");
    }

    public static void ValidateTransition(ApprovalStatus before, ApprovalStatus after)
    {
        if (before == after) return;

        if ((before, after) is (ApprovalStatus.Draft, ApprovalStatus.Submitted)
            or (ApprovalStatus.Submitted, ApprovalStatus.Approved or ApprovalStatus.Rejected))
            return;

        throw new BusinessRuleException("This proposal status transition is not allowed.");
    }

    public static void RequirePositiveAmount(decimal? amount)
    {
        if (!amount.HasValue || amount.Value <= 0)
            throw new BusinessRuleException("Enter a proposal amount greater than zero.");
    }
}
