import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs/promises';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { runTestScript } from '../test-runner.js';

const materials = fileURLToPath(new URL('../materials/', import.meta.url));

async function fixture(t, script, respond = async () => ({ success: true })) {
  await fs.mkdir(materials, { recursive: true });
  const folder = await fs.mkdtemp(path.join(materials, 'test-runner-'));
  assert.equal(path.dirname(folder), path.resolve(materials));
  t.after(() => fs.rm(folder, { recursive: true, force: true }));
  const filename = path.join(folder, 'case.json');
  await fs.writeFile(filename, JSON.stringify(script), 'utf8');
  const calls = [];
  const client = {
    sendCommand: async (command, params, options) => {
      calls.push({ command, params, options });
      return respond(command, params, calls.length);
    },
    translateScreenshotPath: value => `translated:${value}`,
  };
  const options = { scriptsDirectory: folder, resultsDirectory: path.join(folder, 'results') };
  return { filename, folder, client, calls, options,
    run: extra => runTestScript(filename, client, { ...options, ...extra }) };
}

test('legacy relative names, waits, result fields and screenshot translation remain compatible', async t => {
  const f = await fixture(t, { name: 'Legacy', steps: [
    { command: 'ping', wait: 1 }, { command: 'take_screenshot', params: { custom: true } },
  ] }, async command => command === 'take_screenshot' ? { path: 'game.png' } : 'pong');
  const result = await runTestScript('case', f.client, f.options);
  assert.equal(result.passed, true);
  assert.equal(result.scriptName, 'Legacy');
  assert.equal(result.totalSteps, 2);
  assert.equal(result.completedSteps, 2);
  assert.equal(result.successfulSteps, 2);
  assert.equal(result.failedSteps, 0);
  assert.equal(result.results[1].result.path, 'translated:game.png');
  assert.deepEqual(f.calls[1].params, { custom: true });
  assert.deepEqual(JSON.parse(await fs.readFile(result.resultsFile, 'utf8')), JSON.parse(JSON.stringify(result)));
});

test('bundled legacy examples preserve their commands and parameters', async t => {
  for (const name of ['example-movement-test', 'example-combat-test', 'example-level-sequence']) {
    const script = JSON.parse(await fs.readFile(new URL(`../scripts/examples/${name}.json`, import.meta.url), 'utf8'));
    for (const step of script.steps) if (step.wait) step.wait = 1;
    const f = await fixture(t, script);
    const result = await f.run();
    assert.equal(result.passed, true, name);
    assert.equal(result.successfulSteps, script.steps.length);
    assert.deepEqual(f.calls.map(({ command, params }) => ({ command, params })),
      script.steps.map(step => ({ command: step.command, params: step.params ?? {} })));
  }
});

test('game-reported failure stops legacy steps and still executes cleanup', async t => {
  const f = await fixture(t, { steps: [{ command: 'bad' }, { command: 'skipped' }],
    cleanup: [{ command: 'restore' }] }, async command => ({ success: command !== 'bad', error: 'bad result' }));
  const result = await f.run();
  assert.equal(result.passed, false);
  assert.equal(result.failedSteps, 1);
  assert.equal(result.completedSteps, 1);
  assert.deepEqual(f.calls.map(call => call.command), ['bad', 'restore']);
  assert.equal(result.cleanup[0].passed, true);
});

test('assertions fail even when the command succeeds; continueOnFailure keeps independent checks', async t => {
  const f = await fixture(t, { continueOnFailure: true, steps: [
    { command: 'check', expect: { contains: ['alive'], notContains: ['dead'] } },
    { command: 'next', expect: { success: true } },
  ] }, async () => ({ success: true, state: 'dead' }));
  const result = await f.run();
  assert.equal(result.passed, false);
  assert.equal(result.completedSteps, 2);
  assert.equal(result.failures.length, 1);
  assert.match(result.results[0].error, /Missing expected text: alive/);
  assert.match(result.results[0].error, /Unexpected text: dead/);
});

