var BETA_RECEIVER = {
  rootFolderName: "NovaisBoost_beta",
  spreadsheetName: "NovaisBoost_beta - Índice",
  dataFolderName: "dados",
  sheetName: "Execuções",
  adjustmentsSheetName: "Ajustes",
  maxBytes: 256 * 1024,
  dailyLimit: 20,
  requestKeys: ["action", "schemaVersion", "installationId", "pcName", "code", "report"],
  reportKeys: ["schemaVersion", "identification", "hardwareAndSystem", "diagnosisBefore", "plan", "protection",
    "tweakResults", "repairs", "diagnosisAfter", "measurement", "errorsAndWarnings", "testerOpinion", "consent"],
  headers: ["data", "ID", "nome", "versão", "CPU", "GPU", "RAM", "Windows", "notebook", "nível",
    "ajustes no plano", "aplicados", "verificados", "já estavam", "pulados", "falhas", "saúde antes",
    "saúde depois", "problemas resolvidos", "GN-01", "IC", "opinião", "duração"],
  adjustmentsHeaders: ["data", "ID", "PC", "ID execução", "ajuste", "resultado", "motivo"]
};
var BETA_DELETE_KEYS = ["action", "installationId", "code"];

/** Run once from the editor to authorize Drive, Docs, and Sheets before deployment. */
function authorizeReceiver() {
  var properties = PropertiesService.getScriptProperties();
  var code = properties.getProperty("BETA_CODE");
  if (typeof code !== "string" || !/^[A-Za-z0-9_-]{1,128}$/.test(code))
    throw new Error("Configure BETA_CODE in Script Properties before authorization.");
  var root = getRootFolder(properties);
  getIndexSheet(root, properties);
  getAdjustmentsSheet(root, properties);
  return "receiver_ready";
}

/** Receives an opt-in beta report. The invitation code is never written to Drive or Sheets. */
function doPost(event) {
  var lock = null;
  var lockAcquired = false;
  try {
    var contents = event && event.postData && typeof event.postData.contents === "string"
      ? event.postData.contents : "";
    if (!contents) return jsonOutput({ ok: false, error: "invalid_request" });
    if (Utilities.newBlob(contents).getBytes().length > BETA_RECEIVER.maxBytes)
      return jsonOutput({ ok: false, error: "payload_too_large" });

    var request;
    try {
      request = JSON.parse(contents);
    } catch (error) {
      return jsonOutput({ ok: false, error: "invalid_json" });
    }

    var properties = PropertiesService.getScriptProperties();
    var expectedCode = properties.getProperty("BETA_CODE");
    if (typeof expectedCode !== "string" || !/^[A-Za-z0-9_-]{1,128}$/.test(expectedCode))
      return jsonOutput({ ok: false, error: "receiver_not_configured" });
    if (!isPlainObject(request) || !constantTimeEquals(request.code, expectedCode))
      return jsonOutput({ ok: false, error: "invalid_request" });

    var isDelete = request.action === "delete";
    if (isDelete && (!hasExactKeys(request, BETA_DELETE_KEYS) || !isGuid(request.installationId)))
      return jsonOutput({ ok: false, error: "invalid_request" });
    if (!isDelete && (!hasExactKeys(request, BETA_RECEIVER.requestKeys) || request.action !== "report" || request.schemaVersion !== 1))
      return jsonOutput({ ok: false, error: "invalid_request" });

    var validation = isDelete ? { ok: true } : validateReportRequest(request);
    if (!validation.ok) return jsonOutput({ ok: false, error: validation.error });

    lock = LockService.getScriptLock();
    try {
      lock.waitLock(10000);
      lockAcquired = true;
    } catch (error) {
      return jsonOutput({ ok: false, error: "receiver_busy" });
    }

    if (isDelete) return jsonOutput(deleteInstallationData(request.installationId, properties));

    var now = new Date();
    clearStaleUsage(properties, usageDayPrefix(now));
    var usageKey = dailyUsageKey(request.installationId, now);
    var count = Number(properties.getProperty(usageKey) || "0");
    if (!Number.isInteger(count) || count < 0) count = 0;
    if (count >= BETA_RECEIVER.dailyLimit)
      return jsonOutput({ ok: false, error: "daily_limit_reached" });

    var stored = storeReport(request, properties);
    properties.setProperty(usageKey, String(count + 1));
    return jsonOutput({ ok: true, documentUrl: stored.documentUrl, runId: stored.runId });
  } catch (error) {
    return jsonOutput({ ok: false, error: "receiver_error" });
  } finally {
    if (lockAcquired) lock.releaseLock();
  }
}

