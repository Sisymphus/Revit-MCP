import { readFileSync } from "fs";
import { errorMessage } from "../utils/errorUtils.js";
import { z } from "zod";
import { McpServer } from "@modelcontextprotocol/sdk/server/mcp.js";
import { rawToolResponse, rawToolError } from "../utils/compactTool.js";
import { describeGraph } from "../utils/dynamoGraph.js";

export function registerInspectDynamoGraphTool(server: McpServer) {
  server.tool(
    "inspect_dynamo_graph",
    "Read a Dynamo graph (.dyn): its nodes, input values and Python code. Does not need Revit.",
    {
      path: z.string().describe("Full path of the .dyn file"),
    },
    async (args) => {
      try {
        const graph = JSON.parse(readFileSync(args.path, "utf-8").replace(/^\uFEFF/, ""));
        const response = { name: graph.Name, version: graph.View?.Dynamo?.Version, nodes: describeGraph(graph) };
        return rawToolResponse("inspect_dynamo_graph", response);
      } catch (error) {
        return rawToolError("inspect_dynamo_graph", `inspect_dynamo_graph failed: ${errorMessage(error)}`);
      }
    }
  );
}
