# Changelog

All notable changes to this project are documented here.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the project uses [Semantic Versioning](https://semver.org).
Each release on GitHub uses its section from this file as release notes.

## [Unreleased]

### Changed
- Installation guide: Revit asks *Security - Unsigned Add-In* after every install or update; click **Always Load**.

## [2.3.0] - 2026-12-24

First release from this repository. It builds on LuDattilo/revit-mcp-server 2.2.0.

### Added
- **Windows installer:** a single `RevitMCP-Setup-<version>.exe` for Revit 2023-2027 that replaces the per-version ZIP files.
  - Selects the Revit versions installed on the computer, runs per user without administrator rights, and supports silent install (`/VERYSILENT /COMPONENTS=...`).
  - Comes with an uninstaller and a **Revit MCP Diagnostics** Start menu shortcut.
- **Dynamo tools:** `create_dynamo_graph`, `inspect_dynamo_graph` and `run_dynamo_graph`. Long graphs run as a background job: the tool returns a `jobId` and the client polls it, so a run of several hours no longer times out.
- **Document management:** `manage_documents` lists, opens, activates, saves, saves as and closes documents.
  - It never overwrites another file, and it refuses to save a file from an older Revit version in place.
  - It refuses to write into folders listed in `REVIT_MCP_PROTECTED_PATHS`.
  - It refuses to close a document that has an open transaction, and explains why a detached document that was never saved cannot be activated.
- **Design and quantities:** `check_design_parameters` checks members against design rules, and `structural_takeoff` gives structural quantities. Quantities are reported in metric units.
- **Change highlighting:** elements added or changed by a tool are selected in Revit, so the result is easy to review.

### Changed
- **Images without selection color:** `export_view_image` clears the selection while exporting and restores it afterwards, so changed elements are no longer drawn in the selection color.
- **Repository layout:** source moved to `src/` (`server`, `RevitMCPPlugin`, `RevitMCPCommandSet`), tests to `tests/RevitMCPCommandSet.Tests`, documentation to `docs/`. The solution is now `RevitMCP.sln`.
- **Documentation:** README, installation guide, user guide and tool reference rewritten in English for the installer-based setup.
- **Release pipeline:**
  - Every push and pull request builds the installer and tests it: install, run the server, uninstall.
  - Version tags `vX.Y.Z` publish a GitHub Release with notes from this changelog.

### Removed
- Per-Revit-version ZIP downloads and the `INSTALLA.bat` / `DISINSTALLA.bat` / `install.ps1` install scripts. The installer replaces them.
- `node_modules` in the installed server: the server is a single bundled file, which makes the installation about 85 MB smaller per Revit version.

[Unreleased]: https://github.com/Sisymphus/Revit-MCP/compare/v2.3.0...HEAD
[2.3.0]: https://github.com/Sisymphus/Revit-MCP/releases/tag/v2.3.0
