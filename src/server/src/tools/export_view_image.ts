import { errorMessage } from "../utils/errorUtils.js";
import { readFileSync, rmSync } from "fs";
import { dirname } from "path";
import { z } from "zod";
import { McpServer } from "@modelcontextprotocol/sdk/server/mcp.js";
import { withRevitConnection } from "../utils/ConnectionManager.js";
import { rawToolResponse, rawToolError } from "../utils/compactTool.js";

// Claude Desktop rejects tool results over about 1 MB, and base64 adds a third.
const MAX_BYTES = 700_000;

export function registerExportViewImageTool(server: McpServer) {
  server.tool(
    "export_view_image",
    "Render a view or sheet and return it as an image, to check layout visually without a screen capture.",
    {
      viewId: z.number().optional().describe("View or sheet ID (default: the active view)"),
      pixelSize: z.number().int().min(400).max(4000).optional().default(1600)
        .describe("Image width in pixels (default: 1600)"),
      highlightIds: z.array(z.number()).optional().default([])
        .describe("Elements to paint red in the image only, e.g. the changed.addedIds of an earlier result"),
    },
    async (args) => {
      try {
        const response = await withRevitConnection((revitClient) =>
          revitClient.sendCommand("export_view_image", args));
        const path = response?.Response?.path;
        if (!path) return rawToolResponse("export_view_image", response);

        const image = readFileSync(path);
        rmSync(dirname(path), { recursive: true, force: true });
        if (image.length > MAX_BYTES) {
          return rawToolError("export_view_image",
            `Image is ${Math.round(image.length / 1000)} kB, too large to return. Use a smaller pixelSize.`);
        }
        const { content } = rawToolResponse("export_view_image", { ...response.Response, path: undefined });
        return {
          content: [...content, { type: "image" as const, data: image.toString("base64"), mimeType: "image/png" }],
        };
      } catch (error) {
        return rawToolError("export_view_image", `Export view image failed: ${errorMessage(error)}`);
      }
    }
  );
}
