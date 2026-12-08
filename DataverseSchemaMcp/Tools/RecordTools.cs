using System.ComponentModel;
using System.Text.Json;
using DataverseSchemaMcp.Services;
using Microsoft.PowerPlatform.Dataverse.Client;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Metadata;
using ModelContextProtocol.Server;

namespace DataverseSchemaMcp.Tools;

[McpServerToolType]
public sealed class RecordTools(DataverseClientProvider provider)
{
    private const string ValuesHelp = "JSON object of column logical name -> value. Choice columns take the integer option value, money a number, lookups an object {\"entity\":\"<table>\",\"id\":\"<guid>\"}, null clears a column.";

    [McpServerTool(Name = "create_record"), Description("Create a row in a table.")]
    public string CreateRecord(
        [Description("Table logical name, e.g. account")] string entityLogicalName,
        [Description(ValuesHelp)] string values)
    {
        var c = provider.Client;
        var e = new Entity(entityLogicalName);
        Fill(c, e, values);
        return $"Created {entityLogicalName} row {c.Create(e)}.";
    }

    [McpServerTool(Name = "update_record"), Description("Update columns of an existing row.")]
    public string UpdateRecord(
        [Description("Table logical name")] string entityLogicalName,
        [Description("Row id (GUID)")] string id,
        [Description(ValuesHelp)] string values)
    {
        var c = provider.Client;
        var e = new Entity(entityLogicalName, Guid.Parse(id));
        Fill(c, e, values);
        c.Update(e);
        return $"Updated {entityLogicalName} row {id}.";
    }

    [McpServerTool(Name = "delete_record"), Description("Delete one row by id. Irreversible.")]
    public string DeleteRecord(
        [Description("Table logical name")] string entityLogicalName,
        [Description("Row id (GUID)")] string id)
    {
        provider.Client.Delete(entityLogicalName, Guid.Parse(id));
        return $"Deleted {entityLogicalName} row {id}.";
    }

    [McpServerTool(Name = "query_records"), Description("Read rows. Either pass fetchXml, or entity + optional columns/top. Choice values include their labels.")]
    public string QueryRecords(
        [Description("Table logical name (ignored when fetchXml is given)")] string? entityLogicalName = null,
        [Description("Column logical names; all columns if omitted")] string[]? columns = null,
        [Description("Max rows (default 50)")] int top = 50,
        [Description("Optional full FetchXML query")] string? fetchXml = null)
    {
        var c = provider.Client;
        EntityCollection result;
        if (!string.IsNullOrWhiteSpace(fetchXml))
            result = c.RetrieveMultiple(new Microsoft.Xrm.Sdk.Query.FetchExpression(fetchXml));
        else
        {
            if (string.IsNullOrWhiteSpace(entityLogicalName)) throw new ArgumentException("entityLogicalName or fetchXml is required.");
            var q = new Microsoft.Xrm.Sdk.Query.QueryExpression(entityLogicalName)
            {
                ColumnSet = columns is { Length: > 0 } ? new Microsoft.Xrm.Sdk.Query.ColumnSet(columns) : new Microsoft.Xrm.Sdk.Query.ColumnSet(true),
                TopCount = top
            };
            result = c.RetrieveMultiple(q);
        }
        return JsonSerializer.Serialize(result.Entities.Select(Flatten), new JsonSerializerOptions { WriteIndented = true });
    }

    [McpServerTool(Name = "get_record"), Description("Read one row by id.")]
    public string GetRecord(
        [Description("Table logical name")] string entityLogicalName,
        [Description("Row id (GUID)")] string id,
        [Description("Column logical names; all if omitted")] string[]? columns = null)
    {
        var cs = columns is { Length: > 0 } ? new Microsoft.Xrm.Sdk.Query.ColumnSet(columns) : new Microsoft.Xrm.Sdk.Query.ColumnSet(true);
        var e = provider.Client.Retrieve(entityLogicalName, Guid.Parse(id), cs);
        return JsonSerializer.Serialize(Flatten(e), new JsonSerializerOptions { WriteIndented = true });
    }

    private static Dictionary<string, object?> Flatten(Entity e)
    {
        var d = new Dictionary<string, object?> { ["id"] = e.Id };
        foreach (var kv in e.Attributes)
        {
            d[kv.Key] = kv.Value switch
            {
                OptionSetValue o => new { value = o.Value, label = e.FormattedValues.TryGetValue(kv.Key, out var f) ? f : null },
                EntityReference r => new { entity = r.LogicalName, id = r.Id, name = r.Name },
                Money m => m.Value,
                AliasedValue a => a.Value,
                _ => kv.Value
            };
        }
        return d;
    }

    private static void Fill(ServiceClient c, Entity e, string values)
    {
        var json = JsonDocument.Parse(values).RootElement;
        foreach (var p in json.EnumerateObject())
        {
            var v = p.Value;
            if (v.ValueKind == JsonValueKind.Null) { e[p.Name] = null; continue; }

            var meta = SchemaHelpers.GetAttribute(c, e.LogicalName, p.Name);
            e[p.Name] = meta.AttributeType switch
            {
                AttributeTypeCode.Picklist => new OptionSetValue(v.GetInt32()),
                AttributeTypeCode.Money => new Money(v.GetDecimal()),
                AttributeTypeCode.Integer => v.GetInt32(),
                AttributeTypeCode.Decimal => v.GetDecimal(),
                AttributeTypeCode.Double => v.GetDouble(),
                AttributeTypeCode.Boolean => v.GetBoolean(),
                AttributeTypeCode.DateTime => v.GetDateTime(),
                AttributeTypeCode.Lookup or AttributeTypeCode.Customer =>
                    new EntityReference(v.GetProperty("entity").GetString()!, Guid.Parse(v.GetProperty("id").GetString()!)),
                _ => v.GetString()
            };
        }
    }
}
