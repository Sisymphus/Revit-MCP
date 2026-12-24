import { writeFileSync } from "fs";
import { basename, extname } from "path";
import { errorMessage } from "../utils/errorUtils.js";
import { z } from "zod";
import { McpServer } from "@modelcontextprotocol/sdk/server/mcp.js";
import { rawToolResponse, rawToolError } from "../utils/compactTool.js";
import { buildPythonGraph } from "../utils/dynamoGraph.js";

export function registerCreateDynamoGraphTool(server: McpServer) {
  server.tool(
    "create_dynamo_graph",
    "Create a Dynamo graph (.dyn) with a Python node and named input nodes wired to IN[0], IN[1], ... Existing files are never overwritten.",
    {
      path: z.string().regex(/\.dyn$/i, "must end in .dyn").describe("Full path of the new .dyn file"),
      pythonCode: z.string().describe("Python script. Assign the result to OUT."),
      inputs: z.array(z.object({
        name: z.string().describe("Label of the input node"),
        value: z.union([z.string(), z.number(), z.boolean()]).describe("Default value"),
      })).optional().default([]).describe("In the order of IN[0], IN[1], ..."),
      engine: z.enum(["CPython3", "PythonNet3", "IronPython2"]).optional().default("CPython3")
        .describe("Must be installed in Dynamo (default: CPython3, included with Revit 2023 to 2026)"),
    },
    async (args) => {
      try {
        const graph = buildPythonGraph(basename(args.path, extname(args.path)), args.pythonCode, args.engine, args.inputs);
        writeFileSync(args.path, JSON.stringify(graph, null, 2), { flag: "wx" });
        const response = { created: args.path };
        return rawToolResponse("create_dynamo_graph", response);
      } catch (error) {
        return rawToolError("create_dynamo_graph", `create_dynamo_graph failed: ${errorMessage(error)}`);
      }
    }
  );
}
