import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { test } from "node:test";
import { runInNewContext } from "node:vm";

const source = readFileSync(new URL("../Code.gs", import.meta.url), "utf8");
const fixture = JSON.parse(readFileSync(new URL("../../../tests/NovaisBoost.Tests/Fixtures/run-report.json", import.meta.url), "utf8"));
const betaCode = "example-beta-code-only";

function createReceiver() {
  let sequence = 0;
  const files = new Map();
  const folders = new Map();
  const documents = new Map();
  const spreadsheets = new Map();
  const properties = new Map([["BETA_CODE", betaCode]]);
  const iterator = (items) => {
    let index = 0;
    return { hasNext: () => index < items.length, next: () => items[index++] };
  };
  const makeId = () => `mock-${++sequence}`;

  class FakeFile {
    constructor(name, content = "", mimeType = "application/json", parent = null) {
      this.id = makeId();
      this.name = name;
      this.content = content;
      this.mimeType = mimeType;
      this.parent = parent;
      this.trashed = false;
      files.set(this.id, this);
      if (parent) parent.files.push(this);
    }
    getId() { return this.id; }
    getName() { return this.name; }
    getUrl() { return `https://docs.google.test/document/d/${this.id}/edit`; }
    moveTo(parent) {
      if (this.parent) this.parent.files = this.parent.files.filter((file) => file !== this);
      this.parent = parent;
      parent.files.push(this);
      return this;
    }
    setTrashed(value) { this.trashed = value; }
  }

  class FakeFolder {
    constructor(name, parent = null) {
      this.id = makeId();
      this.name = name;
      this.parent = parent;
      this.trashed = false;
      this.folders = [];
      this.files = [];
      folders.set(this.id, this);
      if (parent) parent.folders.push(this);
    }
    getId() { return this.id; }
    getName() { return this.name; }
    getFoldersByName(name) { return iterator(this.folders.filter((folder) => folder.name === name && !folder.trashed)); }
    getFilesByName(name) { return iterator(this.files.filter((file) => file.name === name && !file.trashed)); }
    createFolder(name) { return new FakeFolder(name, this); }
    createFile(name, content, mimeType) { return new FakeFile(name, content, mimeType, this); }
    setTrashed(value) { this.trashed = value; }
  }

  const rootFolders = [];
  const root = {
    files: [],
    getFoldersByName: (name) => iterator(rootFolders.filter((folder) => folder.name === name)),
    getFilesByName(name) { return iterator(this.files.filter((file) => file.name === name && !file.trashed)); },
    createFolder(name) {
      const folder = new FakeFolder(name);
      rootFolders.push(folder);
      return folder;
    }
  };

  function makeDocument(name) {
    const file = new FakeFile(name, "", "application/vnd.google-apps.document");
    const body = {
      paragraphs: [""],
      insertParagraph(index, text) { this.paragraphs.splice(index, 0, text); return text; },
      insertHorizontalRule(index) { this.paragraphs.splice(index, 0, "---"); return "---"; }
    };
    const document = {
      getId: () => file.getId(),
      getUrl: () => file.getUrl(),
      getBody: () => body,
      saveAndClose() {},
      body,
      file
    };
    documents.set(file.getId(), document);
    return document;
  }

  function makeSpreadsheet(name) {
    const file = new FakeFile(name, "", "application/vnd.google-apps.spreadsheet");
    const sheets = [];
    const makeSheet = (sheetName) => ({
      name: sheetName,
      rows: [],
      appendRow(row) { this.rows.push([...row]); return this; },
      getLastRow() { return this.rows.length; },
      getName() { return this.name; },
      setName(value) { this.name = value; },
      getDataRange() { return { getValues: () => this.rows.map((row) => [...row]) }; },
      deleteRow(index) { this.rows.splice(index - 1, 1); },
    });
    const sheet = makeSheet("Sheet1");
    sheets.push(sheet);
    const spreadsheet = {
      getId: () => file.getId(),
      getSheetByName: (nameToFind) => sheets.find((item) => item.name === nameToFind) ?? null,
      getSheets: () => sheets,
      insertSheet(nameToCreate) { const created = makeSheet(nameToCreate); sheets.push(created); return created; },
      sheet,
      sheets,
      file
    };
    spreadsheets.set(file.getId(), spreadsheet);
    return spreadsheet;
  }

  const sandbox = {
    PropertiesService: { getScriptProperties: () => ({
      getProperty: (key) => properties.get(key) ?? null,
      setProperty: (key, value) => { properties.set(key, String(value)); return properties; },
      deleteProperty: (key) => properties.delete(key),
      getProperties: () => Object.fromEntries(properties)
    }) },
    LockService: { getScriptLock: () => ({ waitLock() {}, releaseLock() {} }) },
    Utilities: {
      newBlob: (content) => ({ getBytes: () => Array.from(Buffer.from(content, "utf8")) }),
      getUuid: () => `00000000-0000-4000-8000-${String(++sequence).padStart(12, "0")}`
    },
    DriveApp: {
      getFoldersByName: root.getFoldersByName,
      createFolder: root.createFolder,
      getFolderById: (id) => {
        if (!folders.has(id)) throw new Error("not found");
        return folders.get(id);
      },
      getFileById: (id) => {
        if (!files.has(id)) throw new Error("not found");
        return files.get(id);
      }
    },
    DocumentApp: {
      create: makeDocument,
      openById: (id) => {
        if (!documents.has(id)) throw new Error("not found");
        return documents.get(id);
      }
    },
    SpreadsheetApp: {
      create: makeSpreadsheet,
      openById: (id) => {
        if (!spreadsheets.has(id)) throw new Error("not found");
        return spreadsheets.get(id);
      }
    },
    ContentService: {
      MimeType: { JSON: "application/json" },
      createTextOutput(content) {
        return { content, mimeType: null, setMimeType(value) { this.mimeType = value; return this; } };
      }
    }
  };
  runInNewContext(source, sandbox, { filename: "Code.gs" });
  return { sandbox, properties, files, folders, documents, spreadsheets, rootFolders };
}

