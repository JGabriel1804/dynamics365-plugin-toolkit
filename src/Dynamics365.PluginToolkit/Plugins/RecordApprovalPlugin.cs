using System;
using Dynamics365.PluginToolkit.Constants;
using Dynamics365.PluginToolkit.Models;
using Dynamics365.PluginToolkit.Repositories;
using Microsoft.Xrm.Sdk;

namespace Dynamics365.PluginToolkit.Plugins;

public sealed class RecordApprovalPlugin : ProposalPlugin
{
    protected override void ExecuteProposal(IServiceProvider services, IPluginExecutionContext context, Entity target)
    {
        if (!IsStep(context, Pipeline.PostOperation, Pipeline.Update)
            || ProposalChange.ReadStatus(target) != ApprovalStatus.Approved) return;

        var change = new ProposalChange(target, RequirePreImage(context));
        if (change.PreviousStatus != ApprovalStatus.Submitted) return;

        var id = context.PrimaryEntityId;
        if (id == Guid.Empty)
            throw new InvalidOperationException("The proposal identifier is missing.");

        // A different proposal in the same pipeline can still be processed.
        var marker = "Dynamics365.PluginToolkit.RecordApproval:" + id.ToString("N");
        for (var execution = context; execution is not null; execution = execution.ParentContext)
        {
            if (execution.SharedVariables.Contains(marker)) return;
        }
        context.SharedVariables[marker] = true;

        // Write to a separate table. Upsert also protects against duplicate rows on replay.
        new DataverseApprovalRepository(OrganizationService(services, context)).Save(id);
    }
}
