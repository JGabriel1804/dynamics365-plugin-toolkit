namespace Dynamics365.PluginToolkit.Constants;

public static class Schema
{
    public static class Proposal
    {
        public const string Table = "dpt_proposal";
        public const string Title = "dpt_name";
        public const string Amount = "dpt_amount";
        public const string Status = "dpt_approvalstatus";
        public const string Reviewer = "dpt_reviewerid";
    }

    public static class Reviewer
    {
        public const string Table = "dpt_reviewer";
        public const string Id = "dpt_reviewerid";
        public const string Enabled = "dpt_enabled";
        public const string Department = "dpt_departmentid";
    }

    public static class Department
    {
        public const string Table = "dpt_department";
        public const string Id = "dpt_departmentid";
        public const string Enabled = "dpt_enabled";
    }

    public static class Approval
    {
        public const string Table = "dpt_approval";
        public const string Title = "dpt_name";
        public const string Proposal = "dpt_proposalid";
        public const string Key = "dpt_approvalkey";
    }
}