function send(receiver, body) {
  const contents = typeof body === "string" ? body : JSON.stringify(body);
  const response = receiver.sandbox.doPost({ postData: { contents } });
  return { ...response, json: JSON.parse(response.content) };
}

function requestFor(report = fixture) {
  return {
    action: "report",
    schemaVersion: 1,
    installationId: report.identification.installationId,
    pcName: report.identification.pcName,
    code: betaCode,
    report
  };
}

test("authorization setup prepares the root folder and index without saving a report", () => {
  const receiver = createReceiver();
  assert.equal(receiver.sandbox.authorizeReceiver(), "receiver_ready");
  assert.equal(receiver.rootFolders[0].name, "NovaisBoost_beta");
  assert.equal(receiver.spreadsheets.size, 1);
  const spreadsheet = [...receiver.spreadsheets.values()][0];
  assert.deepEqual(spreadsheet.sheet.rows[0], ["data", "ID", "nome", "versão", "CPU", "GPU", "RAM", "Windows", "notebook", "nível",
    "ajustes no plano", "aplicados", "verificados", "já estavam", "pulados", "falhas", "saúde antes",
    "saúde depois", "problemas resolvidos", "GN-01", "IC", "opinião", "duração"]);
  assert.deepEqual(spreadsheet.getSheetByName("Ajustes").rows[0],
    ["data", "ID", "PC", "ID execução", "ajuste", "resultado", "motivo"]);
  assert.equal(receiver.documents.size, 0);
  assert.equal([...receiver.files.values()].some((file) => file.content.includes(betaCode)), false);
});

test("rejects invalid JSON, oversized requests, unknown fields, bad codes, and invalid schemas", () => {
  const receiver = createReceiver();
  assert.equal(send(receiver, "{").json.error, "invalid_json");
  assert.equal(send(receiver, " ".repeat(256 * 1024 + 1)).json.error, "payload_too_large");
  assert.equal(send(receiver, { ...requestFor(), extra: true }).json.error, "invalid_request");
  assert.equal(send(receiver, { ...requestFor(), code: "wrong" }).json.error, "invalid_request");
  assert.equal(send(receiver, { ...requestFor(), report: { ...fixture, schemaVersion: 2 } }).json.error, "invalid_report_schema");
  assert.equal(send(receiver, { ...requestFor(), report: { ...fixture, consent: { ...fixture.consent, userConsentGiven: false } } }).json.error, "invalid_report");
  assert.equal(send(receiver, { ...requestFor(), report: { ...fixture, hardwareAndSystem: { ...fixture.hardwareAndSystem, gpus: "invalid" } } }).json.error, "invalid_report");
});

