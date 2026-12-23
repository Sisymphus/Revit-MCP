import { readFileSync } from "fs";
import { randomUUID } from "crypto";
import { errorMessage } from "../utils/errorUtils.js";
import { z } from "zod";
import { McpServer } from "@modelcontextprotocol/sdk/server/mcp.js";
import { withRevitConnection } from "../utils/ConnectionManager.js";
import { rawToolResponse, rawToolError } from "../utils/compactTool.js";
import { resolveInputs } from "../utils/dynamoGraph.js";

// Long graphs outlive the MCP client's request timeout (~60 s), so a run becomes a job the caller polls.
type Job = { path: string; started: number; done: boolean; response?: any; error?: string };
const jobs = new Map<string, Job>();
const MAX_JOBS = 20;

const sleep = (ms: number) => new Promise((r) => setTimeout(r, ms));

async function waitFor(job: Job, seconds: number) {
  const until = Date.now() + seconds * 1000;
  while (!job.done && Date.now() < until) await sleep(250);
}

function report(id: string, job: Job) {
  const elapsed = Math.round((Date.now() - job.started) / 1000);
  if (!job.done)
    return rawToolResponse("run_dynamo_graph", {
      jobId: id, status: "running", elapsedSeconds: elapsed,
      hint: "Revit is still running the graph. Call run_dynamo_graph again with this jobId to wait for the result.",
    });
  if (job.error !== undefined) return rawToolError("run_dynamo_graph", `run_dynamo_graph failed after ${elapsed}s: ${job.error}`);
  return rawToolResponse("run_dynamo_graph", { jobId: id, status: "done", elapsedSeconds: elapsed, result: job.response });
}

export function registerRunDynamoGraphTool(server: McpServer) {
  server.tool(
    "run_dynamo_graph",
    "Run a Dynamo graph (.dyn) on the active document without opening the Dynamo window. Returns node problems and the values at the end of the graph. A graph still running after waitSeconds returns a jobId; call again with only jobId to wait for and get its result.",
    {
      path: z.string().optional().describe("Full path of the .dyn file (to start a run)"),
      inputs: z.record(z.union([z.string(), z.number(), z.boolean()])).optional().default({})
        .describe("Input values by node name or node ID. The file itself is not changed."),
      jobId: z.string().optional().describe("Id of a run started earlier: returns its status or result instead of starting a new run"),
      waitSeconds: z.number().min(0).max(50).optional().default(40)
        .describe("How long to wait for the result before returning the jobId (keep under the client's request timeout)"),
    },
    async (args) => {
      try {
        if (args.jobId) {
          const job = jobs.get(args.jobId);
          if (!job) return rawToolError("run_dynamo_graph", `Unknown jobId ${args.jobId} (the MCP server may have restarted)`);
          await waitFor(job, args.waitSeconds);
          return report(args.jobId, job);
        }
        if (!args.path) return rawToolError("run_dynamo_graph", "Give path to start a run, or jobId to check one");
        const running = [...jobs.entries()].find(([, j]) => !j.done);
        if (running)
          return rawToolError("run_dynamo_graph", `Job ${running[0]} (${running[1].path}) is still running; Revit runs one graph at a time. Poll it with jobId first.`);
        const nodeValues = resolveInputs(JSON.parse(readFileSync(args.path, "utf-8").replace(/^\uFEFF/, "")), args.inputs);
        const id = randomUUID().slice(0, 8);
        const job: Job = { path: args.path, started: Date.now(), done: false };
        if (jobs.size >= MAX_JOBS) jobs.delete(jobs.keys().next().value!);
        jobs.set(id, job);
        withRevitConnection((revitClient) =>
          revitClient.sendCommand("run_dynamo_graph", { path: args.path, nodeValues }), 4 * 3600 * 1000)
          .then((r) => { job.response = r; })
          .catch((e) => { job.error = errorMessage(e); })
          .finally(() => { job.done = true; });
        await waitFor(job, args.waitSeconds);
        return report(id, job);
      } catch (error) {
        return rawToolError("run_dynamo_graph", `run_dynamo_graph failed: ${errorMessage(error)}`);
      }
    }
  );
}
