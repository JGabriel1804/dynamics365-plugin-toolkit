using System;
using Dynamics365.PluginToolkit.Constants;
using Dynamics365.PluginToolkit.Models;
using Dynamics365.PluginToolkit.Services;
using Microsoft.Xrm.Sdk;

namespace Dynamics365.PluginToolkit.Plugins;

public sealed class ValidateProposalPlugin : ProposalPlugin
{
    protected override void ExecuteProposal(IServiceProvider services, IPluginExecutionContext context, Entity target)
    {
        if (!IsStep(context, Pipeline.PreValidation, Pipeline.Create)) return;

        ProposalRules.ValidateDraft(
            target.GetAttributeValue<string>(Schema.Proposal.Title),
            target.GetAttributeValue<Money>(Schema.Proposal.Amount)?.Value,
            ProposalChange.ReadStatus(target));
    }
}