test('expected command and transport failures pass only when all expectations match', async t => {
  const f = await fixture(t, { steps: [
    { command: 'reject', expect: { success: false, contains: ['denied'] } },
    { command: 'throw', expect: { success: false, contains: ['missing'] } },
  ] }, async command => {
    if (command === 'throw') throw new Error('missing object');
    return { success: false, error: 'denied' };
  });
  assert.equal((await f.run()).passed, true);
});

test('until polls actual state and applies its remaining deadline to TCP requests', async t => {
  let reads = 0;
  const f = await fixture(t, { steps: [{ command: 'game_state',
    until: { timeout: 1, interval: 0.001 }, expect: { contains: ['"state": "alive"'] } }] },
  async () => ({ state: ++reads >= 3 ? 'alive' : 'loading' }));
  const result = await f.run();
  assert.equal(result.passed, true);
  assert.equal(result.results[0].attempts, 3);
  assert.ok(f.calls.every(call => call.options.timeoutMs > 0 && call.options.timeoutMs <= 1000));
});

test('until times out with the last observed state and runs cleanup', async t => {
  const f = await fixture(t, { steps: [{ command: 'game_state',
    until: { timeout: 0.015, interval: 0.002 }, expect: { contains: ['alive'] } }],
    cleanup: [{ command: 'restore' }] }, async () => ({ state: 'loading' }));
  const result = await f.run();
  assert.equal(result.passed, false);
  assert.match(result.results[0].error, /Condition not met within/);
  assert.equal(result.results[0].result.state, 'loading');
  assert.equal(f.calls.at(-1).command, 'restore');
});

test('a transport timeout does not repeat a possibly executed operation', async t => {
  const f = await fixture(t, { steps: [{ command: 'simulate_input',
    until: { timeout: 1, interval: 0.001 }, expect: { success: true } }],
    cleanup: [{ command: 'restore' }] }, async command => {
    if (command === 'simulate_input') throw new Error('Command timeout; execution may have started');
    return { success: true };
  });
  const result = await f.run();
  assert.equal(result.passed, false);
  assert.equal(result.results[0].attempts, 1);
  assert.deepEqual(f.calls.map(call => call.command), ['simulate_input', 'restore']);
});

test('cleanup failures fail the run without skipping the remaining cleanup', async t => {
  const f = await fixture(t, { steps: [{ command: 'check' }],
    cleanup: [{ command: 'bad' }, { command: 'restore' }] }, async command => {
    if (command === 'bad') throw new Error('cannot restore setting');
    return 'ok';
  });
  const result = await f.run();
  assert.equal(result.passed, false);
  assert.equal(result.successfulSteps, 1);
  assert.equal(result.failedSteps, 0);
  assert.equal(result.cleanup.length, 2);
  assert.equal(result.failures[0].phase, 'cleanup');
  assert.equal(result.cleanup[1].passed, true);
});

test('report JSON is extracted from local execute_code results and can fail a run', async t => {
  const f = await fixture(t, { steps: [{ command: 'execute_code', report: true }] },
    async () => ({ success: true, resultSet: true,
      result: JSON.stringify({ passed: false, checks: [{ name: 'damage', passed: false }] }) }));
  const result = await f.run();
  assert.equal(result.passed, false);
  assert.equal(result.report.checks[0].name, 'damage');
  assert.match(result.results[0].error, /Report returned passed: false/);
});

test('invalid report JSON is a test failure and cleanup still runs', async t => {
  const f = await fixture(t, { steps: [{ command: 'report', report: true }],
    cleanup: [{ command: 'restore' }] }, async () => 'not JSON');
  const result = await f.run();
  assert.equal(result.passed, false);
  assert.match(result.results[0].error, /Invalid report/);
  assert.equal(result.cleanup.length, 1);
});

