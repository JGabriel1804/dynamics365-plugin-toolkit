using System;
using System.Collections.Generic;
using Dynamics365.PluginToolkit.Constants;
using Dynamics365.PluginToolkit.Models;
using Dynamics365.PluginToolkit.Plugins;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Query;
using Moq;
using Xunit;

namespace Dynamics365.PluginToolkit.Tests;

public sealed class PipelineExamplesTests
{
    [Fact]
    public void PreValidationRejectsMissingAmount()
    {
        var fixture = new Step("Create", 10);
        fixture.Target[Schema.Proposal.Title] = "Atlas";
        var error = Assert.Throws<InvalidPluginExecutionException>(() => fixture.Run(new ValidateProposalPlugin()));
        Assert.Contains("greater than zero", error.Message);
    }

    [Fact]
    public void PreOperationTrimsTargetAndSetsDraftWithoutServiceWrites()
    {
        var fixture = new Step("Create", 20);
        fixture.Target[Schema.Proposal.Title] = "  Atlas  ";
        fixture.Run(new PrepareProposalPlugin());
        Assert.Equal("Atlas", fixture.Target[Schema.Proposal.Title]);
        Assert.Equal((int)ApprovalStatus.Draft, fixture.Target.GetAttributeValue<OptionSetValue>(Schema.Proposal.Status).Value);
        fixture.Organization.VerifyNoOtherCalls();
    }

    [Fact]
    public void ApprovalUsesPreImageAndQueriesReviewerWithEnabledDepartmentJoin()
    {
        var fixture = ApprovalStep(20);
        var reviewer = new EntityReference(Schema.Reviewer.Table, Guid.NewGuid());
        fixture.Before[Schema.Proposal.Reviewer] = reviewer;
        fixture.Before[Schema.Proposal.Amount] = new Money(100m);
        fixture.Organization.Setup(s => s.RetrieveMultiple(It.IsAny<QueryExpression>()))
            .Callback<QueryBase>(request =>
            {
                var query = Assert.IsType<QueryExpression>(request);
                Assert.Equal(Schema.Reviewer.Table, query.EntityName);
                Assert.Equal(new[] { Schema.Reviewer.Id }, query.ColumnSet.Columns);
                Assert.Equal(1, query.TopCount);
                Assert.Contains(query.Criteria.Conditions, condition =>
                    condition.AttributeName == Schema.Reviewer.Id && Equals(condition.Values[0], reviewer.Id));
                Assert.Contains(query.Criteria.Conditions, condition =>
                    condition.AttributeName == Schema.Reviewer.Enabled && Equals(condition.Values[0], true));
                var link = Assert.Single(query.LinkEntities);
                Assert.Equal(JoinOperator.Inner, link.JoinOperator);
                Assert.Equal(Schema.Department.Table, link.LinkToEntityName);
                Assert.Equal(Schema.Reviewer.Department, link.LinkFromAttributeName);
                Assert.Equal(Schema.Department.Id, link.LinkToAttributeName);
                var condition = Assert.Single(link.LinkCriteria.Conditions);
                Assert.Equal(Schema.Department.Enabled, condition.AttributeName);
                Assert.Equal(true, condition.Values[0]);
            })
            .Returns(new EntityCollection(new List<Entity> { new(Schema.Reviewer.Table, reviewer.Id) }));

        fixture.Run(new PrepareProposalPlugin());
        fixture.Organization.Verify(s => s.RetrieveMultiple(It.IsAny<QueryExpression>()), Times.Once);
    }

    [Fact]
    public void ExplicitNullReviewerDoesNotFallbackToPreImage()
    {
        var fixture = ApprovalStep(20);
        fixture.Before[Schema.Proposal.Reviewer] = new EntityReference(Schema.Reviewer.Table, Guid.NewGuid());
        fixture.Before[Schema.Proposal.Amount] = new Money(100m);
        fixture.Target[Schema.Proposal.Reviewer] = null;

        Assert.Contains("Assign a reviewer",
            Assert.Throws<InvalidPluginExecutionException>(() => fixture.Run(new PrepareProposalPlugin())).Message);
        fixture.Organization.VerifyNoOtherCalls();
    }

    [Fact]
    public void PostOperationUpsertsApprovalWithStableKeyAndSuppressesRepeat()
    {
        var fixture = ApprovalStep(40);
        fixture.Organization.Setup(s => s.Execute(It.IsAny<UpsertRequest>()))
            .Callback<OrganizationRequest>(request =>
            {
                var row = Assert.IsType<UpsertRequest>(request).Target;
                Assert.Equal(Schema.Approval.Table, row.LogicalName);
                Assert.Equal(fixture.Target.Id.ToString("N"), row.KeyAttributes[Schema.Approval.Key]);
                Assert.Equal(fixture.Target.Id, row.GetAttributeValue<EntityReference>(Schema.Approval.Proposal).Id);
            })
            .Returns(new UpsertResponse());

        fixture.Run(new RecordApprovalPlugin());
        var nested = ApprovalStep(40, fixture.Target.Id);
        nested.Context.SetupGet(c => c.ParentContext).Returns(fixture.Context.Object);
        nested.Run(new RecordApprovalPlugin());
        fixture.Organization.Verify(s => s.Execute(It.IsAny<UpsertRequest>()), Times.Once);
        nested.Organization.VerifyNoOtherCalls();

        var other = ApprovalStep(40);
        other.Context.SetupGet(c => c.ParentContext).Returns(fixture.Context.Object);
        other.Organization.Setup(s => s.Execute(It.IsAny<UpsertRequest>())).Returns(new UpsertResponse());
        other.Run(new RecordApprovalPlugin());
        other.Organization.Verify(s => s.Execute(It.IsAny<UpsertRequest>()), Times.Once);
    }

