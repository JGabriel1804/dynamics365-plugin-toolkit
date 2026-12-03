using System;
using Dynamics365.PluginToolkit.Models;
using Dynamics365.PluginToolkit.Repositories;
using Dynamics365.PluginToolkit.Services;
using Moq;
using Xunit;

namespace Dynamics365.PluginToolkit.Tests;

public sealed class ProposalRulesTests
{
    [Theory]
    [InlineData(ApprovalStatus.Draft, ApprovalStatus.Submitted)]
    [InlineData(ApprovalStatus.Submitted, ApprovalStatus.Approved)]
    [InlineData(ApprovalStatus.Submitted, ApprovalStatus.Rejected)]
    [InlineData(ApprovalStatus.Approved, ApprovalStatus.Approved)]
    public void AllowsSupportedTransitions(ApprovalStatus before, ApprovalStatus after) =>
        ProposalRules.ValidateTransition(before, after);

    [Theory]
    [InlineData(ApprovalStatus.Draft, ApprovalStatus.Approved)]
    [InlineData(ApprovalStatus.Approved, ApprovalStatus.Submitted)]
    [InlineData(ApprovalStatus.Rejected, ApprovalStatus.Draft)]
    public void RejectsUnsupportedTransitions(ApprovalStatus before, ApprovalStatus after) =>
        Assert.Throws<BusinessRuleException>(() => ProposalRules.ValidateTransition(before, after));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void DraftRequiresTitle(string? title) =>
        Assert.Throws<BusinessRuleException>(() => ProposalRules.ValidateDraft(title, 100m, null));

    [Fact]
    public void DraftRequiresPositiveAmountAndDraftStatus()
    {
        ProposalRules.ValidateDraft("Atlas", 100m, null);
        Assert.Throws<BusinessRuleException>(() => ProposalRules.ValidateDraft("Atlas", null, null));
        Assert.Throws<BusinessRuleException>(() => ProposalRules.ValidateDraft("Atlas", 0m, null));
        Assert.Throws<BusinessRuleException>(() => ProposalRules.ValidateDraft("Atlas", -1m, null));
        Assert.Throws<BusinessRuleException>(() => ProposalRules.ValidateDraft("Atlas", 100m, ApprovalStatus.Submitted));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ApprovalUsesReviewerEligibility(bool eligible)
    {
        var reviewer = Guid.NewGuid();
        var repository = new Mock<IReviewerRepository>(MockBehavior.Strict);
        repository.Setup(r => r.CanApprove(reviewer)).Returns(eligible);
        var service = new ProposalApprovalService(repository.Object);

        if (eligible) service.ValidateApproval(100m, reviewer);
        else Assert.Throws<BusinessRuleException>(() => service.ValidateApproval(100m, reviewer));

        repository.Verify(r => r.CanApprove(reviewer), Times.Once);
    }

    [Fact]
    public void MissingReviewerDoesNotQueryDataverse()
    {
        var repository = new Mock<IReviewerRepository>(MockBehavior.Strict);
        var service = new ProposalApprovalService(repository.Object);
        Assert.Throws<BusinessRuleException>(() => service.ValidateApproval(100m, null));
        Assert.Throws<BusinessRuleException>(() => service.ValidateApproval(100m, Guid.Empty));
        repository.VerifyNoOtherCalls();
    }
}
