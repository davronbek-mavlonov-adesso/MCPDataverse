using System.ComponentModel;
using DataverseSchemaMcp.Services;
using ModelContextProtocol.Server;

namespace DataverseSchemaMcp.Tools;

[McpServerToolType]
public sealed class PublishTools(DataverseClientProvider provider)
{
    [McpServerTool(Name = "publish_customizations"), Description("Publish customizations for one table, or all customizations when no table is given.")]
    public string Publish([Description("Optional table logical name")] string? entityLogicalName = null)
    {
        PublishHelper.Publish(provider.Client, entityLogicalName);
        return entityLogicalName is null ? "Published all customizations." : $"Published '{entityLogicalName}'.";
    }
}
