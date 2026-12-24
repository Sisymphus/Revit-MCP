# Revit MCP server

The MCP server of [Revit MCP](https://github.com/ikfalukfi/Revit-MCP). It defines the tools that MCP clients see and forwards each call as a JSON-RPC request to the Revit plugin on `localhost:8080`.

End users do not install this package separately. The [Windows installer](https://github.com/ikfalukfi/Revit-MCP/releases/latest) ships it, built and bundled, together with a portable Node.js runtime.

## Development

```bash
npm ci
npm run build
```

`npm run build` does three things:
- bundles `src/index.ts` with esbuild into a single file, `build/index.js`, next to `sql-wasm.wasm`
- regenerates the tool schema files
- copies the build into any local Revit installation of the plugin

Run the server against a Revit session started from a Debug build:

```bash
node build/index.js
```

Type-check without building:

```bash
npm run build:check
```

## Layout

| Path | Contents |
| --- | --- |
| `src/index.ts` | Server entry point (stdio transport) |
| `src/tools/` | One file per tool; `register.ts` registers them all |
| `esbuild.config.mjs` | Bundling configuration |
| `generate-tool-schemas.mjs` | Writes `docs/tool-schemas.txt` and the plugin's `tool_schemas.json` |
| `deploy-addins.mjs` | Copies the build into installed Revit add-in folders |

## License

[MIT](../../LICENSE)
