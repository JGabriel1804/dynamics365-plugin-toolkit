using System;
using Dynamics365.PluginToolkit.Constants;
using Microsoft.Xrm.Sdk;

namespace Dynamics365.PluginToolkit.Models;

internal sealed class ProposalChange
{
    private readonly Entity target;
    private readonly Entity before;

    internal ProposalChange(Entity target, Entity before)
    {
        this.target = target;
        this.before = before;
    }

    internal ApprovalStatus PreviousStatus =>
        ReadStatus(before) ?? throw new InvalidOperationException("Pre-image must include an initialized approval status.");

    internal ApprovalStatus RequestedStatus =>
        ReadStatus(target) ?? throw new BusinessRuleException("Select an approval status.");

    internal decimal? Amount => Effective<Money>(Schema.Proposal.Amount)?.Value;

    internal Guid? ReviewerId
    {
        get
        {
            var reviewer = Effective<EntityReference>(Schema.Proposal.Reviewer);
            return reviewer?.LogicalName == Schema.Reviewer.Table ? reviewer.Id : null;
        }
    }

    internal static ApprovalStatus? ReadStatus(Entity row)
    {
        var value = row.GetAttributeValue<OptionSetValue>(Schema.Proposal.Status);
        if (value is null) return null;
        if (!Enum.IsDefined(typeof(ApprovalStatus), value.Value))
            throw new BusinessRuleException("Select a supported approval status.");

        return (ApprovalStatus)value.Value;
    }

    private T? Effective<T>(string attribute) where T : class =>
        (target.Contains(attribute) ? target : before).GetAttributeValue<T>(attribute);
}
