import { errorMessage } from "../utils/errorUtils.js";
import { z } from "zod";
import { McpServer } from "@modelcontextprotocol/sdk/server/mcp.js";
import { withRevitConnection } from "../utils/ConnectionManager.js";
import { rawToolResponse, rawToolError } from "../utils/compactTool.js";

export function registerCreatePartialPlansTool(server: McpServer) {
  server.tool(
    "create_partial_plans",
    "Create partial plan views (PARSIAL) as callouts of a parent plan, one per grid zone. Existing views with the same name are never changed.",
    {
      zones: z.array(z.object({
        name: z.string().describe("Name of the new view, e.g. 'PARSIAL 1'"),
        gridsA: z.array(z.string()).length(2).describe("First and last grid in one direction, e.g. ['A','D']"),
        gridsB: z.array(z.string()).length(2).describe("First and last grid in the other direction, e.g. ['1','5']"),
      })).min(1).describe("One entry per partial plan"),
      parentViewId: z.number().optional().describe("Parent plan view ID (default: the active view)"),
      offset: z.number().optional().default(1000).describe("Margin beyond the grids in mm (default: 1000)"),
      scale: z.number().int().positive().optional().describe("View scale, 50 = 1:50 (default: same as parent)"),
      viewTemplateId: z.number().optional().describe("View template ID to apply"),
    },
    async (args) => {
      try {
        const response = await withRevitConnection((revitClient) =>
          revitClient.sendCommand("create_partial_plans", args));
        return rawToolResponse("create_partial_plans", response);
      } catch (error) {
        return rawToolError("create_partial_plans", `Create partial plans failed: ${errorMessage(error)}`);
      }
    }
  );
}