test('script arguments preserve JSON types and nested parameters', async t => {
  const f = await fixture(t, { args: { count: { default: 2 }, enabled: { default: false }, label: { default: 'old' } },
    steps: [{ command: 'custom_local_extension', params: {
      count: '{{count}}', nested: [{ enabled: '{{enabled}}' }], text: 'label={{label}}',
    } }] });
  const result = await f.run({ args: { label: '中文', enabled: true } });
  assert.equal(result.passed, true);
  assert.deepEqual(f.calls[0].params, { count: 2, nested: [{ enabled: true }], text: 'label=中文' });
});

test('bad script fields, cleanup and placeholders are rejected before any game command', async t => {
  const invalid = [
    { steps: [{ command: 'mutate' }, { command: 'check', expects: {} }] },
    { steps: [{ command: 'mutate' }], cleanup: [{ command: 'restore', until: { timeout: 1 } }] },
    { steps: [{ command: 'check', expect: {} }] },
    { steps: [{ command: 'check', expect: { contains: 'text' } }] },
    { steps: [{ command: 'check', until: { timeout: -1 }, expect: { success: true } }] },
    { steps: [{ command: 'launch_game' }] },
    { steps: [{ command: 'check', params: { value: '{{unknown}}' } }] },
    { args: { required: {} }, steps: [{ command: 'check' }] },
  ];
  for (const script of invalid) {
    const f = await fixture(t, script);
    const result = await f.run();
    assert.equal(result.passed, false);
    assert.ok(result.error);
    assert.equal(f.calls.length, 0);
  }
  const f = await fixture(t, { steps: [] });
  assert.match((await f.run({ args: { typo: 1 } })).error, /Unknown script argument/);
});

test('C# library paths resolve to source while raw source and local unload names remain supported', async t => {
  const f = await fixture(t, { steps: [
    { command: 'execute_script', params: { path: 'helper', args: { value: 'one' } } },
    { command: 'compile_script', params: { source: 'raw source', name: 'raw' } },
  ], cleanup: [{ command: 'unload_script', params: { path: 'helper.cs' } }] });
  const result = await f.run({ readScriptSource: async name => ({ source: `source:${name}`, name: 'helper' }) });
  assert.equal(result.passed, true);
  assert.deepEqual(f.calls[0].params, { source: 'source:helper', name: 'helper', args: { value: 'one' } });
  assert.deepEqual(f.calls[1].params, { source: 'raw source', name: 'raw' });
  assert.deepEqual(f.calls[2].params, { name: 'helper' });
});

test('run log capture includes new test and cleanup lines without changing the baseline file', async t => {
  let logPath;
  const f = await fixture(t, { steps: [{ command: 'check' }], cleanup: [{ command: 'restore' }] }, async command => {
    await fs.appendFile(logPath, command === 'check' ? '[Error] new failure\n' : '[Warning] cleanup warning\n', 'utf8');
    return 'ok';
  });
  logPath = path.join(f.folder, 'UMM.log');
  await fs.writeFile(logPath, '[Error] old failure\n', 'utf8');
  const result = await f.run({ logPath });
  assert.equal(result.passed, true);
  assert.equal(result.logs.available, true);
  assert.deepEqual(result.logs.errors, ['[Error] new failure']);
  assert.deepEqual(result.logs.warnings, ['[Warning] cleanup warning']);
  assert.equal(result.logs.lines.length, 2);
  assert.match(await fs.readFile(logPath, 'utf8'), /old failure/);
});

test('unavailable logs are explicit and result-file write failures cannot appear successful', async t => {
  const f = await fixture(t, { steps: [{ command: 'check' }] });
  const first = await f.run({ logPath: path.join(f.folder, 'missing.log') });
  assert.equal(first.logs.available, false);
  assert.ok(first.logs.error);
  const blocked = path.join(f.folder, 'not-a-directory');
  await fs.writeFile(blocked, 'file', 'utf8');
  const result = await f.run({ resultsDirectory: blocked });
  assert.equal(result.passed, false);
  assert.match(result.error, /Cannot save test results/);
  assert.equal(result.resultsFile, undefined);
});