test("accepts a request exactly at the 256 KiB body limit", () => {
  const receiver = createReceiver();
  const base = JSON.stringify(requestFor());
  const padded = base + " ".repeat(256 * 1024 - Buffer.byteLength(base));
  assert.equal(Buffer.byteLength(padded), 256 * 1024);
  assert.equal(send(receiver, padded).json.ok, true);
});

test("stores the report in Drive, prepends it to one PC document, and appends the fixed index row", () => {
  const receiver = createReceiver();
  const response = send(receiver, requestFor());
  assert.deepEqual(response.json, {
    ok: true,
    documentUrl: "https://docs.google.test/document/d/mock-2/edit",
    runId: fixture.identification.startedAt
  });
  assert.equal(response.mimeType, "application/json");

  const root = receiver.rootFolders.find((folder) => folder.name === "NovaisBoost_beta");
  assert.ok(root);
  const document = [...receiver.documents.values()][0];
  assert.equal(document.file.name, "Teste - 111111");
  assert.match(document.body.paragraphs[0], /^Execução — /);
  assert.match(document.body.paragraphs[1], /"schemaVersion": 1/);
  assert.ok(root.files.includes(document.file));

  const dataFolder = root.folders.find((folder) => folder.name === "dados");
  const installationFolder = dataFolder.folders.find((folder) => folder.name === fixture.identification.installationId);
  assert.equal(installationFolder.files.length, 1);
  assert.equal(installationFolder.files[0].name, "2026-12-06T15-00-00Z.json");
  assert.equal(JSON.parse(installationFolder.files[0].content).identification.pcName, "Teste");
  assert.ok(!installationFolder.files[0].content.includes(betaCode));

  const spreadsheet = [...receiver.spreadsheets.values()][0];
  assert.deepEqual([...spreadsheet.sheet.rows[0]], [...receiver.sandbox.BETA_RECEIVER.headers]);
  assert.equal(spreadsheet.sheet.rows.length, 2);
  assert.equal(spreadsheet.sheet.rows[1].length, 23);
  assert.equal(spreadsheet.sheet.rows[1][1], fixture.identification.installationId);
  assert.equal(spreadsheet.sheet.rows[1][2], "Teste");
  const adjustments = spreadsheet.getSheetByName("Ajustes");
  assert.deepEqual([...adjustments.rows[0]], [...receiver.sandbox.BETA_RECEIVER.adjustmentsHeaders]);
  assert.equal(adjustments.rows.length, 3);
  assert.deepEqual(adjustments.rows.slice(1).map((row) => row.slice(4)), [
    ["example", "skipped", "antiCheat"],
    ["game-mode", "appliedVerified", ""]
  ]);
  assert.ok(root.files.includes(spreadsheet.file));
});

test("records missing outcomes and failures without copying exception text to the adjustments sheet", () => {
  const receiver = createReceiver();
  const report = structuredClone(fixture);
  report.plan.included.push({ id: "missing-outcome", name: "Sem resultado" });
  report.tweakResults[0].outcome.status = "failed";
  report.tweakResults[0].outcome.error = "Falha em C:\\Users\\private\\profile";
  assert.equal(send(receiver, requestFor(report)).json.ok, true);

  const sheet = [...receiver.spreadsheets.values()][0].getSheetByName("Ajustes");
  const failed = sheet.rows.find((row) => row[4] === "game-mode");
  const missing = sheet.rows.find((row) => row[4] === "missing-outcome");
  assert.deepEqual(failed.slice(5), ["failed", "error"]);
  assert.deepEqual(missing.slice(5), ["unknown", "missingOutcome"]);
  assert.doesNotMatch(JSON.stringify(sheet.rows), /private|Users/);
});

