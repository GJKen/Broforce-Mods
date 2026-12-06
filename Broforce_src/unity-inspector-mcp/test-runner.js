import fs from 'node:fs/promises';
import path from 'node:path';
import { randomUUID } from 'node:crypto';
import { fileURLToPath } from 'node:url';
import { setTimeout as sleep } from 'node:timers/promises';
import { commandTimeout } from './unity-connection.js';

const directory = path.dirname(fileURLToPath(import.meta.url));
export const TEST_SCRIPT_FEATURES = ['expect', 'until', 'cleanup', 'report', 'args', 'continueOnFailure'];
const nodeCommands = new Set(['configure_connection', 'connection_status', 'restart_server',
  'read_log', 'watch_log', 'launch_game', 'stop_game', 'wait_for_game',
  'list_scripts', 'list_test_scripts', 'run_test_script']);
const isObject = value => value !== null && typeof value === 'object' && !Array.isArray(value);

function keys(value, allowed, label) {
  if (!isObject(value)) throw new Error(`${label} must be an object`);
  for (const key of Object.keys(value)) {
    if (!allowed.includes(key)) throw new Error(`${label}: unknown field "${key}"`);
  }
}

function validateStep(step, label) {
  keys(step, ['command', 'params', 'wait', 'expect', 'until', 'report', 'name', 'description'], label);
  if (typeof step.command !== 'string' || !step.command.trim()) throw new Error(`${label}.command is required`);
  if (nodeCommands.has(step.command)) throw new Error(`${label}: ${step.command} is a server-side tool; call it separately`);
  if (step.params !== undefined && !isObject(step.params)) throw new Error(`${label}.params must be an object`);
  if (step.wait !== undefined && (!Number.isFinite(step.wait) || step.wait < 0)) throw new Error(`${label}.wait must be nonnegative milliseconds`);
  if (step.report !== undefined && typeof step.report !== 'boolean') throw new Error(`${label}.report must be boolean`);
  if (step.expect !== undefined) {
    keys(step.expect, ['success', 'contains', 'notContains'], `${label}.expect`);
    if (step.expect.success !== undefined && typeof step.expect.success !== 'boolean') throw new Error(`${label}.expect.success must be boolean`);
    for (const key of ['contains', 'notContains']) {
      if (step.expect[key] !== undefined && (!Array.isArray(step.expect[key]) || step.expect[key].some(s => typeof s !== 'string'))) {
        throw new Error(`${label}.expect.${key} must be an array of strings`);
      }
    }
    if (step.expect.success === undefined && !step.expect.contains?.length && !step.expect.notContains?.length) {
      throw new Error(`${label}.expect must contain a check`);
    }
  }
  if (step.until !== undefined) {
    keys(step.until, ['timeout', 'interval'], `${label}.until`);
    if (!step.expect) throw new Error(`${label}.until requires expect`);
    if (!Number.isFinite(step.until.timeout) || step.until.timeout <= 0
      || !Number.isFinite(step.until.interval ?? 1) || (step.until.interval ?? 1) <= 0) {
      throw new Error(`${label}.until timeout and interval must be positive seconds`);
    }
  }
}

function substitute(value, args) {
  if (Array.isArray(value)) return value.map(item => substitute(item, args));
  if (isObject(value)) return Object.fromEntries(Object.entries(value).map(([key, item]) => [key, substitute(item, args)]));
  if (typeof value !== 'string') return value;
  const get = name => {
    if (!Object.hasOwn(args, name)) throw new Error(`Unknown or missing script argument: ${name}`);
    return args[name];
  };
  const whole = value.match(/^\{\{([\w-]+)\}\}$/);
  if (whole) return get(whole[1]);
  return value.replace(/\{\{([\w-]+)\}\}/g, (_, name) => {
    const argument = get(name);
    return typeof argument === 'object' ? JSON.stringify(argument) : String(argument);
  });
}

