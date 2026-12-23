import { McpServer } from "@modelcontextprotocol/sdk/server/mcp.js";
import { StdioServerTransport } from "@modelcontextprotocol/sdk/server/stdio.js";
import { registerTools } from "./tools/register.js";
import { getDatabase } from "./database/db.js";
import { createRequire } from "module";

const require = createRequire(import.meta.url);
const { version } = require("../package.json");

// Create server instance
const server = new McpServer({
  name: "mcp-server-for-revit",
  version,
}, {
  instructions: `Civil and structural work in Revit, often requested in Indonesian.
Terms: pondasi/pile cap = foundation, sloof = tie beam, kolom (K) = column, balok (B) = beam, pelat (S) = slab, tulangan = rebar, mutu beton (K-300, fc' 25 MPa) = concrete grade, elevasi = level, as/grid = grid.
Dimensions such as 300x600 are width x depth in mm. K-grades are cube strength in kg/cm2, not fc' in MPa.
Before creating: read levels, grids and family types, and always pass the ID of the exact type, because a missing type falls back to another one. Ask when a size, level, grade or type is unclear, never guess it.
After creating or changing: read the values back, then use export_view_image with highlightIds from "changed" to show the result.
Checks compare modelled values with rules. They do not replace structural analysis or the engineer's approval; name the clause behind each limit, and say when it is not verified.
Save tokens: ask for counts or a filtered set before details, and do bulk work in one batch tool, Dynamo graph or send_code_to_revit call instead of many small ones. Lists may come as { columns, rows }. A result with _preview is incomplete: never treat it as the whole model.`,
});

// Start server
async function main() {
  // Initialize database (sql.js is async)
  await getDatabase();

  // Register tools
  await registerTools(server);

  // Connect to transport layer
  const transport = new StdioServerTransport();
  await server.connect(transport);
  console.error("Revit MCP Server started successfully");
}

main().catch((error) => {
  console.error("Error starting Revit MCP Server:", error);
  process.exit(1);
});