/** Deletes only the data associated with one installation; shared receiver files and other IDs remain. */
function deleteInstallationData(installationId, properties) {
  var normalizedId = installationId.toLowerCase();
  var root = findRootFolder(properties);
  if (root) {
    var dataFolders = root.getFoldersByName(BETA_RECEIVER.dataFolderName);
    if (dataFolders.hasNext()) {
      var dataFolder = dataFolders.next();
      var installationFolders = dataFolder.getFoldersByName(normalizedId);
      if (installationFolders.hasNext()) installationFolders.next().setTrashed(true);
    }

    var documentKey = "BETA_DOC_" + normalizedId;
    var documentId = properties.getProperty(documentKey);
    if (documentId) {
      try {
        DriveApp.getFileById(documentId).setTrashed(true);
      } catch (error) {
        // A previously removed document is already deleted for this installation.
      }
      properties.deleteProperty(documentKey);
    }

    var spreadsheet = findIndexSpreadsheet(root, properties);
    if (spreadsheet) {
      deleteInstallationRows(spreadsheet.getSheetByName(BETA_RECEIVER.sheetName), normalizedId);
      deleteInstallationRows(spreadsheet.getSheetByName(BETA_RECEIVER.adjustmentsSheetName), normalizedId);
    }
  }

  var allProperties = properties.getProperties();
  Object.keys(allProperties).forEach(function (key) {
    if (key.indexOf("BETA_USAGE_") === 0 && key.toLowerCase().endsWith("_" + normalizedId))
      properties.deleteProperty(key);
  });
  return { ok: true, deleted: true };
}

function findRootFolder(properties) {
  var configuredId = properties.getProperty("BETA_FOLDER_ID");
  if (configuredId) {
    try {
      return DriveApp.getFolderById(configuredId);
    } catch (error) {
      // Look up the existing root by name without creating one during a deletion request.
    }
  }
  var folders = DriveApp.getFoldersByName(BETA_RECEIVER.rootFolderName);
  return folders.hasNext() ? folders.next() : null;
}

function findIndexSpreadsheet(root, properties) {
  var spreadsheet = null;
  var savedId = properties.getProperty("BETA_SPREADSHEET_ID");
  if (savedId) {
    try {
      spreadsheet = SpreadsheetApp.openById(savedId);
    } catch (error) {
      spreadsheet = null;
    }
  }
  if (!spreadsheet) {
    var files = root.getFilesByName(BETA_RECEIVER.spreadsheetName);
    if (!files.hasNext()) return null;
    spreadsheet = SpreadsheetApp.openById(files.next().getId());
  }
  return spreadsheet;
}

function deleteInstallationRows(sheet, installationId) {
  if (!sheet) return;
  var rows = sheet.getDataRange().getValues();
  for (var row = rows.length; row >= 2; row--) {
    if (String(rows[row - 1][1] || "").toLowerCase() === installationId) sheet.deleteRow(row);
  }
}

function validateReportRequest(request) {
  if (!isGuid(request.installationId) || !isPcName(request.pcName) || !isPlainObject(request.report))
    return { ok: false, error: "invalid_report" };
  var report = request.report;
  if (!hasExactKeys(report, BETA_RECEIVER.reportKeys) || report.schemaVersion !== 1 ||
      !BETA_RECEIVER.reportKeys.slice(1).every(function (key) {
        return key === "tweakResults" ? Array.isArray(report[key]) : isPlainObject(report[key]);
      }))
    return { ok: false, error: "invalid_report_schema" };

  var identity = report.identification;
  var hardware = report.hardwareAndSystem;
  var diagnosisBefore = report.diagnosisBefore;
  var diagnosisAfter = report.diagnosisAfter;
  var errorsAndWarnings = report.errorsAndWarnings;
  if (identity.installationId !== request.installationId || identity.pcName !== request.pcName ||
      typeof identity.appVersion !== "string" || identity.appVersion.length < 1 || identity.appVersion.length > 20 ||
      typeof identity.startedAt !== "string" || !Number.isFinite(Date.parse(identity.startedAt)) ||
      !["simulation", "apply"].includes(identity.mode) ||
      report.consent.userConsentGiven !== true ||
      !Array.isArray(hardware.gpus) || !Array.isArray(hardware.storageDevices) ||
      !Array.isArray(hardware.displays) || !Array.isArray(hardware.antiCheatsDetected) ||
      !Array.isArray(report.plan.included) || !Array.isArray(report.plan.excluded) ||
      !Array.isArray(report.repairs.results) ||
      !Array.isArray(diagnosisBefore.problems) || !Array.isArray(diagnosisBefore.keyMetrics) ||
      !Array.isArray(diagnosisBefore.resolvedProblems) || !Array.isArray(diagnosisBefore.continuingProblems) ||
      !Array.isArray(diagnosisBefore.newProblems) ||
      !Array.isArray(diagnosisAfter.problems) || !Array.isArray(diagnosisAfter.keyMetrics) ||
      !Array.isArray(diagnosisAfter.resolvedProblems) || !Array.isArray(diagnosisAfter.continuingProblems) ||
      !Array.isArray(diagnosisAfter.newProblems) ||
      !Array.isArray(report.consent.dataSent) ||
      !(report.measurement.abTest === null || isPlainObject(report.measurement.abTest)) ||
      !Array.isArray(errorsAndWarnings.errors) || !Array.isArray(errorsAndWarnings.warnings) ||
      !Array.isArray(errorsAndWarnings.stageDurations) || containsForbiddenKey(report))
    return { ok: false, error: "invalid_report" };

  return { ok: true };
}