function prepare(script, suppliedArgs) {
  keys(script, ['name', 'description', 'steps', 'cleanup', 'args', 'continueOnFailure'], 'script');
  if (!Array.isArray(script.steps)) throw new Error('Script must have a "steps" array');
  if (script.cleanup !== undefined && !Array.isArray(script.cleanup)) throw new Error('script.cleanup must be an array');
  if (script.continueOnFailure !== undefined && typeof script.continueOnFailure !== 'boolean') throw new Error('script.continueOnFailure must be boolean');
  const definitions = script.args ?? {};
  if (!isObject(definitions) || !isObject(suppliedArgs)) throw new Error('Script args must be objects');
  for (const key of Object.keys(suppliedArgs)) {
    if (!Object.hasOwn(definitions, key)) throw new Error(`Unknown script argument: ${key}`);
  }
  const args = {};
  for (const [name, definition] of Object.entries(definitions)) {
    keys(definition, ['default', 'description'], `args.${name}`);
    if (Object.hasOwn(suppliedArgs, name)) args[name] = suppliedArgs[name];
    else if (Object.hasOwn(definition, 'default')) args[name] = definition.default;
    else throw new Error(`Missing script argument: ${name}`);
  }
  for (const section of ['steps', 'cleanup']) {
    script[section] = (script[section] ?? []).map((step, i) => {
      const label = `${section}[${i}]`;
      validateStep(step, label);
      const resolved = { ...step, params: substitute(step.params ?? {}, args) };
      validateStep(resolved, label);
      return resolved;
    });
  }
  return args;
}

function checkResult(result, error, expect) {
  const succeeded = !error && result?.success !== false;
  const text = error || (typeof result === 'string' ? result : JSON.stringify(result, null, 2) ?? '');
  const failures = [];
  if (succeeded !== (expect?.success ?? true)) failures.push(error || result?.error || `Expected command success: ${expect?.success ?? true}`);
  for (const value of expect?.contains ?? []) if (!text.includes(value)) failures.push(`Missing expected text: ${value}`);
  for (const value of expect?.notContains ?? []) if (text.includes(value)) failures.push(`Unexpected text: ${value}`);
  return failures;
}

function readReport(result) {
  let report = result;
  if (isObject(report) && Object.hasOwn(report, 'result')
    && (Object.hasOwn(report, 'resultSet') || Object.hasOwn(report, 'success'))) report = report.result;
  if (typeof report === 'string') report = JSON.parse(report);
  if (!isObject(report)) throw new Error('A report step must return a JSON object');
  return report;
}

async function runStep(step, number, client, options) {
  const started = Date.now();
  const deadline = step.until ? started + step.until.timeout * 1000 : Infinity;
  let attempts = 0;
  let result, error, checks, report;
  for (;;) {
    attempts++;
    error = undefined;
    result = undefined;
    try {
      let params = step.params;
      if (['execute_script', 'compile_script'].includes(step.command) && params.path && !params.source) {
        const source = await options.readScriptSource(params.path);
        params = { source: source.source, name: params.name ?? source.name, args: params.args ?? {} };
      } else if (step.command === 'unload_script' && params.path && !params.name) {
        params = { name: path.basename(params.path, '.cs') };
      }
      const timeoutMs = Math.min(commandTimeout(step.command, params), Math.max(1, deadline - Date.now()));
      result = await client.sendCommand(step.command, params, { timeoutMs });
      if (step.command === 'take_screenshot' && result?.path && client.translateScreenshotPath) {
        result = { ...result, path: client.translateScreenshotPath(result.path) };
      }
    } catch (err) { error = err.message; }
    checks = checkResult(result, error, step.expect);
    if (!checks.length || !step.until || error) break;
    const remaining = deadline - Date.now();
    if (remaining <= 0) break;
    await sleep(Math.min((step.until.interval ?? 1) * 1000, remaining));
    if (Date.now() >= deadline) break;
  }
  if (checks.length && step.until && !error) checks.unshift(`Condition not met within ${step.until.timeout}s`);
  if (!checks.length && step.report) {
    try {
      report = readReport(result);
      if (report.passed === false) checks.push('Report returned passed: false');
    } catch (err) { checks.push(`Invalid report: ${err.message}`); }
  }
  if (!checks.length && step.wait) await sleep(step.wait);
  return { step: number, command: step.command, params: step.params, success: !checks.length,
    passed: !checks.length, result, ...(checks.length ? { error: checks.join('; '), checks } : {}),
    ...(report ? { report } : {}), attempts, duration: Date.now() - started };
}