    [Fact]
    public void PostOperationIgnoresUnchangedApprovedStatus()
    {
        var fixture = ApprovalStep(40);
        fixture.Before[Schema.Proposal.Status] = new OptionSetValue((int)ApprovalStatus.Approved);
        fixture.Run(new RecordApprovalPlugin());
        fixture.Organization.VerifyNoOtherCalls();
    }

    [Fact]
    public void UnexpectedFailureReturnsCorrelationWithoutInternalDetails()
    {
        var fixture = ApprovalStep(40);
        fixture.Organization.Setup(s => s.Execute(It.IsAny<UpsertRequest>()))
            .Throws(new InvalidOperationException("internal fault"));
        var error = Assert.Throws<InvalidPluginExecutionException>(() => fixture.Run(new RecordApprovalPlugin()));
        Assert.Contains(fixture.Context.Object.CorrelationId.ToString(), error.Message);
        Assert.DoesNotContain("internal fault", error.ToString());
    }

    [Fact]
    public void ClearingAmountIsRejectedEvenWhenStatusIsAbsent()
    {
        var fixture = new Step("Update", 20);
        fixture.Before[Schema.Proposal.Amount] = new Money(100m);
        fixture.Target[Schema.Proposal.Amount] = null;

        Assert.Contains("greater than zero",
            Assert.Throws<InvalidPluginExecutionException>(() => fixture.Run(new PrepareProposalPlugin())).Message);
        fixture.Organization.VerifyNoOtherCalls();
    }

    [Fact]
    public void MissingPreImageBlocksApprovalBeforeAnyWrite()
    {
        var fixture = ApprovalStep(40);
        fixture.Context.SetupGet(c => c.PreEntityImages).Returns(new EntityImageCollection());

        var error = Assert.Throws<InvalidPluginExecutionException>(() => fixture.Run(new RecordApprovalPlugin()));
        Assert.Contains(fixture.Context.Object.CorrelationId.ToString(), error.Message);
        fixture.Organization.VerifyNoOtherCalls();
    }

    private static Step ApprovalStep(int stage, Guid? id = null)
    {
        var fixture = new Step("Update", stage, id);
        fixture.Target[Schema.Proposal.Status] = new OptionSetValue((int)ApprovalStatus.Approved);
        fixture.Before[Schema.Proposal.Status] = new OptionSetValue((int)ApprovalStatus.Submitted);
        return fixture;
    }

    private sealed class Step
    {
        private readonly Mock<IServiceProvider> services = new();
        internal Mock<IPluginExecutionContext> Context { get; } = new();
        internal Mock<IOrganizationService> Organization { get; } = new(MockBehavior.Strict);
        internal Entity Target { get; }
        internal Entity Before { get; }

        internal Step(string message, int stage, Guid? id = null)
        {
            Target = new Entity(Schema.Proposal.Table, id ?? Guid.NewGuid());
            Before = new Entity(Schema.Proposal.Table, Target.Id);
            Context.SetupGet(c => c.MessageName).Returns(message);
            Context.SetupGet(c => c.Stage).Returns(stage);
            Context.SetupGet(c => c.PrimaryEntityName).Returns(Schema.Proposal.Table);
            Context.SetupGet(c => c.PrimaryEntityId).Returns(Target.Id);
            Context.SetupGet(c => c.CorrelationId).Returns(Guid.NewGuid());
            Context.SetupGet(c => c.InputParameters).Returns(new ParameterCollection { ["Target"] = Target });
            Context.SetupGet(c => c.PreEntityImages).Returns(new EntityImageCollection { ["Before"] = Before });
            Context.SetupGet(c => c.SharedVariables).Returns(new ParameterCollection());
            var factory = new Mock<IOrganizationServiceFactory>();
            factory.Setup(f => f.CreateOrganizationService(It.IsAny<Guid?>())).Returns(Organization.Object);
            services.Setup(p => p.GetService(typeof(IOrganizationServiceFactory))).Returns(factory.Object);
            services.Setup(p => p.GetService(typeof(IPluginExecutionContext))).Returns(Context.Object);
            services.Setup(p => p.GetService(typeof(ITracingService))).Returns(Mock.Of<ITracingService>());
        }

        internal void Run(IPlugin plugin) => plugin.Execute(services.Object);
    }
}
