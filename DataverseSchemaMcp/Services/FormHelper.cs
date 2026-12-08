using System.Xml.Linq;
using Microsoft.PowerPlatform.Dataverse.Client;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Metadata;

namespace DataverseSchemaMcp.Services;

public static class FormHelper
{
    public static XDocument Load(ServiceClient c, Guid formId, out Entity form)
    {
        form = c.Retrieve("systemform", formId, new Microsoft.Xrm.Sdk.Query.ColumnSet("formxml", "name", "objecttypecode"));
        return XDocument.Parse(form.GetAttributeValue<string>("formxml"));
    }

    public static void Save(ServiceClient c, Entity form, XDocument doc)
    {
        var upd = new Entity("systemform", form.Id) { ["formxml"] = doc.ToString(SaveOptions.DisableFormatting) };
        c.Update(upd);
    }

    public static XElement Label(string text) =>
        new("labels", new XElement("label", new XAttribute("description", text), new XAttribute("languagecode", SchemaHelpers.Lcid)));

    public static XElement NewSection(string name, string label) =>
        new("section",
            new XAttribute("name", name),
            new XAttribute("showlabel", "true"),
            new XAttribute("showbar", "false"),
            new XAttribute("columns", "11"),
            new XAttribute("id", "{" + Guid.NewGuid() + "}"),
            Label(label),
            new XElement("rows"));

    public static XElement NewTab(string name, string label) =>
        new("tab",
            new XAttribute("name", name),
            new XAttribute("verticallayout", "true"),
            new XAttribute("id", "{" + Guid.NewGuid() + "}"),
            new XAttribute("showlabel", "true"),
            new XAttribute("expanded", "true"),
            Label(label),
            new XElement("columns",
                new XElement("column", new XAttribute("width", "100%"),
                    new XElement("sections", NewSection(name + "_section_1", label)))));

    private static string? LabelOf(XElement e) =>
        e.Element("labels")?.Elements("label").FirstOrDefault()?.Attribute("description")?.Value;

    private static bool Matches(XElement e, string key) =>
        string.Equals((string?)e.Attribute("name"), key, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(LabelOf(e), key, StringComparison.OrdinalIgnoreCase);

    public static XElement FindTab(XDocument doc, string tab) =>
        doc.Descendants("tab").FirstOrDefault(t => Matches(t, tab))
        ?? throw new InvalidOperationException($"Tab '{tab}' not found. Available: {string.Join(", ", doc.Descendants("tab").Select(t => $"{(string?)t.Attribute("name")} ({LabelOf(t)})"))}");

    public static XElement FindSection(XElement tab, string section) =>
        tab.Descendants("section").FirstOrDefault(s => Matches(s, section))
        ?? throw new InvalidOperationException($"Section '{section}' not found. Available: {string.Join(", ", tab.Descendants("section").Select(s => $"{(string?)s.Attribute("name")} ({LabelOf(s)})"))}");

    /// <summary>Form control classid for an attribute type.</summary>
    public static string ClassId(AttributeMetadata a) => a.AttributeType switch
    {
        AttributeTypeCode.Picklist => "{3EF39988-22BB-4F0B-BBBE-64B5A3748AEE}",
        AttributeTypeCode.State or AttributeTypeCode.Status => "{5D68B988-0661-4DB2-BC3E-17598AD3BE6C}",
        AttributeTypeCode.Boolean => "{67FAC785-CD58-4F9F-ABB3-4B7DDC6ED5ED}",
        AttributeTypeCode.Money => "{533B9E00-756B-4312-95A0-DC888637AC78}",
        AttributeTypeCode.Integer => "{C6D124CA-7EDA-4A60-AEA9-7FB8D318B68F}",
        AttributeTypeCode.BigInt => "{C6D124CA-7EDA-4A60-AEA9-7FB8D318B68F}",
        AttributeTypeCode.Decimal => "{C3EFE0C3-0EC6-42BE-8349-CBD9079DFD8E}",
        AttributeTypeCode.Double => "{0D2C745A-E5A8-4C8F-BA63-C6D3BB604660}",
        AttributeTypeCode.DateTime => "{5B773807-9FB2-42DB-97C3-7A91EFF8ADFF}",
        AttributeTypeCode.Lookup or AttributeTypeCode.Customer or AttributeTypeCode.Owner => "{270BD3DB-D9AF-4782-9025-509E298DEC0A}",
        AttributeTypeCode.Memo => "{E0DECE4B-6FC8-4A8F-A065-082708572369}",
        _ => "{4273EDBD-AC1D-40d3-9FB2-095C621B552D}"
    };
}
