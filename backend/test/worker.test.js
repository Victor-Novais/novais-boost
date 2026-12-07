import { test } from "node:test";
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import worker from "../src/index.js";
import { hardwareClass, isProven, summarize } from "../src/logic.js";
const runReport = JSON.parse(readFileSync(new URL("../../tests/NovaisBoost.Tests/Fixtures/run-report.json", import.meta.url), "utf8"));

/** A D1 stand-in: records what is written and answers reads with the rows it was given. */
function fakeEnv(rows = []) {
  const written = [];
  const statements = [];
  const betaReports = [];
  const env = {
    written, statements, betaReports, BETA_CODE: "example-beta-code-only",
    DB: {
      prepare(sql) {
        statements.push(sql);
        return {
          bind: (...values) => ({
            sql, values,
            all: async () => ({ results: rows }),
            run: async () => {
              if (sql.startsWith("INSERT INTO beta_reports")) {
                const [installationId, pcName, runId, createdAt, reportJson, countId, start, end, limit] = values;
                const count = betaReports.filter((row) => row[0] === countId && row[3] >= start && row[3] < end).length;
                if (count >= limit) return { meta: { changes: 0 } };
                betaReports.push([installationId, pcName, runId, createdAt, reportJson]);
                return { meta: { changes: 1 } };
              }
              if (sql.startsWith("DELETE FROM beta_reports")) {
                const before = betaReports.length;
                for (let index = betaReports.length - 1; index >= 0; index--)
                  if (betaReports[index][0] === values[0]) betaReports.splice(index, 1);
                return { meta: { changes: before - betaReports.length } };
              }
              throw new Error(`Unexpected D1 statement: ${sql}`);
            }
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
const betaPost = (body, headers = {}) => new Request("https://x.test/v1/beta-report", {
  method: "POST", body: JSON.stringify(body), headers: { "content-type": "application/json", ...headers }
});
const betaRequest = (report = runReport) => ({
  action: "report", schemaVersion: 1, installationId: report.identification.installationId,
  pcName: report.identification.pcName, code: "example-beta-code-only", report
});

test("stores a valid result and never sees the client address", async () => {
  const env = fakeEnv();
  const response = await worker.fetch(post(valid, { "cf-connecting-ip": "203.0.113.9" }), env);
  assert.equal(response.status, 201);
  assert.equal(env.written.length, 1);
  assert.ok(!JSON.stringify(env.written).includes("203.0.113.9"));
});

test("stores the exact validated beta report in D1 without the invitation code or client address", async () => {
  const env = fakeEnv();
  const response = await worker.fetch(betaPost(betaRequest(), { "cf-connecting-ip": "203.0.113.9" }), env);
  assert.equal(response.status, 201);
  assert.deepEqual(await response.json(), { ok: true, runId: runReport.identification.startedAt });
  assert.equal(env.betaReports.length, 1);
  assert.equal(env.betaReports[0][0], runReport.identification.installationId.toLowerCase());
  assert.equal(env.betaReports[0][1], runReport.identification.pcName);
  assert.deepEqual(JSON.parse(env.betaReports[0][4]), runReport);
  assert.ok(!JSON.stringify(env.betaReports).includes(env.BETA_CODE));
  assert.ok(!JSON.stringify(env.betaReports).includes("203.0.113.9"));
});

test("validates beta code, exact envelope, schema, consent, and the 256 KiB body limit", async () => {
  const env = fakeEnv();
  assert.equal((await worker.fetch(betaPost({ ...betaRequest(), code: "wrong" }), env)).status, 400);
  assert.equal((await worker.fetch(betaPost({ ...betaRequest(), extra: true }), env)).status, 400);
  assert.equal((await worker.fetch(betaPost({ ...betaRequest(), report: { ...runReport, schemaVersion: 2 } }), env)).status, 400);
  assert.equal((await worker.fetch(betaPost({ ...betaRequest(), report: {
    ...runReport, consent: { ...runReport.consent, userConsentGiven: false }
  } }), env)).status, 400);
  assert.equal((await worker.fetch(new Request("https://x.test/v1/beta-report", { method: "POST", body: "{" }), env)).status, 400);
  assert.equal((await worker.fetch(new Request("https://x.test/v1/beta-report", {
    method: "POST", body: " ".repeat(256 * 1024 + 1)
  }), env)).status, 413);
  assert.equal(env.betaReports.length, 0);
});

test("caps accepted beta reports at twenty per installation per UTC day", async () => {
  const env = fakeEnv();
  for (let index = 0; index < 20; index++)
    assert.equal((await worker.fetch(betaPost(betaRequest()), env)).status, 201);
  const limited = await worker.fetch(betaPost(betaRequest()), env);
  assert.equal(limited.status, 429);
  assert.deepEqual(await limited.json(), { ok: false, error: "daily_limit_reached" });
  assert.equal(env.betaReports.length, 20);
});

test("deletes beta reports only for the requested installation ID", async () => {
  const env = fakeEnv();
  const firstId = runReport.identification.installationId.toLowerCase();
  const secondReport = structuredClone(runReport);
  secondReport.identification.installationId = "22222222-2222-4222-8222-222222222222";
  secondReport.identification.pcName = "Segundo PC";
  assert.equal((await worker.fetch(betaPost(betaRequest()), env)).status, 201);
  assert.equal((await worker.fetch(betaPost(betaRequest(secondReport)), env)).status, 201);

  const response = await worker.fetch(betaPost({ action: "delete", installationId: firstId, code: env.BETA_CODE }), env);
  assert.deepEqual(await response.json(), { ok: true, deleted: true });
  assert.equal(env.betaReports.length, 1);
  assert.equal(env.betaReports[0][0], secondReport.identification.installationId);
  assert.equal((await worker.fetch(betaPost({ action: "delete", installationId: "bad", code: env.BETA_CODE }), env)).status, 400);
});

test("refuses bad bodies, extra fields and oversized posts", async () => {
  const env = fakeEnv();
  assert.equal((await worker.fetch(post({ ...valid, email: "a@b.c" }), env)).status, 400);
  assert.equal((await worker.fetch(new Request("https://x.test/v1/results", { method: "POST", body: "{" }), env)).status, 400);
  assert.equal((await worker.fetch(post(valid, { "content-length": "5000" }), env)).status, 413);
  assert.equal(env.written.length, 0);
  assert.equal((await worker.fetch(new Request("https://x.test/nada"), env)).status, 404);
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