function storeReport(request, properties) {
  var report = request.report;
  var installationId = request.installationId.toLowerCase();
  var root = getRootFolder(properties);
  var document = getPcDocument(root, request.pcName, installationId, properties);
  var dataFolder = getOrCreateFolder(root, BETA_RECEIVER.dataFolderName);
  var installationFolder = getOrCreateFolder(dataFolder, installationId);
  var sheet = getIndexSheet(root, properties);
  var adjustmentsSheet = getAdjustmentsSheet(root, properties);
  var runId = report.identification.startedAt;
  var fileName = safeTimestamp(runId) + ".json";
  if (installationFolder.getFilesByName(fileName).hasNext()) {
    fileName = safeTimestamp(runId) + "-" + Utilities.getUuid().substring(0, 8) + ".json";
  }

  var reportJson = JSON.stringify(report, null, 2);
  installationFolder.createFile(fileName, reportJson, "application/json");
  prependRun(document, report, runId);
  sheet.appendRow(reportToRow(request, report));
  reportToAdjustmentRows(request, report).forEach(function (row) { adjustmentsSheet.appendRow(row); });
  return { documentUrl: document.getUrl(), runId: runId };
}

function getRootFolder(properties) {
  var configuredId = properties.getProperty("BETA_FOLDER_ID");
  if (configuredId) {
    try {
      return DriveApp.getFolderById(configuredId);
    } catch (error) {
      // A stale folder ID falls back to the configured folder name.
    }
  }
  var folders = DriveApp.getFoldersByName(BETA_RECEIVER.rootFolderName);
  var folder = folders.hasNext() ? folders.next() : DriveApp.createFolder(BETA_RECEIVER.rootFolderName);
  properties.setProperty("BETA_FOLDER_ID", folder.getId());
  return folder;
}

function getOrCreateFolder(parent, name) {
  var matches = parent.getFoldersByName(name);
  return matches.hasNext() ? matches.next() : parent.createFolder(name);
}

function getPcDocument(root, pcName, installationId, properties) {
  var key = "BETA_DOC_" + installationId;
  var savedId = properties.getProperty(key);
  if (savedId) {
    try {
      return DocumentApp.openById(savedId);
    } catch (error) {
      // Recreate a missing document below.
    }
  }
  var title = pcName + " - " + installationId.substring(0, 6);
  var matches = root.getFilesByName(title);
  var document;
  if (matches.hasNext()) {
    document = DocumentApp.openById(matches.next().getId());
  } else {
    document = DocumentApp.create(title);
    DriveApp.getFileById(document.getId()).moveTo(root);
  }
  properties.setProperty(key, document.getId());
  return document;
}

function getIndexSpreadsheet(root, properties) {
  var spreadsheet = findIndexSpreadsheet(root, properties);
  if (spreadsheet) {
    properties.setProperty("BETA_SPREADSHEET_ID", spreadsheet.getId());
    return spreadsheet;
  }

  var files = root.getFilesByName(BETA_RECEIVER.spreadsheetName);
  if (files.hasNext()) spreadsheet = SpreadsheetApp.openById(files.next().getId());
  else {
    spreadsheet = SpreadsheetApp.create(BETA_RECEIVER.spreadsheetName);
    DriveApp.getFileById(spreadsheet.getId()).moveTo(root);
  }
  properties.setProperty("BETA_SPREADSHEET_ID", spreadsheet.getId());
  return spreadsheet;
}

