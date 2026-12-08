using System.ComponentModel;
using DataverseSchemaMcp.Services;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using ModelContextProtocol.Server;

namespace DataverseSchemaMcp.Tools;

[McpServerToolType]
public sealed class FieldTools(DataverseClientProvider provider)
{
    [McpServerTool(Name = "create_field"), Description("Create a column on a table. type: string, memo, integer, decimal, money, boolean, datetime. logicalName must include the publisher prefix (e.g. new_notes).")]
    public string CreateField(
        [Description("Table logical name, e.g. account")] string entityLogicalName,
        [Description("Display name of the column")] string displayName,
        [Description("Column logical name incl. publisher prefix, lowercase, e.g. new_notes")] string logicalName,
        [Description("string | memo | integer | decimal | money | boolean | datetime")] string type,
        [Description("Optional description")] string? description = null,
        [Description("Publish after creating (default true)")] bool publish = true)
    {
        AttributeMetadata attr = type.ToLowerInvariant() switch
        {
            "string" => new StringAttributeMetadata { MaxLength = 100, FormatName = StringFormatName.Text },
            "memo" => new MemoAttributeMetadata { MaxLength = 2000 },
            "integer" => new IntegerAttributeMetadata { MinValue = int.MinValue, MaxValue = int.MaxValue },
            "bigint" => new BigIntAttributeMetadata(),
            "double" => new DoubleAttributeMetadata { Precision = 2, MinValue = -100000000000d, MaxValue = 100000000000d },
            "decimal" => new DecimalAttributeMetadata { Precision = 2, MinValue = -100000000000m, MaxValue = 100000000000m },
            "money" => new MoneyAttributeMetadata { Precision = 2, MinValue = -100000000000d, MaxValue = 100000000000d },
            "boolean" => new BooleanAttributeMetadata
            {
                OptionSet = new BooleanOptionSetMetadata(
                    new OptionMetadata(SchemaHelpers.MakeLabel("Yes"), 1),
                    new OptionMetadata(SchemaHelpers.MakeLabel("No"), 0))
            },
            "datetime" => new DateTimeAttributeMetadata { Format = DateTimeFormat.DateAndTime },
            _ => throw new ArgumentException($"Unsupported type '{type}'.")
        };

        attr.SchemaName = logicalName;
        attr.LogicalName = logicalName;
        attr.DisplayName = SchemaHelpers.MakeLabel(displayName);
        if (description != null) attr.Description = SchemaHelpers.MakeLabel(description);
        attr.RequiredLevel = SchemaHelpers.Optional();

        var c = provider.Client;
        c.Execute(new CreateAttributeRequest { EntityName = entityLogicalName, Attribute = attr });
        if (publish) PublishHelper.Publish(c, entityLogicalName);
        return $"Created {type} column '{logicalName}' on '{entityLogicalName}'{(publish ? " and published" : "")}.";
    }

    [McpServerTool(Name = "update_field"), Description("Update a column's display name, description or required level (none, recommended, required).")]
    public string UpdateField(
        [Description("Table logical name")] string entityLogicalName,
        [Description("Column logical name")] string logicalName,
        [Description("New display name")] string? displayName = null,
        [Description("New description")] string? description = null,
        [Description("none | recommended | required")] string? requiredLevel = null)
    {
        var c = provider.Client;
        var attr = SchemaHelpers.GetAttribute(c, entityLogicalName, logicalName);
        if (displayName != null) attr.DisplayName = SchemaHelpers.MakeLabel(displayName);
        if (description != null) attr.Description = SchemaHelpers.MakeLabel(description);
        if (requiredLevel != null)
            attr.RequiredLevel = new AttributeRequiredLevelManagedProperty(requiredLevel.ToLowerInvariant() switch
            {
                "required" => AttributeRequiredLevel.ApplicationRequired,
                "recommended" => AttributeRequiredLevel.Recommended,
                _ => AttributeRequiredLevel.None
            });
        c.Execute(new UpdateAttributeRequest { EntityName = entityLogicalName, Attribute = attr });
        PublishHelper.Publish(c, entityLogicalName);
        return $"Updated column '{logicalName}' on '{entityLogicalName}' and published.";
    }

    [McpServerTool(Name = "delete_field"), Description("Delete a column and its data. Irreversible.")]
    public string DeleteField(
        [Description("Table logical name")] string entityLogicalName,
        [Description("Column logical name")] string logicalName)
    {
        var c = provider.Client;
        c.Execute(new DeleteAttributeRequest { EntityLogicalName = entityLogicalName, LogicalName = logicalName });
        PublishHelper.Publish(c, entityLogicalName);
        return $"Deleted column '{logicalName}' from '{entityLogicalName}'.";
    }

    [McpServerTool(Name = "create_option_set_field"), Description("Create a local choice (drop-down) column from an ordered list of option labels.")]
    public string CreateOptionSetField(
        [Description("Table logical name, e.g. account")] string entityLogicalName,
        [Description("Display name of the column")] string displayName,
        [Description("Column logical name incl. publisher prefix, e.g. new_coffeepurchasingprofile")] string logicalName,
        [Description("Ordered list of option labels")] string[] options,
        [Description("Publish after creating (default true)")] bool publish = true)
    {
        var os = new OptionSetMetadata { OptionSetType = OptionSetType.Picklist, IsGlobal = false };
        for (var i = 0; i < options.Length; i++)
            os.Options.Add(new OptionMetadata(SchemaHelpers.MakeLabel(options[i]), 100000000 + i));

        var attr = new PicklistAttributeMetadata
        {
            SchemaName = logicalName,
            LogicalName = logicalName,
            DisplayName = SchemaHelpers.MakeLabel(displayName),
            RequiredLevel = SchemaHelpers.Optional(),
            OptionSet = os
        };

        var c = provider.Client;
        c.Execute(new CreateAttributeRequest { EntityName = entityLogicalName, Attribute = attr });
        if (publish) PublishHelper.Publish(c, entityLogicalName);
        return $"Created choice column '{logicalName}' on '{entityLogicalName}' with {options.Length} options (values 100000000..{100000000 + options.Length - 1}){(publish ? " and published" : "")}.";
    }
}
