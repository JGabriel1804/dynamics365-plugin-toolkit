namespace Dynamics365.PluginToolkit.Constants;

internal static class Pipeline
{
    internal const string Create = "Create";
    internal const string Update = "Update";
    internal const string Before = "Before";
    internal const int PreValidation = 10;
    internal const int PreOperation = 20;
    internal const int PostOperation = 40;
}
