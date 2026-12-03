using System;

namespace Dynamics365.PluginToolkit.Repositories;

public interface IReviewerRepository
{
    bool CanApprove(Guid reviewerId);
}
