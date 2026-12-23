import { randomUUID } from "crypto";
import { mkdirSync, readdirSync, rmSync, statSync, writeFileSync } from "fs";
import { tmpdir } from "os";
import { join } from "path";

/**
 * Global response compactor utility for MCP server.
 * Reduces token usage in tool responses by stripping empty values,
 * sending lists as tables, and limiting the size of large responses.
 */

/**
 * Strip null, undefined, empty string, and empty array values from an object recursively.
 * Reduces JSON size significantly for sparse Revit data.
 * Does not strip 0 or false (they are valid values).
 */
function stripEmpty(obj: any): any {
  if (obj === null || obj === undefined) return undefined;
  if (Array.isArray(obj)) {
    const cleaned = obj
      .map((item) => stripEmpty(item))
      .filter((item) => item !== undefined);
    return cleaned;
  }
  if (typeof obj === "object" && obj !== null) {
    const result: Record<string, any> = {};
    for (const key of Object.keys(obj)) {
      const value = obj[key];
      // Skip null, undefined, empty string, empty arrays
      if (value === null || value === undefined) continue;
      if (value === "") continue;
      if (Array.isArray(value) && value.length === 0) continue;
      const cleaned = stripEmpty(value);
      if (cleaned !== undefined) {
        result[key] = cleaned;
      }
    }
    return Object.keys(result).length > 0 ? result : undefined;
  }
  return obj;
}

/**
 * Check if an array contains only primitive values (strings, numbers, booleans).
 */
function isPrimitiveArray(arr: any[]): boolean {
  return arr.every(
    (item) =>
      typeof item === "string" ||
      typeof item === "number" ||
      typeof item === "boolean"
  );
}

/**
 * Compact mode: replace data arrays with summary counts.
 * e.g., { elements: [{...}, {...}] } -> { elements: "50 items", elementCount: 50 }
 * Keeps primitive arrays and small arrays (< 5 items) intact.
 */
function compactSummary(obj: any): any {
  if (obj === null || obj === undefined) return obj;
  if (Array.isArray(obj)) {
    return obj.map((item) => compactSummary(item));
  }
  if (typeof obj === "object" && obj !== null) {
    const result: Record<string, any> = {};
    for (const key of Object.keys(obj)) {
      const value = obj[key];
      if (Array.isArray(value)) {
        // Keep small arrays and primitive arrays intact
        if (value.length < 5 || isPrimitiveArray(value)) {
          result[key] = value.map((item) => compactSummary(item));
        } else {
          // Replace with summary
          result[key] = `${value.length} items`;
          result[`${key}Count`] = value.length;
        }
      } else {
        result[key] = compactSummary(value);
      }
    }
    return result;
  }
  return obj;
}

/**
 * Turn arrays of similar objects into { columns, rows } so keys are sent once,
 * and keep only the first maxItems of each array, saying how many were left out.
 */
function pack(value: any, maxItems: number): any {
  if (typeof value === "string") {
    const max = maxItems === Infinity ? Infinity : maxItems >= 100 ? 4000 : 1000;
    return value.length > max ? `${value.slice(0, max)}... (${value.length - max} more characters)` : value;
  }
  if (value === null || typeof value !== "object") return value;
  if (!Array.isArray(value)) {
    return Object.fromEntries(Object.entries(value).map(([k, v]) => [k, pack(v, maxItems)]));
  }

  const items = value.slice(0, maxItems).map((item) => pack(item, maxItems));
  const omitted = value.length - items.length;
  if (items.length >= 5 && items.every((i) => i !== null && typeof i === "object" && !Array.isArray(i))) {
    const columns = [...new Set(items.flatMap((i) => Object.keys(i)))];
    const table = { columns, rows: items.map((i) => columns.map((c) => i[c] ?? null)) };
    if (JSON.stringify(table).length < JSON.stringify(items).length) {
      return omitted > 0 ? { ...table, omittedRows: omitted } : table;
    }
  }
  return omitted > 0 ? [...items, `... ${omitted} more items`] : items;
}

export const MAX_RESPONSE_CHARS = 20000; // about 5,000 tokens
const RESULT_DIR = join(tmpdir(), "mcp-revit-results");
const KEEP_MS = 7 * 24 * 60 * 60 * 1000;

function saveFullResult(toolName: string, json: string): string {
  mkdirSync(RESULT_DIR, { recursive: true });
  for (const name of readdirSync(RESULT_DIR)) {
    const old = join(RESULT_DIR, name);
    try {
      if (Date.now() - statSync(old).mtimeMs > KEEP_MS) rmSync(old);
    } catch {
      // Another server process removed it, or it is open elsewhere.
    }
  }
  const file = join(RESULT_DIR, `${toolName}-${randomUUID()}.json`);
  writeFileSync(file, json);
  return file;
}

/**
 * Serialize a tool response. A response over the limit is cut to a preview,
 * and the complete JSON is saved to a file named in the preview.
 */
export function serializeResponse(toolName: string, response: any): string {
  const json = JSON.stringify(response) ?? "null";
  const data = JSON.parse(json);
  const full = JSON.stringify(pack(data, Infinity));
  if (full.length <= MAX_RESPONSE_CHARS) return full;

  let file: string;
  try {
    file = saveFullResult(toolName, json);
  } catch (e) {
    console.error("[responseCompactor] Could not save the full result, sending all of it:", e);
    return full;
  }

  let text = "";
  for (const maxItems of [500, 200, 100, 50, 20, 10, 5]) {
    text = JSON.stringify({
      _preview: `Incomplete: the result was too large. Full JSON: ${file}. Read only the part you need, or narrow the request.`,
      result: pack(data, maxItems),
    });
    if (text.length <= MAX_RESPONSE_CHARS) break;
  }
  return text;
}

/**
 * Strip empty values, and in compact mode replace data arrays with counts.
 */
export function compactResponse(response: any, compact: boolean = false): any {
  const result = stripEmpty(response);
  return compact ? compactSummary(result) : result;
}
