using System;
using Dynamics365.PluginToolkit.Constants;
using Dynamics365.PluginToolkit.Models;
using Microsoft.Xrm.Sdk;

namespace Dynamics365.PluginToolkit.Plugins;

public abstract class ProposalPlugin : IPlugin
{
    public void Execute(IServiceProvider serviceProvider)
    {
        var context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));
        var trace = (ITracingService)serviceProvider.GetService(typeof(ITracingService));
        if (!string.Equals(context.PrimaryEntityName, Schema.Proposal.Table, StringComparison.OrdinalIgnoreCase)
            || !context.InputParameters.TryGetValue("Target", out var input)
            || input is not Entity target
            || target.LogicalName != Schema.Proposal.Table)
            return;

        var pluginName = GetType().Name;
        try
        {
            trace.Trace("{0} stage={1} message={2} depth={3} correlation={4}",
                pluginName, context.Stage, context.MessageName, context.Depth, context.CorrelationId);
            ExecuteProposal(serviceProvider, context, target);
        }
        catch (BusinessRuleException ex)
        {
            trace.Trace("{0} rejected by a business rule. correlation={1}", pluginName, context.CorrelationId);
            throw new InvalidPluginExecutionException(ex.Message);
        }
        catch (Exception ex)
        {
            // Never expose raw SDK errors, field values or stack traces to the caller.
            trace.Trace("{0} failed: {1} (0x{2:X8}). correlation={3}",
                pluginName, ex.GetType().Name, ex.HResult, context.CorrelationId);
            throw new InvalidPluginExecutionException(
                "Proposal processing failed. Contact your administrator with correlation ID " + context.CorrelationId + ".");
        }
    }

    protected abstract void ExecuteProposal(IServiceProvider services, IPluginExecutionContext context, Entity target);

    protected static bool IsStep(IPluginExecutionContext context, int stage, string message) =>
        context.Stage == stage && string.Equals(context.MessageName, message, StringComparison.OrdinalIgnoreCase);

    protected static Entity RequirePreImage(IPluginExecutionContext context) =>
        context.PreEntityImages.TryGetValue(Pipeline.Before, out var image)
            ? image
            : throw new InvalidOperationException("Register the Before pre-image for this step.");

    protected static IOrganizationService OrganizationService(IServiceProvider services, IPluginExecutionContext context)
    {
        var factory = (IOrganizationServiceFactory)services.GetService(typeof(IOrganizationServiceFactory));
        return factory.CreateOrganizationService(context.UserId);
    }
}
