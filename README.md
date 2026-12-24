<p align="center">
  <img src="assets/cover.png" alt="Revit MCP" width="408">
</p>

<h1 align="center">Revit MCP</h1>

<p align="center">
  Let Claude and other AI assistants read, create, change and document Autodesk Revit models through the Model Context Protocol.
</p>

<p align="center">
  <a href="https://github.com/Sisymphus/Revit-MCP/releases/latest"><img src="https://img.shields.io/github/v/release/Sisymphus/Revit-MCP?sort=semver&label=release" alt="Latest release"></a>
  <a href="https://github.com/Sisymphus/Revit-MCP/actions/workflows/release.yml"><img src="https://github.com/Sisymphus/Revit-MCP/actions/workflows/release.yml/badge.svg" alt="Build"></a>
  <img src="https://img.shields.io/badge/Revit-2023%20%7C%202024%20%7C%202025%20%7C%202026%20%7C%202027-0696D7" alt="Revit 2023-2027">
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-green" alt="MIT license"></a>
</p>

---

Revit MCP connects an MCP client such as Claude Desktop or Claude Code to a running Revit session. The AI works on the open model through **146 tools**. It can query elements and parameters, create and modify geometry, build views, sheets and schedules, export data, run Dynamo graphs and check designs.

## Contents

