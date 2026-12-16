import { test } from "node:test";
import assert from "node:assert/strict";
import { counts } from "../src/metrics.ts";
test("distinguishes completed rooms from live matches and lobbies", () => {
  assert.deepEqual(
    counts(
      ["COUNTDOWN", "COMPLETED", "READY", "IN_PROGRESS"].map((phase) => ({
        phase,
      })),
    ),
    { active: 1, lobbies: 2 },
  );
});
