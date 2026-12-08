using System.ComponentModel;
using System.Text.Json;
using System.Xml.Linq;
using DataverseSchemaMcp.Services;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using ModelContextProtocol.Server;

namespace DataverseSchemaMcp.Tools;

[McpServerToolType]
public sealed class FormTools(DataverseClientProvider provider)
{
    [McpServerTool(Name = "list_forms"), Description("List the main forms (id, name) of a table.")]
    public string ListForms([Description("Table logical name, e.g. account")] string entityLogicalName)
    {
        var q = new QueryExpression("systemform") { ColumnSet = new ColumnSet("formid", "name", "type", "description") };
        q.Criteria.AddCondition("objecttypecode", ConditionOperator.Equal, entityLogicalName);
        q.Criteria.AddCondition("type", ConditionOperator.Equal, 2); // main
        var forms = provider.Client.RetrieveMultiple(q).Entities
            .Select(e => new { formId = e.Id, name = e.GetAttributeValue<string>("name"), description = e.GetAttributeValue<string>("description") });
        return JsonSerializer.Serialize(forms, new JsonSerializerOptions { WriteIndented = true });
    }

    [McpServerTool(Name = "get_form_xml"), Description("Return the raw FormXML of a form for inspection.")]
    public string GetFormXml([Description("Form id (GUID) from list_forms")] string formId)
    {
        FormHelper.Load(provider.Client, Guid.Parse(formId), out var form);
        return form.GetAttributeValue<string>("formxml");
    }

    [McpServerTool(Name = "create_form"), Description("Create a new main form for a table with an initial tab and section.")]
    public string CreateForm(
        [Description("Table logical name")] string entityLogicalName,
        [Description("Form name")] string formName,
        [Description("Publish after creating (default true)")] bool publish = true)
    {
        var xml = new XDocument(new XElement("form",
            new XElement("tabs", FormHelper.NewTab("general", "General"))));
        var form = new Entity("systemform")
        {
            ["name"] = formName,
            ["objecttypecode"] = entityLogicalName,
            ["type"] = new OptionSetValue(2),
            ["formxml"] = xml.ToString(SaveOptions.DisableFormatting)
        };
        var id = provider.Client.Create(form);
        if (publish) PublishHelper.Publish(provider.Client, entityLogicalName);
        return $"Created form '{formName}' (formId: {id}){(publish ? " and published" : "")}.";
    }

    [McpServerTool(Name = "add_tab_to_form"), Description("Add one tab (with one default section) to a form.")]
    public string AddTab(
        [Description("Form id (GUID)")] string formId,
        [Description("Tab name (unique, no spaces)")] string tabName,
        [Description("Tab label shown to users")] string tabLabel,
        [Description("Publish after change (default true)")] bool publish = true)
    {
        var c = provider.Client;
        var doc = FormHelper.Load(c, Guid.Parse(formId), out var form);
        var tabs = doc.Descendants("tabs").FirstOrDefault() ?? throw new InvalidOperationException("Form has no <tabs> element.");
        tabs.Add(FormHelper.NewTab(tabName, tabLabel));
        FormHelper.Save(c, form, doc);
        if (publish) PublishHelper.Publish(c, form.GetAttributeValue<string>("objecttypecode"));
        return $"Added tab '{tabName}' to form {formId}{(publish ? " and published" : "")}.";
    }

    [McpServerTool(Name = "add_section_to_form"), Description("Add a section to an existing tab (tab matched by name or label).")]
    public string AddSection(
        [Description("Form id (GUID)")] string formId,
        [Description("Tab name or label")] string tabName,
        [Description("Section name (unique, no spaces)")] string sectionName,
        [Description("Section label")] string sectionLabel,
        [Description("Publish after change (default true)")] bool publish = true)
    {
        var c = provider.Client;
        var doc = FormHelper.Load(c, Guid.Parse(formId), out var form);
        var tab = FormHelper.FindTab(doc, tabName);
        var sections = tab.Descendants("sections").FirstOrDefault() ?? throw new InvalidOperationException("Tab has no <sections> element.");
        sections.Add(FormHelper.NewSection(sectionName, sectionLabel));
        FormHelper.Save(c, form, doc);
        if (publish) PublishHelper.Publish(c, form.GetAttributeValue<string>("objecttypecode"));
        return $"Added section '{sectionName}' to tab '{tabName}'{(publish ? " and published" : "")}.";
    }

    [McpServerTool(Name = "add_field_to_form"), Description("Place an existing column into a section. Optionally insert directly below an existing field. Tab/section are matched by name or label - run get_form_xml first to verify identifiers.")]
    public string AddFieldToForm(
        [Description("Form id (GUID)")] string formId,
        [Description("Tab name or label")] string tabName,
        [Description("Section name or label")] string sectionName,
        [Description("Logical name of the column to place")] string fieldLogicalName,
        [Description("Optional logical name of an existing field to insert directly below")] string? afterFieldLogicalName = null,
        [Description("Publish after change (default true)")] bool publish = true)
    {
        var c = provider.Client;
        var doc = FormHelper.Load(c, Guid.Parse(formId), out var form);
        var entity = form.GetAttributeValue<string>("objecttypecode");

        if (doc.Descendants("control").Any(x => string.Equals((string?)x.Attribute("datafieldname"), fieldLogicalName, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException($"Field '{fieldLogicalName}' is already on this form.");

        var attr = SchemaHelpers.GetAttribute(c, entity, fieldLogicalName);
        var label = SchemaHelpers.DisplayLabel(attr, fieldLogicalName);

        var tab = FormHelper.FindTab(doc, tabName);
        var section = FormHelper.FindSection(tab, sectionName);
        var rows = section.Element("rows") ?? throw new InvalidOperationException("Section has no <rows> element.");

        var row = new XElement("row",
            new XElement("cell", new XAttribute("id", "{" + Guid.NewGuid() + "}"),
                FormHelper.Label(label),
                new XElement("control",
                    new XAttribute("id", fieldLogicalName),
                    new XAttribute("classid", FormHelper.ClassId(attr)),
                    new XAttribute("datafieldname", fieldLogicalName))));

        if (afterFieldLogicalName != null)
        {
            var afterRow = rows.Elements("row").FirstOrDefault(r => r.Descendants("control")
                .Any(x => string.Equals((string?)x.Attribute("datafieldname"), afterFieldLogicalName, StringComparison.OrdinalIgnoreCase)))
                ?? throw new InvalidOperationException($"Field '{afterFieldLogicalName}' not found in section '{sectionName}'.");
            afterRow.AddAfterSelf(row);
        }
        else rows.Add(row);

        FormHelper.Save(c, form, doc);
        if (publish) PublishHelper.Publish(c, entity);
        return $"Placed '{fieldLogicalName}' in {tabName}/{sectionName}{(afterFieldLogicalName != null ? $" below '{afterFieldLogicalName}'" : "")}{(publish ? " and published" : "")}.";
    }
}