- [Features](#features)
- [Installation](#installation)
- [Getting started](#getting-started)
- [Tools](#tools)
- [Safety](#safety)
- [How it works](#how-it-works)
- [Building from source](#building-from-source)
- [Versioning and releases](#versioning-and-releases)
- [Contributing](#contributing)
- [Credits](#credits)
- [License](#license)

## Features

- **146 tools.** Model queries and audits, element creation and editing, views, sheets, schedules, annotation, materials, quantities, exports (PDF, DWG, IFC, CSV, Excel) and batch operations.
- **Dynamo integration.** Create, inspect and run Dynamo graphs. Long graphs run as background jobs that the AI polls, so a 30-minute run does not time out.
- **Document management.** Open, activate, save and close documents. Built-in guards stop the AI from overwriting originals.
- **Design checks.** Check structural members against design rules and get structural takeoffs. All quantities are in metric units.
- **Change highlighting.** Elements the AI adds or changes are selected in Revit, so you can see what happened.
- **Works in any Revit UI language.** Categories are resolved through `BuiltInCategory`, not localized names.
- **Built-in chat panel.** A dockable Claude panel inside Revit, using your Anthropic API key. This is optional.
- **One installer.** A single `.exe` installs the plugin, command set, MCP server and a portable Node.js runtime. You don't need to install Node.js or edit config files yourself.

## Installation

**Requirements:** Windows 10 or 11, and Autodesk Revit 2023, 2024, 2025, 2026 or 2027. To chat with the model from outside Revit, you also need [Claude Desktop](https://claude.ai/download) or another MCP client.

1. Download **`RevitMCP-Setup-<version>.exe`** from the [latest release](https://github.com/Sisymphus/Revit-MCP/releases/latest).
2. Close Revit.
3. Run the installer. It finds the Revit versions on your computer and selects them. Confirm the list and click **Install**.

The installer runs per user and does not need administrator rights. It puts the add-in in `%APPDATA%\Autodesk\Revit\Addins\<year>`. Remove it any time from **Settings → Apps → Installed apps → Revit MCP**.

Silent install for IT deployment:

```powershell
RevitMCP-Setup-2.3.0.exe /VERYSILENT /SUPPRESSMSGBOXES /COMPONENTS="revit2025,revit2026"
```

The [installation guide](docs/installation.md) covers updating, uninstalling, manual setup for other MCP clients and troubleshooting.

## Getting started

1. **Start Revit** and open a model. The **Revit MCP Plugin** panel appears on the **Add-Ins** tab.
2. **Click _Revit MCP Switch_** to start the connection. The indicator turns green.
3. **Open Claude Desktop.** The plugin adds the `revit-mcp` server to Claude Desktop the first time Revit starts. Restart Claude Desktop once so it loads the tools.
4. **Ask for what you need**, for example:
   - *"List all walls on Level 2 with their type and length."*
   - *"Create sheets A-101 to A-110 from the floor plans and place one view on each."*
   - *"Find doors without a fire rating and color them red in this view."*

**Claude Code:** register the installed server once:

```powershell
$server = "$env:APPDATA\Autodesk\Revit\Addins\2026\revit_mcp_plugin\Commands\RevitMCPCommandSet\server"
claude mcp add revit-mcp -- "$server\runtime\node.exe" "$server\build\index.js"
```

Replace `2026` with your Revit version.

## Tools

The full reference with parameters and examples is in [docs/commands.md](docs/commands.md). A one-line signature of every tool is in [docs/tool-schemas.txt](docs/tool-schemas.txt).

| Area | Examples |
| --- | --- |
| Project and model info | `get_project_info`, `get_current_view_info`, `get_phases`, `get_worksets`, `get_warnings` |
| Query and filter | `ai_element_filter`, `filter_by_parameter_value`, `get_elements_in_spatial_volume`, `get_selected_elements` |
| Model health and audit | `check_model_health`, `audit_families`, `clash_detection`, `workflow_model_audit` |
| Element creation | `create_level`, `create_grid`, `create_floor`, `create_room`, `create_structural_framing_system`, `create_array` |
| Element editing | `modify_element`, `copy_elements`, `change_element_type`, `set_element_parameters`, `bulk_modify_parameter_values` |
| Views and sheets | `create_view`, `duplicate_view`, `create_sheet`, `batch_create_sheets`, `place_viewport`, `align_viewports`, `set_view_crop` |
| Schedules | `create_schedule`, `modify_schedule`, `get_schedule_data`, `create_material_takeoff_schedule` |
| Annotation | `create_dimensions`, `create_text_note`, `tag_all_rooms`, `tag_all_walls`, `find_untagged_elements` |
| Materials and quantities | `get_materials`, `get_material_quantities`, `structural_takeoff`, `set_material_properties` |
| Design checks | `check_design_parameters`, `calculate_rai`, `measure_between_elements` |
| Export and data | `batch_export`, `export_view_image`, `export_to_excel`, `import_from_excel`, `export_schedule` |
| Documents | `manage_documents`, `manage_links` |
| Dynamo | `create_dynamo_graph`, `inspect_dynamo_graph`, `run_dynamo_graph` |
| Batch and cleanup | `batch_rename`, `renumber_elements`, `purge_unused`, `cad_link_cleanup`, `wipe_empty_tags` |
| Advanced | `send_code_to_revit` (run C# inside Revit), `store_project_data`, `query_stored_data` |

## Safety

The AI works directly on the open model, so check your work, and keep backups of your models.

- **Undo.** Every change is a normal Revit transaction and can be undone with Ctrl+Z.
- **Confirmation.** Deleting or changing elements asks for confirmation in Revit unless you turn on **Auto Confirm** on the ribbon. Auto Confirm lasts until Revit closes.
- **Protected folders.** `manage_documents` never overwrites another file. It also refuses to save into any folder listed in the `REVIT_MCP_PROTECTED_PATHS` environment variable (separate folders with `;`). Use this for folders that hold your original models.
- **Older files.** It refuses to save a file from an older Revit version in place.
- **Local only.** The plugin only listens on `localhost`. Nothing is sent anywhere except to the MCP client you connect.

## How it works

```mermaid
flowchart LR
    Client["MCP client<br/>(Claude Desktop, Claude Code, ...)"]
    Server["MCP server<br/>src/server"]
    Plugin["Revit plugin<br/>src/RevitMCPPlugin"]
    Commands["Command set<br/>src/RevitMCPCommandSet"]
    Revit["Revit API"]

    Client <-- "stdio" --> Server
    Server <-- "JSON-RPC over TCP<br/>localhost:8080" --> Plugin
    Plugin -- "loads" --> Commands
    Commands -- "runs on the Revit API thread" --> Revit
```

| Component | Language | Role |
| --- | --- | --- |
| **MCP server** (`src/server`) | TypeScript | Defines the tools and forwards each call to Revit as a JSON-RPC request |
| **Revit plugin** (`src/RevitMCPPlugin`) | C# | Revit add-in. Runs the TCP listener, ribbon, settings and chat panel |
| **Command set** (`src/RevitMCPCommandSet`) | C# | One command and one event handler per tool, executed on Revit's API thread |

If port 8080 is taken, the plugin uses the next free port up to 8089.

### Repository layout

```
Revit-MCP/
├── src/
│   ├── server/                 MCP server (TypeScript; one file per tool in src/tools)
│   ├── RevitMCPPlugin/         Revit add-in (ribbon, TCP service, chat panel)
│   └── RevitMCPCommandSet/     Tool implementations (Commands/, Services/, Models/, Utils/)
├── tests/
│   └── RevitMCPCommandSet.Tests/   Integration tests that run inside Revit
├── installer/                  Inno Setup script for the Windows installer
├── scripts/                    Diagnostics and release helpers
├── docs/                       User guide, installation guide, tool reference
├── .github/workflows/          Build, test and release pipeline
├── RevitMCP.sln
├── CHANGELOG.md
└── LICENSE
```

## Building from source

**You need:**
- Windows
- Visual Studio 2022, or the .NET SDKs 8 and 10
- .NET Framework 4.8 Developer Pack (for Revit 2023 and 2024)
- Node.js 18 or newer
- [Inno Setup 6](https://jrsoftware.org/isinfo.php), only to build the installer

Steps:

```powershell
# MCP server
cd src/server
npm ci
npm run build
cd ../..

# Plugin and command set, one configuration per Revit version
dotnet build RevitMCP.sln -c "Release R26"   # R25, R26: .NET 8; R27: .NET 10
msbuild RevitMCP.sln -p:Configuration="Release R24" -restore   # R23, R24: .NET Framework 4.8
```

- **Release builds** put the complete add-in layout in `src/RevitMCPPlugin/bin/AddIn <year> Release R<yy>/`.
- **Debug builds** (`Debug R26`, ...) also copy the add-in into your own Revit `Addins` folder, so you can test at once.
- **The installer** is built by the [workflow](.github/workflows/release.yml), which stages the add-ins in `dist/addins/<year>` and runs `ISCC.exe /DAppVersion=<version> installer\RevitMCP.iss`.

**Tests** run inside a live Revit through [Nice3point.TUnit.Revit](https://github.com/Nice3point/RevitUnit):

```powershell
dotnet test -c Debug.R26 -r win-x64 tests/RevitMCPCommandSet.Tests
```

See [CONTRIBUTING.md](CONTRIBUTING.md) to add a tool.

## Versioning and releases

Revit MCP uses [Semantic Versioning](https://semver.org): `MAJOR.MINOR.PATCH`.

| Change | Example |
| --- | --- |
| Patch: bug fixes only | `2.3.0` → `2.3.1` |
| Minor: new tools or features, nothing breaks | `2.3.1` → `2.4.0` |
| Major: tools removed or renamed, or behavior that breaks existing prompts | `2.4.0` → `3.0.0` |
| Pre-release: published as a GitHub pre-release | `2.4.0-beta.1`, `2.4.0-rc.1` |

The installer is named `RevitMCP-Setup-<version>.exe`. Builds from `main` and pull requests are labeled `<version>-dev.<build>` and kept only as workflow artifacts.

**Release steps:**
1. Add a `## [x.y.z]` section to [CHANGELOG.md](CHANGELOG.md).
2. Run `.\scripts\release.ps1 -Version x.y.z`. It sets the version in all files, commits and creates the tag `vx.y.z`.
3. Push with `git push origin main vx.y.z`. The workflow builds and tests the installer, then publishes the release, with the changelog section as the release notes.

## Contributing

Issues and pull requests are welcome. See [CONTRIBUTING.md](CONTRIBUTING.md).

## Credits

Revit MCP builds on the work of the open-source Revit MCP community:

| Contribution | Who | Repository |
| --- | --- | --- |
| First MCP server for Revit | Roman Zarkhin | [romanzarkhin/revit-mcp](https://github.com/romanzarkhin/revit-mcp) |
| Expansion to 80+ tools across server, plugin and command set | [mcp-servers-for-revit](https://github.com/mcp-servers-for-revit) contributors (lisiting01, jmcouffin, huyan1458, bobbyg603, chuongmep and others) | [revit-mcp](https://github.com/mcp-servers-for-revit/revit-mcp), [revit-mcp-plugin](https://github.com/mcp-servers-for-revit/revit-mcp-plugin), [revit-mcp-commandset](https://github.com/mcp-servers-for-revit/revit-mcp-commandset) |
| Single consolidated solution | Bobby Galli ([sparx-fire](https://sparx-fire.com)) | [mcp-servers-for-revit/mcp-servers-for-revit](https://github.com/mcp-servers-for-revit/mcp-servers-for-revit) |
| Language-independent operation, chat panel, 2.2.0 | Luigi Dattilo | [LuDattilo/revit-mcp-server](https://github.com/LuDattilo/revit-mcp-server) |
| Dynamo jobs, document guards, design checks, installer (2.3.0 onward) | Sisymphus (Ikfal) | this repository |

## License

[MIT](LICENSE). The copyright notices of all previous authors are kept in the license file.

This software is provided "as is", without warranty of any kind. The authors are not liable for damage to models or data. Test on copies of your models first.
