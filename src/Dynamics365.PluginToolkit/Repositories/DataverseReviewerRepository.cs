using System;
using Dynamics365.PluginToolkit.Constants;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;

namespace Dynamics365.PluginToolkit.Repositories;

public sealed class DataverseReviewerRepository : IReviewerRepository
{
    private readonly IOrganizationService service;

    public DataverseReviewerRepository(IOrganizationService service) => this.service = service;

    public bool CanApprove(Guid reviewerId)
    {
        if (reviewerId == Guid.Empty) return false;

        var query = new QueryExpression(Schema.Reviewer.Table)
        {
            ColumnSet = new ColumnSet(Schema.Reviewer.Id),
            TopCount = 1
        };
        query.Criteria.AddCondition(Schema.Reviewer.Id, ConditionOperator.Equal, reviewerId);
        query.Criteria.AddCondition(Schema.Reviewer.Enabled, ConditionOperator.Equal, true);

        LinkEntity department = query.AddLink(
            Schema.Department.Table, Schema.Reviewer.Department, Schema.Department.Id, JoinOperator.Inner);
        department.LinkCriteria.AddCondition(Schema.Department.Enabled, ConditionOperator.Equal, true);

        return service.RetrieveMultiple(query).Entities.Count > 0;
    }
}
