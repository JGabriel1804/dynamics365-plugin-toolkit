using System;

namespace Dynamics365.PluginToolkit.Models;

public sealed class BusinessRuleException : Exception
{
    public BusinessRuleException(string message) : base(message) { }
}
