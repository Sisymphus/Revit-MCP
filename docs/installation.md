# Installation Guide

This guide covers installing, updating and removing Revit MCP on Windows, and connecting MCP clients to it.

- [Requirements](#requirements)
- [Install](#install)
- [What gets installed](#what-gets-installed)
- [Connect an MCP client](#connect-an-mcp-client)
- [Chat panel inside Revit](#chat-panel-inside-revit)
- [Update](#update)
- [Uninstall](#uninstall)
- [Troubleshooting](#troubleshooting)

## Requirements

| Item | Details |
| --- | --- |
| Operating system | Windows 10 or 11 (64-bit) |
| Autodesk Revit | 2023, 2024, 2025, 2026 or 2027 |
| MCP client | [Claude Desktop](https://claude.ai/download), Claude Code or any other MCP client. Not needed if you only use the chat panel |
| Node.js | Not needed. The installer includes a portable Node.js runtime for the MCP server |
| Administrator rights | Not needed. The installer runs per user |

## Install

1. Download `RevitMCP-Setup-<version>.exe` from the [latest release](https://github.com/Sisymphus/Revit-MCP/releases/latest).
2. Close every running Revit session. Revit locks the plugin files while it runs.
3. Run the installer.
   - **Windows SmartScreen warning:** the installer is not code-signed, so Windows may say *"Windows protected your PC"*. Click **More info → Run anyway**.
4. On **Select Components**, every Revit version found on this computer is already ticked. Change the selection if needed, then click **Next** and **Install**.

### Silent install

Use this for scripted or IT deployment:

```powershell
RevitMCP-Setup-2.3.0.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART /COMPONENTS="revit2024,revit2026"
```

| Option | Effect |
| --- | --- |
| `/COMPONENTS="revit2025,revit2026"` | Revit versions to install for (`revit2023` … `revit2027`) |
| `/SILENT` | Shows progress only |
| `/VERYSILENT` | Shows nothing |
| `/LOG="C:\Temp\revit-mcp-setup.log"` | Writes a setup log |

## What gets installed

| Location | Contents |
| --- | --- |
| `%APPDATA%\Autodesk\Revit\Addins\<year>\mcp-servers-for-revit.addin` | Add-in manifest that Revit reads at startup |
| `%APPDATA%\Autodesk\Revit\Addins\<year>\revit_mcp_plugin\` | Plugin, command set, MCP server (`Commands\RevitMCPCommandSet\server`) and portable Node.js (`server\runtime\node.exe`) |
| `%LOCALAPPDATA%\Programs\Revit MCP\` | Uninstaller and troubleshooting scripts (`tools\`) |
| Start menu → **Revit MCP** | **Revit MCP Diagnostics** and **Uninstall Revit MCP** |

The manifest name `mcp-servers-for-revit.addin` and the folder `revit_mcp_plugin` are kept from earlier versions, so the installer replaces an older ZIP-based installation cleanly.

## Connect an MCP client

### Claude Desktop

You don't need to set anything up. When Revit starts with the plugin, it adds or repairs the `revit-mcp` entry in `%APPDATA%\Claude\claude_desktop_config.json`. Before changing the file it saves a timestamped backup next to it.

After the first Revit start, restart Claude Desktop once so it loads the tools.

To set it up yourself, add this to `claude_desktop_config.json` (use your Revit year):

```json
{
  "mcpServers": {
    "revit-mcp": {
      "command": "C:\\Users\\<you>\\AppData\\Roaming\\Autodesk\\Revit\\Addins\\2026\\revit_mcp_plugin\\Commands\\RevitMCPCommandSet\\server\\runtime\\node.exe",
      "args": ["C:\\Users\\<you>\\AppData\\Roaming\\Autodesk\\Revit\\Addins\\2026\\revit_mcp_plugin\\Commands\\RevitMCPCommandSet\\server\\build\\index.js"]
    }
  }
}
```

### Claude Code

```powershell
$server = "$env:APPDATA\Autodesk\Revit\Addins\2026\revit_mcp_plugin\Commands\RevitMCPCommandSet\server"
claude mcp add revit-mcp -- "$server\runtime\node.exe" "$server\build\index.js"
```

### Other MCP clients

Any client that starts an MCP server over stdio works. Give it these two paths:
- **Command:** `...\server\runtime\node.exe`
- **Argument:** `...\server\build\index.js`

### Turning on the connection in Revit

1. Start Revit. After every install or update, Revit asks **Security - Unsigned Add-In** for `mcp-servers-for-revit`, because the add-in is not code-signed. Click **Always Load**.
2. The connection starts by itself when Revit has started. If it is off, open a model.
3. On the **Add-Ins** tab, find the **Revit MCP Plugin** panel and click **Revit MCP Switch**.
4. The indicator turns green. The plugin listens on `localhost:8080`, or on the next free port up to 8089.

## Chat panel inside Revit

The **MCP Panel** button opens a dockable Claude chat inside Revit. It needs an Anthropic API key. Set it in one of two ways:
- Set the environment variable `ANTHROPIC_API_KEY`, or
- Save the key as the only line of `%USERPROFILE%\.claude\api_key.txt`.

## Update

1. Close Revit.
2. Run the installer of the new version. It replaces the files in place.

Your Claude Desktop configuration and settings are kept.

## Uninstall

**Settings → Apps → Installed apps → Revit MCP → Uninstall**, or Start menu → **Revit MCP → Uninstall Revit MCP**.

The uninstaller removes:
- the add-in manifest
- the `revit_mcp_plugin` folder for every Revit version it was installed for
- the program folder

It does not remove:
- the `revit-mcp` entry in Claude Desktop's config. Delete that by hand if you want.
- other add-ins in the same `Addins` folders. They are not touched.

## Troubleshooting

Run **Start menu → Revit MCP Diagnostics** first. It checks:
- the Revit installations
- the plugin files
- the bundled server and Node.js runtime
- the Claude Desktop configuration
- the TCP connection

If Claude Desktop shows no Revit tools, `fix-mcp.ps1` in `%LOCALAPPDATA%\Programs\Revit MCP\tools` repairs the configuration.

| Problem | Fix |
| --- | --- |
| Installer says *Revit is running* | Close all Revit windows. Check in Task Manager that no `Revit.exe` is left, then click **Install** again |
| No **Revit MCP Plugin** panel, or *Do Not Load* was clicked at the unsigned add-in prompt | Run the installer again; Revit asks again, then click **Always Load** |
| No **Revit MCP Plugin** panel in Revit | Make sure your Revit version was ticked during setup. Run the installer again if not |
| Only the **Switch** button appears | Plugin files are incomplete. Close Revit and run the installer again |
| "Connection refused" in the MCP client | Open Revit, open a model and turn on **Revit MCP Switch** |
| Claude Desktop shows no tools | Start Revit once (it writes the config), then restart Claude Desktop |
| A tool times out on a large model | Narrow the request (one level, one category). Long Dynamo graphs run as jobs and do not time out |
| `send_code_to_revit` reports CS1704 | Another add-in (often BIM 360) loads duplicate assemblies. Install the latest release |

Still stuck? Open an [issue](https://github.com/Sisymphus/Revit-MCP/issues) and attach the output of **Revit MCP Diagnostics**.
