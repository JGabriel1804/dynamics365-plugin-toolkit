using System;
using Dynamics365.PluginToolkit.Constants;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;

namespace Dynamics365.PluginToolkit.Repositories;

public sealed class DataverseApprovalRepository
{
    private readonly IOrganizationService service;

    public DataverseApprovalRepository(IOrganizationService service) => this.service = service;

    public void Save(Guid proposalId)
    {
        var approval = new Entity(Schema.Approval.Table, Schema.Approval.Key, proposalId.ToString("N"))
        {
            [Schema.Approval.Title] = "Proposal approved",
            [Schema.Approval.Proposal] = new EntityReference(Schema.Proposal.Table, proposalId)
        };
        service.Execute(new UpsertRequest { Target = approval });
    }
}
