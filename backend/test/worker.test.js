import { test } from "node:test";
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import worker from "../src/index.js";
import { hardwareClass, isProven, summarize } from "../src/logic.js";

/** A D1 stand-in: records what is written and answers reads with the rows it was given. */
function fakeEnv(rows = []) {
  const written = [];
  const env = {
    written,
    DB: {
      prepare(sql) {
        return {
          bind: (...values) => ({
            sql, values,
            all: async () => ({ results: rows }),
          }),
          all: async () => ({ results: rows })
        };
      },
      batch: async (items) => { written.push(...items.map((item) => item.values)); },
    },
  };
  return env;
}

const valid = {
  cpu: "AMD Ryzen 5 7600X", gpu: "NVIDIA GeForce RTX 4070", ramGb: 32, ramMts: 6000, windowsBuild: "26200", month: "2026-11",
  tweaks: ["power-plan"], group: "Energia", game: "Counter-Strike 2", verdict: "RealGain",
  averageFpsChange: 3.2, onePercentLowChange: 4.1, ciLowPercent: 1.5, ciHighPercent: 6.8, appVersion: "1.3.0",
};
const post = (body, headers = {}) => new Request("https://x.test/v1/results", { method: "POST", body: JSON.stringify(body), headers });

test("stores a valid result and never sees the client address", async () => {
  const env = fakeEnv();
  const response = await worker.fetch(post(valid, { "cf-connecting-ip": "203.0.113.9" }), env);
  assert.equal(response.status, 201);
  assert.equal(env.written.length, 1);
  assert.ok(!JSON.stringify(env.written).includes("203.0.113.9"));
});

test("refuses bad bodies, extra fields and oversized posts", async () => {
  const env = fakeEnv();
  assert.equal((await worker.fetch(post({ ...valid, email: "a@b.c" }), env)).status, 400);
  assert.equal((await worker.fetch(new Request("https://x.test/v1/results", { method: "POST", body: "{" }), env)).status, 400);
  assert.equal((await worker.fetch(post(valid, { "content-length": "5000" }), env)).status, 413);
  assert.equal(env.written.length, 0);
  assert.equal((await worker.fetch(new Request("https://x.test/nada"), env)).status, 404);
});

test("does not expose the retired beta-report receiver", async () => {
  const response = await worker.fetch(new Request("https://x.test/v1/beta-report", {
    method: "POST", body: JSON.stringify({ action: "report" })
  }), fakeEnv());
  assert.equal(response.status, 404);
});

test("evidence needs cpu and gpu and returns aggregates with the worse count", async () => {
  const rows = Array.from({ length: 5 }, (_, i) => ({ tweak: "power-plan", change: 2 + i, verdict: i === 0 ? "Worse" : "RealGain" }));
  const env = fakeEnv(rows);
  assert.equal((await worker.fetch(new Request("https://x.test/v1/evidence"), env)).status, 400);
  const response = await worker.fetch(new Request("https://x.test/v1/evidence?cpu=AMD&gpu=NVIDIA"), env);
  const [item] = await response.json();
  assert.equal(item.samples, 5);
  assert.equal(item.worse, 1);
  assert.match(response.headers.get("cache-control"), /public/);
});

test("a tweak with one worse run is not promoted, however many good ones there are", () => {
  const good = Array.from({ length: 40 }, (_, i) => ({ tweak: "t", change: 4 + (i % 3), verdict: "RealGain" }));
  assert.equal(isProven(summarize(good.map((row) => ({ ...row, cpu: "AMD Ryzen", gpu: "NVIDIA RTX" })))[0].tweaks[0]), true);
  const mixed = [...good, { tweak: "t", change: 5, verdict: "Worse" }];
  assert.equal(summarize(mixed.map((row) => ({ ...row, cpu: "AMD Ryzen", gpu: "NVIDIA RTX" })))[0].tweaks[0].proven, false);
});

test("hardware classes are coarse vendor pairs", () => {
  assert.equal(hardwareClass("AMD Ryzen 5 7600X", "NVIDIA GeForce RTX 4070"), "AMD CPU + NVIDIA GPU");
  assert.equal(hardwareClass("Intel Core i5-13400F", "AMD Radeon RX 7800 XT"), "Intel CPU + AMD GPU");
  assert.equal(hardwareClass("Snapdragon X Elite", "Intel Arc A750"), "Qualcomm CPU + Intel GPU");
  assert.equal(hardwareClass("desconhecido", "desconhecido"), "Outro CPU + Outro GPU");
});

test("the public summary groups by class and hides tweaks with fewer than 3 results", async () => {
  const rows = [
    ...Array.from({ length: 3 }, (_, i) => ({ cpu: "AMD Ryzen 5", gpu: "NVIDIA RTX 4070", tweak: "a", change: 1 + i, verdict: "RealGain" })),
    { cpu: "AMD Ryzen 7", gpu: "NVIDIA RTX 4080", tweak: "rare", change: 1, verdict: "RealGain" },
    ...Array.from({ length: 3 }, (_, i) => ({ cpu: "Intel Core i5", gpu: "Intel Arc A750", tweak: "b", change: 2 + i, verdict: "RealGain" })),
  ];
  const response = await worker.fetch(new Request("https://x.test/v1/summary"), fakeEnv(rows));
  const body = await response.json();
  assert.deepEqual(body.map((entry) => entry.class), ["AMD CPU + NVIDIA GPU", "Intel CPU + Intel GPU"]);
  assert.deepEqual(body[0].tweaks.map((item) => item.tweak), ["a"]);
  const serialized = JSON.stringify(body);
  assert.ok(!serialized.includes("Ryzen") && !serialized.includes("4070"), "the panel carries classes, never models");
});

test("the public page loads nothing from the internet and writes with textContent only", () => {
  const html = readFileSync(new URL("../public/index.html", import.meta.url), "utf8");
  assert.ok(!/https?:\/\//.test(html));
  assert.ok(!html.includes("innerHTML"));
  assert.match(html, /fetch\("v1\/summary"\)/);
});
