import { test } from "node:test";
import assert from "node:assert/strict";
import { trend } from "../src/metrics.ts";
test("empty, idle and live samples use a finite scale", () => {
  assert.equal(trend([]), "");
  assert.equal(trend([0]), "0,94");
  assert.equal(trend([1, 2, 0]), "0,49 250,4 500,94");
});
