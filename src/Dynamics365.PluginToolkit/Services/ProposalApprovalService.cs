using System;
using Dynamics365.PluginToolkit.Models;
using Dynamics365.PluginToolkit.Repositories;

namespace Dynamics365.PluginToolkit.Services;

public sealed class ProposalApprovalService
{
    private readonly IReviewerRepository reviewers;

    public ProposalApprovalService(IReviewerRepository reviewers) => this.reviewers = reviewers;

    public void ValidateApproval(decimal? amount, Guid? reviewerId)
    {
        ProposalRules.RequirePositiveAmount(amount);

        if (!reviewerId.HasValue || reviewerId.Value == Guid.Empty)
            throw new BusinessRuleException("Assign a reviewer before approving the proposal.");

        if (!reviewers.CanApprove(reviewerId.Value))
            throw new BusinessRuleException("The assigned reviewer or department is unavailable for approval.");
    }
}
