using Microsoft.Crm.Sdk.Messages;
using Microsoft.PowerPlatform.Dataverse.Client;

namespace DataverseSchemaMcp.Services;

public static class PublishHelper
{
    public static void Publish(ServiceClient c, string? entityLogicalName)
    {
        if (string.IsNullOrWhiteSpace(entityLogicalName))
        {
            c.Execute(new PublishAllXmlRequest());
            return;
        }
        c.Execute(new PublishXmlRequest
        {
            ParameterXml = $"<importexportxml><entities><entity>{entityLogicalName}</entity></entities></importexportxml>"
        });
    }
}