function getIndexSheet(root, properties) {
  return getOrCreateIndexSheet(getIndexSpreadsheet(root, properties), BETA_RECEIVER.sheetName, BETA_RECEIVER.headers);
}

function getAdjustmentsSheet(root, properties) {
  return getOrCreateIndexSheet(getIndexSpreadsheet(root, properties), BETA_RECEIVER.adjustmentsSheetName,
    BETA_RECEIVER.adjustmentsHeaders);
}

function getOrCreateIndexSheet(spreadsheet, name, headers) {
  var sheet = spreadsheet.getSheetByName(name);
  if (!sheet) {
    var sheets = spreadsheet.getSheets();
    var defaultSheet = sheets.filter(function (candidate) {
      return candidate.getName() === "Sheet1" && candidate.getLastRow() === 0;
    })[0];
    if (defaultSheet) {
      defaultSheet.setName(name);
      sheet = defaultSheet;
    } else sheet = spreadsheet.insertSheet(name);
  }
  if (sheet.getLastRow() === 0) sheet.appendRow(headers);
  else {
    var actualHeaders = sheet.getDataRange().getValues()[0] || [];
    if (actualHeaders.length !== headers.length || headers.some(function (header, index) {
      return actualHeaders[index] !== header;
    })) throw new Error("Cabeçalhos incompatíveis na aba " + name + ".");
  }
  return sheet;
}

function prependRun(document, report, runId) {
  var body = document.getBody();
  body.insertParagraph(0, "Execução — " + runId);
  body.insertParagraph(1, JSON.stringify(report, null, 2));
  body.insertHorizontalRule(2);
  document.saveAndClose();
}

function reportToRow(request, report) {
  var identity = report.identification;
  var hardware = report.hardwareAndSystem;
  var before = report.diagnosisBefore;
  var after = report.diagnosisAfter;
  var measurement = report.measurement;
  var ab = measurement.abTest;
  var results = report.tweakResults;
  var statuses = results.map(function (item) { return item && item.outcome && item.outcome.status || ""; });
  var repairs = report.repairs.results;
  var failedRepairs = repairs.filter(function (item) { return item && /fail|error/i.test(item.status || ""); }).length;
  var ci = ab && ab.gainIndexConfidenceInterval;
  var opinion = report.testerOpinion;
  var row = [
    identity.startedAt,
    request.installationId,
    request.pcName,
    identity.appVersion,
    hardware.cpu || "",
    (hardware.gpus || []).map(function (gpu) { return gpu && gpu.model || ""; }).filter(Boolean).join("; "),
    [hardware.ramGigabytes == null ? "" : hardware.ramGigabytes + " GB",
      hardware.ramMegatransfersPerSecond == null ? "" : hardware.ramMegatransfersPerSecond + " MT/s"].filter(Boolean).join(" / "),
    [hardware.windowsVersion, hardware.windowsBuild, hardware.windowsEdition].filter(Boolean).join(" "),
    hardware.formFactor === "notebook" || hardware.onBattery === true ? "sim" : "não",
    identity.selectedLevel || "",
    (report.plan.included || []).length + (report.plan.excluded || []).length,
    statuses.filter(function (status) { return status === "appliedVerified" || status === "appliedUnverified"; }).length,
    statuses.filter(function (status) { return status === "appliedVerified"; }).length,
    statuses.filter(function (status) { return status === "alreadySet"; }).length,
    statuses.filter(function (status) { return status === "skipped"; }).length,
    statuses.filter(function (status) { return status === "failed"; }).length + failedRepairs + report.errorsAndWarnings.errors.length,
    before.healthScore == null ? "" : before.healthScore,
    after.healthScore == null ? "" : after.healthScore,
    (after.resolvedProblems || []).length,
    ab && ab.gainIndex != null ? ab.gainIndex : "",
    ci ? String(ci.lowerBound) + "–" + String(ci.upperBound) + " (" + String(ci.confidencePercent) + "%)" : "",
    [opinion.rating == null ? "" : opinion.rating + "/5", opinion.comment || ""].filter(Boolean).join(" — "),
    identity.duration || ""
  ];
  return row.map(safeSheetValue);
}

