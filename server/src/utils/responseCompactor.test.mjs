import assert from "node:assert/strict";
import { readFileSync, rmSync } from "node:fs";
import { test } from "node:test";
import { MAX_RESPONSE_CHARS, compactResponse, serializeResponse } from "./responseCompactor.ts";

const elements = (n) =>
  Array.from({ length: n }, (_, i) => ({ elementId: i, name: `Column ${i}`, category: "Structural Columns", level: "" }));

test("small lists become tables without losing values", () => {
  const { elements: t } = JSON.parse(serializeResponse("t", { elements: elements(50) }));
  assert.deepEqual(t.rows.map((r) => Object.fromEntries(r.map((v, i) => [t.columns[i], v]))), elements(50));
});

test("large results are cut, say so, and are saved in full", () => {
  const input = { elements: elements(5000), total: 5000 };
  const text = serializeResponse("t", input);
  assert.ok(text.length <= MAX_RESPONSE_CHARS);
  const { _preview, result } = JSON.parse(text);
  assert.equal(result.elements.rows.length + result.elements.omittedRows, 5000);
  const file = _preview.match(/Full JSON: (.+\.json)\./)[1];
  assert.deepEqual(JSON.parse(readFileSync(file, "utf-8")), input);
  rmSync(file);
});

test("long text is cut", () => {
  const text = serializeResponse("t", { csv: "a,b\n".repeat(20000) });
  assert.ok(text.length <= MAX_RESPONSE_CHARS);
  rmSync(JSON.parse(text)._preview.match(/Full JSON: (.+\.json)\./)[1]);
});

test("odd values and compact mode", () => {
  assert.equal(serializeResponse("t", undefined), "null");
  assert.equal(serializeResponse("t", { ids: [1, 2, 3], ok: false }), '{"ids":[1,2,3],"ok":false}');
  assert.equal(compactResponse({ elements: elements(50) }, true).elementsCount, 50);
});
