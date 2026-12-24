# Contributing

Thanks for helping improve Revit MCP. This guide covers:
- reporting problems
- setting up a development build
- adding a tool
- what a pull request needs

## Reporting a bug or asking for a feature

Open an [issue](https://github.com/Sisymphus/Revit-MCP/issues). For bugs, include:
- your Revit version and Revit MCP version (Start menu → Revit MCP Diagnostics shows both)
- the tool you called and its arguments
- the error message or what happened instead

Do not attach project models that you are not allowed to share.

## Development setup

The requirements and build commands are in [Building from source](README.md#building-from-source).

For day-to-day work:

1. Build the server: `cd src/server && npm ci && npm run build`.
2. Build a Debug configuration for your Revit version, e.g. `dotnet build RevitMCP.sln -c "Debug R26"`. Debug builds copy the add-in into `%APPDATA%\Autodesk\Revit\Addins\2026`, and `npm run build` refreshes the server inside it.
3. Restart Revit to load the new DLLs. Revit cannot unload add-ins.

## Adding a tool

A tool has three parts.

### 1. Command (C#), in `src/RevitMCPCommandSet`
- `Commands/<Area>/<Name>Command.cs` derives from `ExternalEventCommandBase`. It sets `CommandName` to the tool name in `snake_case` and reads the JSON parameters.
- `Services/<Area>/<Name>EventHandler.cs` does the Revit API work. It runs on Revit's API thread, so all transactions happen there.
- Add an entry to `src/RevitMCPCommandSet/command.json`.

### 2. Tool definition (TypeScript), in `src/server/src/tools`
- `<tool_name>.ts` describes the tool and its zod parameter schema, and forwards the call to Revit. Copy a similar existing tool as a starting point.
- Import and register it in `src/tools/register.ts`.

### 3. Documentation
- Add the tool to [docs/commands.md](docs/commands.md).
- Add a line under `## [Unreleased]` in [CHANGELOG.md](CHANGELOG.md).
- Run `npm run build` in `src/server`. It regenerates `docs/tool-schemas.txt` and `src/RevitMCPPlugin/tool_schemas.json`.

### Guidelines
- **Version differences.** Use the compile-time symbols (`REVIT2023` … `REVIT2027`) where the Revit API differs between versions. For example, `ElementId` holds an `int` in 2023 and a `long` from 2024 on.
- **Units.** Tool inputs and outputs use millimeters and metric units. Convert at the boundary (1 ft = 304.8 mm).
- **Categories.** Resolve them through `BuiltInCategory` so tools work in every Revit UI language.
- **Destructive tools.** Tools that delete or overwrite should support `dryRun` and must respect the confirmation setting.
- **Error messages.** Say what was wrong and what to do instead. The AI reads them.

## Pull requests

- Keep one topic per pull request.
- Make sure the [workflow](.github/workflows/release.yml) passes. It builds every Revit version and installs, runs and uninstalls the installer. Each run attaches the test installer as an artifact.
- Code, comments, commit messages and documentation are in English.
- Do not bump version numbers. They are set when a release is made (see [Versioning and releases](README.md#versioning-and-releases)).

By contributing, you agree that your contribution is licensed under the [MIT License](LICENSE).