test("reuses the same PC document and places the newest run first", () => {
  const receiver = createReceiver();
  const second = structuredClone(fixture);
  second.identification.startedAt = "2026-12-06T16:00:00-03:00";
  second.identification.appVersion = "1.2.4";
  assert.equal(send(receiver, requestFor()).json.ok, true);
  assert.equal(send(receiver, requestFor(second)).json.ok, true);
  assert.equal(receiver.documents.size, 1);
  const document = [...receiver.documents.values()][0];
  assert.match(document.body.paragraphs[0], /16:00:00/);
  assert.match(document.body.paragraphs[3], /12:00:00-03:00/);
  assert.equal([...receiver.spreadsheets.values()][0].sheet.rows.length, 3);
  assert.equal([...receiver.spreadsheets.values()][0].getSheetByName("Ajustes").rows.length, 5);
});

test("enforces the daily per-installation limit of twenty accepted reports", () => {
  const receiver = createReceiver();
  for (let index = 0; index < 20; index++) assert.equal(send(receiver, requestFor()).json.ok, true);
  assert.equal(send(receiver, requestFor()).json.error, "daily_limit_reached");
  assert.equal([...receiver.spreadsheets.values()][0].sheet.rows.length, 21);
  assert.equal([...receiver.spreadsheets.values()][0].getSheetByName("Ajustes").rows.length, 41);
});

test("rejects reports that contain forbidden identifying field names", () => {
  const receiver = createReceiver();
  const report = structuredClone(fixture);
  report.identification.machineName = "PRIVATE-HOST";
  assert.equal(send(receiver, requestFor(report)).json.error, "invalid_report");
  assert.equal(receiver.files.size, 0);
});

test("deletes only one installation's JSON, PC document, index rows, and quota properties", () => {
  const receiver = createReceiver();
  const first = structuredClone(fixture);
  const second = structuredClone(fixture);
  second.identification.installationId = "22222222-2222-4222-8222-222222222222";
  second.identification.pcName = "Segundo PC";
  const firstId = first.identification.installationId.toLowerCase();
  const secondId = second.identification.installationId.toLowerCase();

  assert.equal(send(receiver, requestFor(first)).json.ok, true);
  assert.equal(send(receiver, requestFor(second)).json.ok, true);
  receiver.properties.set(`BETA_USAGE_20261207_${firstId}`, "2");
  receiver.properties.set(`BETA_USAGE_20261207_${secondId}`, "3");

  const result = send(receiver, { action: "delete", installationId: firstId, code: betaCode });

  assert.deepEqual(result.json, { ok: true, deleted: true });
  const root = receiver.rootFolders[0];
  const dataFolder = root.folders.find((folder) => folder.name === "dados");
  assert.deepEqual(dataFolder.folders.map((folder) => folder.name), [firstId, secondId]);
  assert.equal(dataFolder.folders.find((folder) => folder.name === firstId).trashed, true);
  assert.equal(dataFolder.folders.find((folder) => folder.name === secondId).trashed, false);
  const docs = [...receiver.documents.values()];
  assert.equal(docs.find((document) => document.file.name === "Teste - 111111").file.trashed, true);
  assert.equal(docs.find((document) => document.file.name === "Segundo PC - 222222").file.trashed, false);
  const index = [...receiver.spreadsheets.values()][0].sheet;
  assert.equal(index.rows.length, 2);
  assert.equal(index.rows[1][1], secondId);
  const adjustments = [...receiver.spreadsheets.values()][0].getSheetByName("Ajustes");
  assert.equal(adjustments.rows.length, 3);
  assert.ok(adjustments.rows.slice(1).every((row) => row[1] === secondId));
  assert.equal(receiver.properties.has(`BETA_DOC_${firstId}`), false);
  assert.equal(receiver.properties.has(`BETA_USAGE_20261207_${firstId}`), false);
  assert.equal(receiver.properties.has(`BETA_USAGE_20261207_${secondId}`), true);
});

test("deletion validates the exact request and does not touch Drive for invalid input", () => {
  const receiver = createReceiver();
  const request = { action: "delete", installationId: fixture.identification.installationId, code: betaCode };

  assert.equal(send(receiver, { ...request, code: "wrong" }).json.error, "invalid_request");
  assert.equal(send(receiver, { ...request, extra: true }).json.error, "invalid_request");
  assert.equal(send(receiver, { ...request, installationId: "not-a-guid" }).json.error, "invalid_request");
  assert.equal(receiver.rootFolders.length, 0);
  assert.equal(receiver.files.size, 0);
});
