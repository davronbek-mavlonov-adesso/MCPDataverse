using System.ComponentModel;
using DataverseSchemaMcp.Services;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using ModelContextProtocol.Server;

namespace DataverseSchemaMcp.Tools;

[McpServerToolType]
public sealed class RelationshipTools(DataverseClientProvider provider)
{
    [McpServerTool(Name = "create_lookup_field"), Description("Create a lookup column on a table via a 1:N relationship to a target table.")]
    public string CreateLookup(
        [Description("Table that gets the lookup column (the 'many' side)")] string entityLogicalName,
        [Description("Table the lookup points to (the 'one' side)")] string targetEntityLogicalName,
        [Description("Lookup column logical name incl. prefix, e.g. new_categoryid")] string logicalName,
        [Description("Lookup display name")] string displayName,
        [Description("Relationship schema name; default {table}_{lookup}")] string? relationshipSchemaName = null,
        [Description("Delete behavior: RemoveLink (default), Restrict, Cascade")] string deleteBehavior = "RemoveLink")
    {
        var del = deleteBehavior.ToLowerInvariant() switch
        {
            "restrict" => CascadeType.Restrict,
            "cascade" => CascadeType.Cascade,
            _ => CascadeType.RemoveLink
        };

        var rel = new OneToManyRelationshipMetadata
        {
            SchemaName = relationshipSchemaName ?? $"{entityLogicalName}_{logicalName}",
            ReferencedEntity = targetEntityLogicalName,
            ReferencedAttribute = targetEntityLogicalName + "id",
            ReferencingEntity = entityLogicalName,
            CascadeConfiguration = new CascadeConfiguration
            {
                Delete = del,
                Assign = CascadeType.NoCascade,
                Share = CascadeType.NoCascade,
                Unshare = CascadeType.NoCascade,
                Reparent = CascadeType.NoCascade,
                Merge = CascadeType.NoCascade
            }
        };
        var lookup = new LookupAttributeMetadata
        {
            SchemaName = logicalName,
            DisplayName = SchemaHelpers.MakeLabel(displayName),
            RequiredLevel = SchemaHelpers.Optional()
        };

        var c = provider.Client;
        c.Execute(new CreateOneToManyRequest { OneToManyRelationship = rel, Lookup = lookup });
        PublishHelper.Publish(c, entityLogicalName);
        return $"Created lookup '{logicalName}' on '{entityLogicalName}' -> '{targetEntityLogicalName}' (relationship {rel.SchemaName}).";
    }

    [McpServerTool(Name = "create_many_to_many_relationship"), Description("Create an N:N relationship with an automatic intersect table.")]
    public string CreateManyToMany(
        [Description("First table logical name")] string entity1LogicalName,
        [Description("Second table logical name")] string entity2LogicalName,
        [Description("Relationship schema name incl. prefix")] string schemaName)
    {
        var rel = new ManyToManyRelationshipMetadata
        {
            SchemaName = schemaName,
            Entity1LogicalName = entity1LogicalName,
            Entity2LogicalName = entity2LogicalName,
            IntersectEntityName = schemaName
        };
        var c = provider.Client;
        c.Execute(new CreateManyToManyRequest { ManyToManyRelationship = rel, IntersectEntitySchemaName = schemaName });
        PublishHelper.Publish(c, null);
        return $"Created N:N relationship '{schemaName}' between '{entity1LogicalName}' and '{entity2LogicalName}'.";
    }

    [McpServerTool(Name = "delete_relationship"), Description("Delete a relationship by schema name.")]
    public string DeleteRelationship([Description("Relationship schema name")] string schemaName)
    {
        provider.Client.Execute(new DeleteRelationshipRequest { Name = schemaName });
        return $"Deleted relationship '{schemaName}'.";
    }
}
