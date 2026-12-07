// Cloudflare Worker: POST /v1/results, GET /v1/evidence?cpu=&gpu=. Data in D1 (binding DB). The client IP is never stored.
import { aggregate, summarize, validateResult } from "./logic.js";

const JSON_HEADERS = { "content-type": "application/json; charset=utf-8", "cache-control": "no-store" };
const json = (status, body) => new Response(JSON.stringify(body), { status, headers: JSON_HEADERS });

export default {
  async fetch(request, env) {
    const url = new URL(request.url);
    if (request.method === "POST" && url.pathname === "/v1/results") {
      if (Number(request.headers.get("content-length") ?? 0) > 4096) return json(413, { error: "corpo grande demais" });
      let body;
      try {
        body = await request.json();
      } catch {
        return json(400, { error: "JSON inválido" });
      }
      const check = validateResult(body);
      if (!check.ok) return json(400, { error: check.error });
      const insert = env.DB.prepare(
        "INSERT INTO results (cpu, gpu, ram_gb, ram_mts, windows_build, month, tweak, grp, game, verdict, " +
        "average_fps_change, one_percent_low_change, ci_low, ci_high, app_version) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)");
      await env.DB.batch(check.rows.map((row) => insert.bind(...row)));
      return json(201, { stored: check.rows.length });
    }
    if (request.method === "POST" && url.pathname === "/v1/beta-report")
      return receiveBetaReport(request, env);
    if (request.method === "GET" && url.pathname === "/v1/evidence") {
      const cpu = url.searchParams.get("cpu") ?? "";
      const gpu = url.searchParams.get("gpu") ?? "";
      if (!cpu || !gpu || cpu.length > 60 || gpu.length > 60) return json(400, { error: "informe cpu e gpu" });
      const { results } = await env.DB.prepare(
        "SELECT tweak, one_percent_low_change AS change, verdict FROM results WHERE cpu = ? AND gpu = ? LIMIT 50000").bind(cpu, gpu).all();
      return new Response(JSON.stringify(aggregate(results)), { status: 200, headers: { ...JSON_HEADERS, "cache-control": "public, max-age=3600" } });
    }
    if (request.method === "GET" && url.pathname === "/v1/summary") {
      const { results } = await env.DB.prepare(
        "SELECT cpu, gpu, tweak, one_percent_low_change AS change, verdict FROM results LIMIT 200000").all();
      return new Response(JSON.stringify(summarize(results)), { status: 200, headers: { ...JSON_HEADERS, "cache-control": "public, max-age=3600" } });
    }
    return json(404, { error: "não encontrado" });
  },
};

const BETA_MAX_BYTES = 256 * 1024;
const BETA_DAILY_LIMIT = 20;
const REPORT_KEYS = ["schemaVersion", "identification", "hardwareAndSystem", "diagnosisBefore", "plan", "protection",
  "tweakResults", "repairs", "diagnosisAfter", "measurement", "errorsAndWarnings", "testerOpinion", "consent"];

async function receiveBetaReport(request, env) {
  let bytes;
  try {
    bytes = await request.arrayBuffer();
  } catch {
    return json(400, { ok: false, error: "invalid_request" });
  }
  if (bytes.byteLength > BETA_MAX_BYTES) return json(413, { ok: false, error: "payload_too_large" });

  let body;
  try {
    body = JSON.parse(new TextDecoder().decode(bytes));
  } catch {
    return json(400, { ok: false, error: "invalid_json" });
  }

  if (typeof env.BETA_CODE !== "string" || !/^[A-Za-z0-9_-]{1,128}$/.test(env.BETA_CODE))
    return json(503, { ok: false, error: "receiver_not_configured" });
  if (!isPlainObject(body) || !constantTimeEquals(body.code, env.BETA_CODE))
    return json(400, { ok: false, error: "invalid_request" });

  if (body.action === "delete") {
    if (!hasExactKeys(body, ["action", "installationId", "code"]) || !isGuid(body.installationId))
      return json(400, { ok: false, error: "invalid_request" });
    try {
      await env.DB.prepare("DELETE FROM beta_reports WHERE installation_id = ?")
        .bind(body.installationId.toLowerCase()).run();
      return json(200, { ok: true, deleted: true });
    } catch {
      return json(500, { ok: false, error: "receiver_error" });
    }
  }

  if (body.action !== "report" || !hasExactKeys(body,
    ["action", "schemaVersion", "installationId", "pcName", "code", "report"]) || body.schemaVersion !== 1)
    return json(400, { ok: false, error: "invalid_request" });
  const validation = validateBetaReport(body);
  if (!validation.ok) return json(400, { ok: false, error: validation.error });

  const now = new Date();
  const createdAt = now.toISOString();
  const startOfDay = `${createdAt.slice(0, 10)}T00:00:00.000Z`;
  const nextDay = new Date(startOfDay);
  nextDay.setUTCDate(nextDay.getUTCDate() + 1);
  try {
    const stored = await env.DB.prepare(
      "INSERT INTO beta_reports (installation_id, pc_name, run_id, created_at, report_json) " +
      "SELECT ?, ?, ?, ?, ? WHERE (SELECT COUNT(*) FROM beta_reports " +
      "WHERE installation_id = ? AND created_at >= ? AND created_at < ?) < ?")
      .bind(body.installationId.toLowerCase(), body.pcName, body.report.identification.startedAt, createdAt,
        JSON.stringify(body.report), body.installationId.toLowerCase(), startOfDay, nextDay.toISOString(), BETA_DAILY_LIMIT)
      .run();
    if (stored.meta?.changes !== 1) return json(429, { ok: false, error: "daily_limit_reached" });
    return json(201, { ok: true, runId: body.report.identification.startedAt });
  } catch {
    return json(500, { ok: false, error: "receiver_error" });
  }
}

