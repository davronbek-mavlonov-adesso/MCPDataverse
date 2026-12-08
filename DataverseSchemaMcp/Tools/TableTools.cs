using System.ComponentModel;
using System.Text.Json;
using DataverseSchemaMcp.Services;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using ModelContextProtocol.Server;

namespace DataverseSchemaMcp.Tools;

[McpServerToolType]
public sealed class TableTools(DataverseClientProvider provider)
{
    private static readonly JsonSerializerOptions Pretty = new() { WriteIndented = true };

    [McpServerTool(Name = "create_table"), Description("Create a custom table with its primary name column. schemaName must include the publisher prefix (e.g. new_coffeeprofile).")]
    public string CreateTable(
        [Description("Table schema/logical name incl. prefix, lowercase")] string schemaName,
        [Description("Singular display name")] string displayName,
        [Description("Plural display name")] string pluralName,
        [Description("Primary name column logical name, e.g. new_name")] string primaryColumnLogicalName,
        [Description("Primary name column display name, e.g. Name")] string primaryColumnDisplayName,
        [Description("user (user/team owned) or org (organization owned). Default user")] string ownership = "user",
        [Description("Enable activities (default false)")] bool hasActivities = false,
        [Description("Enable notes/attachments (default false)")] bool hasNotes = false,
        [Description("Optional description")] string? description = null)
    {
        var entity = new EntityMetadata
        {
            SchemaName = schemaName,
            DisplayName = SchemaHelpers.MakeLabel(displayName),
            DisplayCollectionName = SchemaHelpers.MakeLabel(pluralName),
            OwnershipType = ownership.Equals("org", StringComparison.OrdinalIgnoreCase) ? OwnershipTypes.OrganizationOwned : OwnershipTypes.UserOwned,
            IsActivity = false,
            HasActivities = hasActivities,
            HasNotes = hasNotes
        };
        if (description != null) entity.Description = SchemaHelpers.MakeLabel(description);

        var primary = new StringAttributeMetadata
        {
            SchemaName = primaryColumnLogicalName,
            RequiredLevel = new AttributeRequiredLevelManagedProperty(AttributeRequiredLevel.ApplicationRequired),
            MaxLength = 100,
            FormatName = StringFormatName.Text,
            DisplayName = SchemaHelpers.MakeLabel(primaryColumnDisplayName)
        };

        var c = provider.Client;
        c.Execute(new CreateEntityRequest { Entity = entity, PrimaryAttribute = primary });
        PublishHelper.Publish(c, schemaName);
        return $"Created table '{schemaName}' and published.";
    }

    [McpServerTool(Name = "delete_table"), Description("Delete a table and ALL its data. Irreversible.")]
    public string DeleteTable([Description("Table logical name")] string entityLogicalName)
    {
        provider.Client.Execute(new DeleteEntityRequest { LogicalName = entityLogicalName });
        return $"Deleted table '{entityLogicalName}'.";
    }

    [McpServerTool(Name = "describe_table"), Description("List a table's columns: logical name, display name, type, required level, choice options and lookup targets. Use this before writing records.")]
    public string DescribeTable(
        [Description("Table logical name")] string entityLogicalName,
        [Description("Only custom columns (default false)")] bool customOnly = false)
    {
        var resp = (RetrieveEntityResponse)provider.Client.Execute(new RetrieveEntityRequest
        {
            LogicalName = entityLogicalName,
            EntityFilters = EntityFilters.Entity | EntityFilters.Attributes,
            RetrieveAsIfPublished = true
        });

        var cols = resp.EntityMetadata.Attributes
            .Where(a => a.AttributeOf == null && (!customOnly || a.IsCustomAttribute == true))
            .OrderBy(a => a.LogicalName)
            .Select(a => new
            {
                logicalName = a.LogicalName,
                displayName = a.DisplayName?.UserLocalizedLabel?.Label,
                type = a.AttributeType?.ToString(),
                required = a.RequiredLevel?.Value.ToString(),
                custom = a.IsCustomAttribute,
                options = a is EnumAttributeMetadata en && en.OptionSet != null
                    ? en.OptionSet.Options.Select(o => new { value = o.Value, label = o.Label?.UserLocalizedLabel?.Label }).ToList()
                    : null,
                targets = a is LookupAttributeMetadata l ? l.Targets : null
            });

        return JsonSerializer.Serialize(new
        {
            table = resp.EntityMetadata.LogicalName,
            primaryId = resp.EntityMetadata.PrimaryIdAttribute,
            primaryName = resp.EntityMetadata.PrimaryNameAttribute,
            entitySetName = resp.EntityMetadata.EntitySetName,
            columns = cols
        }, Pretty);
    }
}
