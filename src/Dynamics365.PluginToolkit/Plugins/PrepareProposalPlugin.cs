using System;
using Dynamics365.PluginToolkit.Constants;
using Dynamics365.PluginToolkit.Models;
using Dynamics365.PluginToolkit.Repositories;
using Dynamics365.PluginToolkit.Services;
using Microsoft.Xrm.Sdk;

namespace Dynamics365.PluginToolkit.Plugins;

public sealed class PrepareProposalPlugin : ProposalPlugin
{
    protected override void ExecuteProposal(IServiceProvider services, IPluginExecutionContext context, Entity target)
    {
        if (IsStep(context, Pipeline.PreOperation, Pipeline.Create))
        {
            var title = target.GetAttributeValue<string>(Schema.Proposal.Title);
            if (string.IsNullOrWhiteSpace(title))
                throw new BusinessRuleException("Enter a proposal title.");

            target[Schema.Proposal.Title] = title!.Trim();
            target[Schema.Proposal.Status] = new OptionSetValue((int)ApprovalStatus.Draft);
            return;
        }

        if (!IsStep(context, Pipeline.PreOperation, Pipeline.Update)) return;
        if (target.Contains(Schema.Proposal.Amount))
            ProposalRules.RequirePositiveAmount(target.GetAttributeValue<Money>(Schema.Proposal.Amount)?.Value);
        if (!target.Contains(Schema.Proposal.Status)) return;

        var change = new ProposalChange(target, RequirePreImage(context));
        var previous = change.PreviousStatus;
        var requested = change.RequestedStatus;
        ProposalRules.ValidateTransition(previous, requested);
        if (previous == requested) return;

        if (requested == ApprovalStatus.Submitted)
            ProposalRules.RequirePositiveAmount(change.Amount);

        if (requested == ApprovalStatus.Approved)
        {
            var reviewers = new DataverseReviewerRepository(OrganizationService(services, context));
            new ProposalApprovalService(reviewers).ValidateApproval(change.Amount, change.ReviewerId);
        }
    }
}
