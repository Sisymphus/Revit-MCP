import { errorMessage } from "../utils/errorUtils.js";
import { z } from "zod";
import { McpServer } from "@modelcontextprotocol/sdk/server/mcp.js";
import { withRevitConnection } from "../utils/ConnectionManager.js";
import { rawToolResponse, rawToolError } from "../utils/compactTool.js";

export function registerStructuralTakeoffTool(server: McpServer) {
  server.tool(
    "structural_takeoff",
    "Quantity takeoff of the structure: volume in m3 and length in m by category, type, level and material, and rebar length and weight in kg by bar type. Net model quantities, without waste, laps or formwork.",
    {

    },
    async (args) => {
      try {
        const response = await withRevitConnection((revitClient) =>
          revitClient.sendCommand("structural_takeoff", args), 300000);
        return rawToolResponse("structural_takeoff", response);
      } catch (error) {
        return rawToolError("structural_takeoff", `structural_takeoff failed: ${errorMessage(error)}`);
      }
    }
  );
}
