import { errorMessage } from "../utils/errorUtils.js";
import { z } from "zod";
import { McpServer } from "@modelcontextprotocol/sdk/server/mcp.js";
import { withRevitConnection } from "../utils/ConnectionManager.js";
import { rawToolResponse, rawToolError } from "../utils/compactTool.js";

export function registerManageDocumentsTool(server: McpServer) {
  server.tool(
    "manage_documents",
    "List, open, activate, save, save as or close Revit documents. Never overwrites another file, and refuses to save a file from an older Revit version in place, or into a folder listed in the REVIT_MCP_PROTECTED_PATHS environment variable (separated by ;).",
    {
      action: z.enum(["list", "open", "activate", "save", "save_as", "close"])
        .describe("save and save_as work on the active document; close cannot close the active one"),
      path: z.string().optional()
        .describe("Full path (open, save_as), or path or title of an open document (activate, close)"),
      detach: z.boolean().optional().default(true)
        .describe("open: detach a workshared model from its central file (default: true)"),
      discardChanges: z.boolean().optional().default(false)
        .describe("close: throw away unsaved changes"),
    },
    async (args) => {
      try {
        // Opening a large model from an older version can take many minutes.
        const response = await withRevitConnection((revitClient) =>
          revitClient.sendCommand("manage_documents", args), 900000);
        return rawToolResponse("manage_documents", response);
      } catch (error) {
        return rawToolError("manage_documents", `manage_documents failed: ${errorMessage(error)}`);
      }
    }
  );
}
