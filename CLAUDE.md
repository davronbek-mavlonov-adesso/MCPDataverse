# Dataverse Schema MCP

Standalone MCP server (C# / .NET 8, stdio) in `DataverseSchemaMcp/` that lets Claude author and read a Dynamics 365 / Dataverse environment: tables, columns, choices, relationships, forms, records. It talks directly to the user's own environment through the Dataverse `ServiceClient` and an OAuth browser sign-in.

## Who you are working with

Most users are **not technical**. Always:
- Answer in the user's language (usually German), in short, plain sentences. No jargon without a one-line explanation.
- Do the technical work yourself (installing, building, editing config). Don't hand the user commands to run.
- Explain each step in one sentence.
- Ask before anything risky or irreversible.

## Rules for working in the environment

- **Dev/test environments only.** If the user's URL looks like production, stop and ask.
- **Before any delete** (`delete_record`, `delete_field`, `delete_table`, `delete_relationship`) tell the user exactly what will be deleted and wait for a clear yes. Deletes can't be undone. Never delete anything you didn't create in this conversation without explicit confirmation.
- **Look before you write.** Use `describe_table` before writing records (column names, choice values, lookup targets). Use `list_forms` and `get_form_xml` before placing fields on a form. German environments have German tab/section labels, so use the discovered names.
- **Ambiguity:** if several forms/tables/options fit, list the candidates with label and technical id, ask the user to choose one, and continue only after that.
- **Choice columns: users name the label, not the number.** Numbers differ per environment and users misremember them. Read the real values with `describe_table` (options list) and map the label to the number yourself. If a label doesn't exist or two are ambiguous, ask.
- **Lookup columns point at existing rows** (for example `ad_categoryid` -> `subject`). Check with `query_records` which targets exist (`describe_table` shows the target table). If the needed target row is missing, tell the user and **ask whether to create it first**. Never invent ids.
- **Test data:** invented records must be clearly recognisable, names start with "Test Kunde …" (or "Test …"), e-mail addresses end in `.example`, no real people or companies' contact data.
- **Finish with a summary table** of everything created, changed or deleted (name, table, id).
- `.mcp.json` contains the user's local path and environment URL: never share, commit or paste it.
- **New columns/tables need the publisher prefix** in the logical name (for example `new_` or the customer's own prefix). Ask or look it up (`describe_table customOnly=true` shows existing custom columns).
- Report outcomes faithfully. If a call fails, show the error and say what you will try next.

## Setup facts

- Config lives in `.mcp.json` (project root) as server `dataverse-schema`: stdio, command = full path to `dotnet.exe` (usually `C:/Program Files/dotnet/dotnet.exe`), arg = absolute path to `DataverseSchemaMcp/bin/Debug/net8.0/DataverseSchemaMcp.dll`, env `DATAVERSE_ORG_URL` = the user's environment URL. Use the full dotnet path: a freshly installed dotnet is not on the PATH of already-running programs, and the server then fails with "Connection closed".
- Install .NET 8: `winget install --id Microsoft.DotNet.SDK.8 -e --accept-package-agreements --accept-source-agreements`.
- Build: `dotnet build` inside `DataverseSchemaMcp/`.
- First tool call opens a browser sign-in. The user needs System Customizer or System Administrator rights.
- **Changing the server code:** the running server locks the DLL, so a build fails with "file is locked". Ask the user to disable `dataverse-schema` (`/mcp`), rebuild, then ask them to enable it again. New tools only appear after that.
- Never commit or share `bin/`, `obj/` or a `.mcp.json` containing someone's personal paths or environment URL.

## Project layout

```
DataverseSchemaMcp/
  Program.cs                    host + DI, stdio MCP server, tools auto-discovered
  Services/DataverseClientProvider.cs   lazy shared ServiceClient (OAuth, DATAVERSE_ORG_URL)
  Services/SchemaHelpers.cs     labels (LCID 1033), required level, attribute lookup
  Services/PublishHelper.cs     PublishXml / PublishAllXml
  Services/FormHelper.cs        FormXML load/save, tab/section matching, control classids
  Tools/                        one [McpServerToolType] class per domain
```
Logging goes to stderr only; stdout carries the JSON-RPC stream. To add a tool: new method with `[McpServerTool(Name = "...")]` and `[Description]` on the method and its parameters in a `Tools/` class, inject `DataverseClientProvider`, rebuild.

## Sources and background

- The server was built from the exercise "Create Dataverse Schema MCP" of the Frontier Consultancy Kit: https://github.com/JW-Sthlm/frontier-consultancy-kit/blob/main/aibs/dynamics/exercise/Create%20Dataverse%20Schema%20MCP.md (view-only license: link to it, never copy it into this repo). The code in this repo was written independently and does not contain kit material.
- Background slides on the approach: `docs/D365-Frontier-Application-Consultancy.pdf` (some pages are marked Microsoft Partner Confidential: keep this repo private/internal).
- Only read these if the user asks about background. Setup and daily work never need them.

## Tools (25)

Changes are published automatically unless a `publish` parameter says otherwise.

**Tables** – `create_table` (schemaName incl. prefix, displayName, pluralName, primary column, ownership user|org, hasActivities, hasNotes), `delete_table`, `describe_table` (columns with type, required level, choice options, lookup targets).
**Columns** – `create_field` (type: string, memo, integer, bigint, decimal, double, money, boolean, datetime), `update_field` (displayName, description, requiredLevel none|recommended|required), `delete_field`.
**Choices** – `create_option_set_field` (local choice from an ordered label list, values start at 100000000), `create_global_option_set`, `create_field_with_existing_global_option_set`, `add_option_to_global_option_set`.
**Relationships** – `create_lookup_field` (table, target table, lookup name, deleteBehavior RemoveLink|Restrict|Cascade), `create_many_to_many_relationship`, `delete_relationship`.
**Forms** – `list_forms`, `get_form_xml`, `create_form`, `add_tab_to_form`, `add_section_to_form`, `add_field_to_form` (optional `afterFieldLogicalName` places it directly below an existing field; tab/section match by name or label).
**Records** – `create_record`, `update_record` (values as JSON: column -> value; choice = integer value, money = number, lookup = `{"entity":"<table>","id":"<guid>"}`, null clears), `delete_record`, `query_records` (entity + columns + top, or full FetchXML), `get_record`.
**Publish** – `publish_customizations` (one table, or all if none given).

## Known limits

- Form and metadata tools beyond `list_forms`, `create_record`, `update_record`, `delete_record` were compiled but not tested against a live environment. If one fails, show the error, inspect with `get_form_xml` / `describe_table`, and fix the code.
- The server mirrors the idea of a schema-authoring MCP. It is not Microsoft's Dataverse MCP and cannot extend it.
