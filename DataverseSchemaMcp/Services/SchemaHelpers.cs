using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using Microsoft.Xrm.Sdk.Query;
using Microsoft.PowerPlatform.Dataverse.Client;

namespace DataverseSchemaMcp.Services;

public static class SchemaHelpers
{
    public const int Lcid = 1033;

    public static Label MakeLabel(string text) =>
        new(text, Lcid);

    public static AttributeRequiredLevelManagedProperty Optional() =>
        new(AttributeRequiredLevel.None);

    /// <summary>Retrieve an attribute's metadata (used to pick the right form control).</summary>
    public static AttributeMetadata GetAttribute(ServiceClient c, string entity, string attribute)
    {
        var resp = (RetrieveAttributeResponse)c.Execute(new RetrieveAttributeRequest
        {
            EntityLogicalName = entity,
            LogicalName = attribute,
            RetrieveAsIfPublished = true
        });
        return resp.AttributeMetadata;
    }

    public static string DisplayLabel(AttributeMetadata a, string fallback) =>
        a.DisplayName?.UserLocalizedLabel?.Label ?? a.DisplayName?.LocalizedLabels.FirstOrDefault()?.Label ?? fallback;
}
