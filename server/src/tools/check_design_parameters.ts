import { errorMessage } from "../utils/errorUtils.js";
import { z } from "zod";
import { McpServer } from "@modelcontextprotocol/sdk/server/mcp.js";
import { withRevitConnection } from "../utils/ConnectionManager.js";
import { rawToolResponse, rawToolError } from "../utils/compactTool.js";

export function registerCheckDesignParametersTool(server: McpServer) {
  server.tool(
    "check_design_parameters",
    "Check element parameters against design rules you give, e.g. minimum beam width, slab thickness, h >= L/16, or allowed concrete grades. Elements that fail are selected in Revit. This checks modelled values only, it is not a strength analysis.",
    {
      rules: z.array(z.object({
        name: z.string().describe("What is required and where it comes from, e.g. 'b >= 250 mm, SNI 2847'"),
        category: z.string().describe("e.g. OST_StructuralFraming, OST_StructuralColumns, OST_Floors, OST_StructuralFoundation"),
        typeContains: z.string().optional().describe("Only types whose name contains this text"),
        parameter: z.string().describe("Parameter name as in Revit, or a BuiltInParameter name. Instance first, then type."),
        relativeTo: z.string().optional().describe("Compare the ratio parameter / this parameter, e.g. h relative to Length"),
        unit: z.enum(["mm", "cm", "m", "mm2", "cm2", "m2", "m3", "deg", "MPa", "kN"]).optional()
          .describe("Unit of min and max. Required for measured values unless relativeTo is used."),
        min: z.number().optional(),
        max: z.number().optional(),
        oneOf: z.array(z.string()).optional().describe("Allowed texts. Without min, max and oneOf the value only has to be filled in."),
      })).min(1),
    },
    async (args) => {
      try {
        const response = await withRevitConnection((revitClient) =>
          revitClient.sendCommand("check_design_parameters", args), 300000);
        return rawToolResponse("check_design_parameters", response);
      } catch (error) {
        return rawToolError("check_design_parameters", `check_design_parameters failed: ${errorMessage(error)}`);
      }
    }
  );
}