function reportToAdjustmentRows(request, report) {
  var identity = report.identification;
  var installationId = request.installationId.toLowerCase();
  var outcomes = Object.create(null);
  (report.tweakResults || []).forEach(function (result) {
    var outcome = result && result.outcome;
    var tweakId = outcome && outcome.tweakId;
    if (!isTweakId(tweakId)) return;
    outcomes[tweakId] = {
      status: typeof outcome.status === "string" ? outcome.status : "unknown",
      reason: adjustmentReason(outcome)
    };
  });
  (report.plan.included || []).forEach(function (tweak) {
    if (tweak && isTweakId(tweak.id) && !Object.prototype.hasOwnProperty.call(outcomes, tweak.id))
      outcomes[tweak.id] = { status: "unknown", reason: "missingOutcome" };
  });
  (report.plan.excluded || []).forEach(function (tweak) {
    if (tweak && isTweakId(tweak.id) && !Object.prototype.hasOwnProperty.call(outcomes, tweak.id))
      outcomes[tweak.id] = { status: "skipped", reason: typeof tweak.exclusionReason === "string" ? tweak.exclusionReason : "excluded" };
  });

  return Object.keys(outcomes).sort().map(function (tweakId) {
    var outcome = outcomes[tweakId];
    return [identity.startedAt, installationId, request.pcName, identity.startedAt, tweakId, outcome.status, outcome.reason]
      .map(safeSheetValue);
  });
}

function adjustmentReason(outcome) {
  if (typeof outcome.reason === "string" && outcome.reason) return outcome.reason;
  if (outcome.status === "failed" && outcome.error) return "error";
  var valueReasons = (outcome.values || []).map(function (value) {
    return value && typeof value.reason === "string" ? value.reason : null;
  }).filter(Boolean);
  return [...new Set(valueReasons)].join(", ");
}

function isTweakId(value) {
  return typeof value === "string" && /^[a-z0-9]+(?:[-.][a-z0-9_]+)*$/.test(value);
}

function safeSheetValue(value) {
  if (typeof value === "string" && /^[=+\-@\t\r]/.test(value)) return "'" + value;
  return value;
}

function safeTimestamp(value) {
  var parsed = new Date(value);
  if (!Number.isFinite(parsed.getTime())) return "data-invalida";
  return parsed.toISOString().replace(/:/g, "-").replace(/\.\d{3}Z$/, "Z");
}

function dailyUsageKey(installationId, now) {
  return usageDayPrefix(now) + installationId.toLowerCase();
}

function usageDayPrefix(now) {
  return "BETA_USAGE_" + now.toISOString().substring(0, 10).replace(/-/g, "") + "_";
}

function clearStaleUsage(properties, currentDayPrefix) {
  var all = properties.getProperties();
  Object.keys(all).forEach(function (key) {
    if (key.indexOf("BETA_USAGE_") === 0 && key.indexOf(currentDayPrefix) !== 0)
      properties.deleteProperty(key);
  });
}

function isGuid(value) {
  return typeof value === "string" && value !== "00000000-0000-0000-0000-000000000000" &&
    /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(value);
}

function isPcName(value) {
  if (typeof value !== "string" || value !== value.trim()) return false;
  var length = Array.from(value).length;
  return length >= 3 && length <= 40 && /^[\p{L}\p{N} -]+$/u.test(value);
}

function containsForbiddenKey(value) {
  if (Array.isArray(value)) return value.some(containsForbiddenKey);
  if (!isPlainObject(value)) return false;
  var forbidden = new Set(["machinename", "username", "email", "serial", "serialnumber", "mac", "macaddress", "ip", "ipaddress", "personalpath"]);
  return Object.keys(value).some(function (key) {
    var normalized = key.toLowerCase().replace(/[^a-z]/g, "");
    return forbidden.has(normalized) || containsForbiddenKey(value[key]);
  });
}

function hasExactKeys(value, allowed) {
  var keys = Object.keys(value);
  return keys.length === allowed.length && keys.every(function (key) { return allowed.indexOf(key) !== -1; });
}

function isPlainObject(value) {
  return value !== null && typeof value === "object" && !Array.isArray(value);
}

function constantTimeEquals(left, right) {
  if (typeof left !== "string" || typeof right !== "string") return false;
  var difference = left.length ^ right.length;
  var maxLength = Math.max(left.length, right.length);
  for (var index = 0; index < maxLength; index++)
    difference |= (left.charCodeAt(index % (left.length || 1)) || 0) ^ (right.charCodeAt(index % (right.length || 1)) || 0);
  return difference === 0;
}

function jsonOutput(value) {
  return ContentService.createTextOutput(JSON.stringify(value)).setMimeType(ContentService.MimeType.JSON);
}
