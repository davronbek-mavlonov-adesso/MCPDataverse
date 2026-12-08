using System.ComponentModel;
using DataverseSchemaMcp.Services;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using ModelContextProtocol.Server;

namespace DataverseSchemaMcp.Tools;

[McpServerToolType]
public sealed class OptionSetTools(DataverseClientProvider provider)
{
    [McpServerTool(Name = "create_global_option_set"), Description("Create a reusable global choice. name must include the publisher prefix (e.g. new_priority).")]
    public string CreateGlobalOptionSet(
        [Description("Global choice name incl. prefix")] string name,
        [Description("Display name")] string displayName,
        [Description("Ordered list of option labels")] string[] options)
    {
        var os = new OptionSetMetadata { Name = name, DisplayName = SchemaHelpers.MakeLabel(displayName), IsGlobal = true, OptionSetType = OptionSetType.Picklist };
        for (var i = 0; i < options.Length; i++)
            os.Options.Add(new OptionMetadata(SchemaHelpers.MakeLabel(options[i]), 100000000 + i));

        var c = provider.Client;
        c.Execute(new CreateOptionSetRequest { OptionSet = os });
        PublishHelper.Publish(c, null);
        return $"Created global choice '{name}' with {options.Length} options (values from 100000000).";
    }

    [McpServerTool(Name = "create_field_with_existing_global_option_set"), Description("Create a choice column bound to an existing global choice.")]
    public string CreateFieldWithGlobalOptionSet(
        [Description("Table logical name")] string entityLogicalName,
        [Description("Display name")] string displayName,
        [Description("Column logical name incl. prefix")] string logicalName,
        [Description("Existing global choice name")] string globalOptionSetName)
    {
        var c = provider.Client;
        var os = ((RetrieveOptionSetResponse)c.Execute(new RetrieveOptionSetRequest { Name = globalOptionSetName })).OptionSetMetadata;
        var attr = new PicklistAttributeMetadata
        {
            SchemaName = logicalName,
            LogicalName = logicalName,
            DisplayName = SchemaHelpers.MakeLabel(displayName),
            RequiredLevel = SchemaHelpers.Optional(),
            OptionSet = (OptionSetMetadata)os
        };
        c.Execute(new CreateAttributeRequest { EntityName = entityLogicalName, Attribute = attr });
        PublishHelper.Publish(c, entityLogicalName);
        return $"Created choice column '{logicalName}' on '{entityLogicalName}' bound to '{globalOptionSetName}'.";
    }

    [McpServerTool(Name = "add_option_to_global_option_set"), Description("Add an option to an existing global choice.")]
    public string AddOption(
        [Description("Global choice name")] string globalOptionSetName,
        [Description("Option label")] string label,
        [Description("Optional integer value; server assigns one if omitted")] int? value = null)
    {
        var req = new InsertOptionValueRequest { OptionSetName = globalOptionSetName, Label = SchemaHelpers.MakeLabel(label) };
        if (value.HasValue) req.Value = value.Value;
        var resp = (InsertOptionValueResponse)provider.Client.Execute(req);
        PublishHelper.Publish(provider.Client, null);
        return $"Added '{label}' to '{globalOptionSetName}' with value {resp.NewOptionValue}.";
    }
}