async function logSnapshot(logPath) {
  if (!logPath) return null;
  try {
    const file = await fs.open(logPath, 'r');
    const stat = await file.stat();
    return { file, path: logPath, offset: stat.size };
  } catch (error) { return { path: logPath, error: error.message }; }
}

async function finishLog(snapshot) {
  if (!snapshot) return { available: false };
  if (!snapshot.file) return { available: false, path: snapshot.path, error: snapshot.error };
  try {
    const size = (await snapshot.file.stat()).size;
    const offset = size >= snapshot.offset ? snapshot.offset : 0;
    const buffer = Buffer.alloc(size - offset);
    const { bytesRead } = await snapshot.file.read(buffer, 0, buffer.length, offset);
    const lines = buffer.subarray(0, bytesRead).toString('utf8').split(/\r?\n/).filter(Boolean);
    return { available: true, path: snapshot.path, lines,
      errors: lines.filter(line => /\[(?:error|exception)\]|\b\w*Exception\b/i.test(line)),
      warnings: lines.filter(line => /\[warning\]/i.test(line)) };
  } catch (error) { return { available: false, path: snapshot.path, error: error.message }; }
  finally { await snapshot.file.close(); }
}

export async function runTestScript(scriptNameOrPath, client, options = {}) {
  const scriptsDirectory = options.scriptsDirectory ?? path.join(directory, 'scripts');
  const filename = scriptNameOrPath.endsWith('.json') ? scriptNameOrPath : `${scriptNameOrPath}.json`;
  const scriptPath = path.isAbsolute(scriptNameOrPath) ? scriptNameOrPath : path.join(scriptsDirectory, filename);
  const started = Date.now();
  let script, args;
  try {
    script = JSON.parse(await fs.readFile(scriptPath, 'utf8'));
    args = prepare(script, options.args ?? {});
  } catch (error) { return { passed: false, error: error.message, scriptPath, completedSteps: 0, results: [], cleanup: [] }; }
  const results = [], cleanup = [];
  const log = await logSnapshot(options.logPath);
  try {
    for (const [i, step] of script.steps.entries()) {
      const record = await runStep(step, i + 1, client, options);
      results.push(record);
      if (!record.passed && !script.continueOnFailure) break;
    }
  } finally {
    for (const [i, step] of script.cleanup.entries()) cleanup.push(await runStep(step, i + 1, client, options));
  }
  const failures = [...results.map(record => ({ phase: 'steps', ...record })),
    ...cleanup.map(record => ({ phase: 'cleanup', ...record }))].filter(record => !record.passed);
  const reports = [...results, ...cleanup].filter(record => record.report).map(record => record.report);
  const outcome = { scriptName: script.name || scriptNameOrPath, description: script.description,
    scriptPath, args, passed: !failures.length && results.length === script.steps.length,
    totalSteps: script.steps.length, completedSteps: results.length,
    successfulSteps: results.filter(record => record.passed).length,
    failedSteps: results.filter(record => !record.passed).length,
    totalDuration: Date.now() - started, results, cleanup, failures,
    ...(reports.length ? { report: reports.at(-1), reports } : {}), logs: await finishLog(log) };
  try {
    const resultsDirectory = options.resultsDirectory ?? process.env.UNITY_INSPECTOR_TEST_RESULTS_DIR
      ?? path.join(directory, 'materials', 'test-results');
    await fs.mkdir(resultsDirectory, { recursive: true });
    outcome.resultsFile = path.join(resultsDirectory, `test-${Date.now()}-${randomUUID()}.json`);
    await fs.writeFile(outcome.resultsFile, JSON.stringify(outcome, null, 2), 'utf8');
  } catch (error) {
    delete outcome.resultsFile;
    outcome.passed = false;
    outcome.error = `Cannot save test results: ${error.message}`;
  }
  return outcome;
}
