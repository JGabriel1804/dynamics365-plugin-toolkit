namespace Dynamics365.PluginToolkit.Models;

// Values for a custom Choice, independent of the built-in statecode/statuscode.
public enum ApprovalStatus
{
    Draft = 100000000,
    Submitted = 100000001,
    Approved = 100000002,
    Rejected = 100000003
}
