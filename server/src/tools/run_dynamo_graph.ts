import { readFileSync } from "fs";
import { errorMessage } from "../utils/errorUtils.js";
import { z } from "zod";
import { McpServer } from "@modelcontextprotocol/sdk/server/mcp.js";
import { withRevitConnection } from "../utils/ConnectionManager.js";
import { rawToolResponse, rawToolError } from "../utils/compactTool.js";
import { resolveInputs } from "../utils/dynamoGraph.js";

export function registerRunDynamoGraphTool(server: McpServer) {
  server.tool(
    "run_dynamo_graph",
    "Run a Dynamo graph (.dyn) on the active document without opening the Dynamo window. Returns node problems and the values at the end of the graph.",
    {
      path: z.string().describe("Full path of the .dyn file"),
      inputs: z.record(z.union([z.string(), z.number(), z.boolean()])).optional().default({})
        .describe("Input values by node name or node ID. The file itself is not changed."),
    },
    async (args) => {
      try {
        const nodeValues = resolveInputs(JSON.parse(readFileSync(args.path, "utf-8").replace(/^\uFEFF/, "")), args.inputs);
        const response = await withRevitConnection((revitClient) =>
          revitClient.sendCommand("run_dynamo_graph", { path: args.path, nodeValues }), 900000);
        return rawToolResponse("run_dynamo_graph", response);
      } catch (error) {
        return rawToolError("run_dynamo_graph", `run_dynamo_graph failed: ${errorMessage(error)}`);
      }
    }
  );
}
