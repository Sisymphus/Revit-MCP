import { compactResponse, serializeResponse } from "./responseCompactor.js";
import { logTokenUsage } from "./tokenLogger.js";

/**
 * Standard tool response wrapper with compaction and token logging.
 * Use in place of the raw JSON.stringify return in every tool.
 */
export function toolResponse(toolName: string, response: any, args?: { compact?: boolean }) {
  const text = serializeResponse(toolName, compactResponse(response, args?.compact));
  logTokenUsage(toolName, text, false);
  return {
    content: [{ type: "text" as const, text }],
  };
}

export function toolError(toolName: string, message: string) {
  logTokenUsage(toolName, message, true);
  return {
    content: [{ type: "text" as const, text: message }],
    isError: true,
  };
}

/**
 * Same as toolResponse, but keeps empty values.
 * Logs token usage and returns the standard MCP response format.
 */
export function rawToolResponse(toolName: string, response: any) {
  const text = serializeResponse(toolName, response);
  logTokenUsage(toolName, text, false);
  return {
    content: [{ type: "text" as const, text }],
  };
}

export function rawToolError(toolName: string, message: string) {
  logTokenUsage(toolName, message, true);
  return {
    content: [{ type: "text" as const, text: message }],
    isError: true,
  };
}