function validateBetaReport(request) {
  if (!isGuid(request.installationId) || !isPcName(request.pcName) || !isPlainObject(request.report))
    return { ok: false, error: "invalid_report" };
  const report = request.report;
  if (!hasExactKeys(report, REPORT_KEYS) || report.schemaVersion !== 1 ||
      !REPORT_KEYS.slice(1).every((key) => key === "tweakResults" ? Array.isArray(report[key]) : isPlainObject(report[key])))
    return { ok: false, error: "invalid_report_schema" };

  const identity = report.identification;
  const hardware = report.hardwareAndSystem;
  const before = report.diagnosisBefore;
  const after = report.diagnosisAfter;
  const errors = report.errorsAndWarnings;
  if (identity.installationId !== request.installationId || identity.pcName !== request.pcName ||
      typeof identity.appVersion !== "string" || identity.appVersion.length < 1 || identity.appVersion.length > 20 ||
      typeof identity.startedAt !== "string" || !Number.isFinite(Date.parse(identity.startedAt)) ||
      !["simulation", "apply"].includes(identity.mode) || report.consent.userConsentGiven !== true ||
      ![hardware.gpus, hardware.storageDevices, hardware.displays, hardware.antiCheatsDetected,
        report.plan.included, report.plan.excluded, report.repairs.results,
        before.problems, before.keyMetrics, before.resolvedProblems, before.continuingProblems, before.newProblems,
        after.problems, after.keyMetrics, after.resolvedProblems, after.continuingProblems, after.newProblems,
        report.consent.dataSent, errors.errors, errors.warnings, errors.stageDurations].every(Array.isArray) ||
      !(report.measurement.abTest === null || isPlainObject(report.measurement.abTest)) || containsForbiddenKey(report))
    return { ok: false, error: "invalid_report" };
  return { ok: true };
}

function isGuid(value) {
  return typeof value === "string" && value !== "00000000-0000-0000-0000-000000000000" &&
    /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(value);
}

function isPcName(value) {
  return typeof value === "string" && value === value.trim() && Array.from(value).length >= 3 &&
    Array.from(value).length <= 40 && /^[\p{L}\p{N} -]+$/u.test(value);
}

function containsForbiddenKey(value) {
  if (Array.isArray(value)) return value.some(containsForbiddenKey);
  if (!isPlainObject(value)) return false;
  const forbidden = new Set(["machinename", "username", "email", "serial", "serialnumber", "mac", "macaddress", "ip", "ipaddress", "personalpath"]);
  return Object.keys(value).some((key) => {
    const normalized = key.toLowerCase().replace(/[^a-z]/g, "");
    return forbidden.has(normalized) || containsForbiddenKey(value[key]);
  });
}

function hasExactKeys(value, allowed) {
  const keys = Object.keys(value);
  return keys.length === allowed.length && keys.every((key) => allowed.includes(key));
}

function isPlainObject(value) {
  return value !== null && typeof value === "object" && !Array.isArray(value);
}

function constantTimeEquals(left, right) {
  if (typeof left !== "string" || typeof right !== "string") return false;
  let difference = left.length ^ right.length;
  const length = Math.max(left.length, right.length);
  for (let index = 0; index < length; index++) difference |= (left.charCodeAt(index) || 0) ^ (right.charCodeAt(index) || 0);
  return difference === 0;
}
