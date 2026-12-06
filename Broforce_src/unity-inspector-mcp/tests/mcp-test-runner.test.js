import test from 'node:test';
import assert from 'node:assert/strict';
import net from 'node:net';
import fs from 'node:fs/promises';
import path from 'node:path';
import { once } from 'node:events';
import { fileURLToPath } from 'node:url';
import { Client } from '@modelcontextprotocol/sdk/client/index.js';
import { StdioClientTransport } from '@modelcontextprotocol/sdk/client/stdio.js';

test('actual MCP stdio preserves local extensions and runs both legacy and asserted JSON scripts', async t => {
  const materials = fileURLToPath(new URL('../materials/', import.meta.url));
  await fs.mkdir(materials, { recursive: true });
  const folder = await fs.mkdtemp(path.join(materials, 'mcp-test-runner-'));
  assert.equal(path.dirname(folder), path.resolve(materials));
  const sockets = new Set(), requests = [];
  let stateReads = 0;
  const game = net.createServer(socket => {
    sockets.add(socket);
    socket.on('close', () => sockets.delete(socket));
    socket.setEncoding('utf8');
    let buffer = '';
    socket.on('data', chunk => {
      buffer += chunk;
      let end;
      while ((end = buffer.indexOf('\n')) >= 0) {
        const request = JSON.parse(buffer.slice(0, end));
        buffer = buffer.slice(end + 1);
        requests.push(request);
        let result = { success: true, method: request.method, ...request.params };
        if (request.method === 'game_state') result = { state: ++stateReads >= 2 ? 'alive' : 'loading' };
        if (request.method === 'execute_code') result = { success: true, resultSet: true,
          result: JSON.stringify({ passed: true, checks: [{ name: 'ready', passed: true }] }) };
        socket.write(JSON.stringify({ id: request.id, success: true, result }) + '\n');
      }
    });
  });
  const client = new Client({ name: 'test-runner-regression', version: '1.0.0' });
  t.after(async () => {
    await client.close();
    for (const socket of sockets) socket.destroy();
    await new Promise(resolve => game.close(resolve));
    await fs.rm(folder, { recursive: true, force: true });
  });
  game.listen(0, '127.0.0.1');
  await once(game, 'listening');
  const transport = new StdioClientTransport({ command: process.execPath,
    args: [fileURLToPath(new URL('../index.js', import.meta.url))], stderr: 'pipe',
    env: { ...process.env, UNITY_INSPECTOR_HOST: '127.0.0.1', UNITY_INSPECTOR_PORT: String(game.address().port),
      UNITY_INSPECTOR_TOKEN: '', UNITY_INSPECTOR_TEST_RESULTS_DIR: path.join(folder, 'results') },
  });
  await client.connect(transport);
  const tools = (await client.listTools()).tools;
  for (const name of ['compile_script', 'configure_connection', 'connection_status',
    'list_bromaker_bros', 'switch_bromaker_bro', 'set_bro', 'watch_log']) {
    assert.ok(tools.some(tool => tool.name === name), `Missing local extension: ${name}`);
  }
  assert.equal(tools.find(tool => tool.name === 'run_test_script').inputSchema.properties.args.type, 'object');
  const listing = JSON.parse((await client.callTool({ name: 'list_test_scripts', arguments: {} })).content[0].text);
  assert.ok(listing.features.includes('expect'));
  const scriptPath = path.join(folder, 'case.json');
  const helperPath = path.join(folder, 'helper.cs');
  await fs.writeFile(helperPath, 'public static class Helper { public static void Main() {} }', 'utf8');
  await fs.writeFile(scriptPath, JSON.stringify({ name: 'MCP assertions', args: { action: { default: 'fire' } }, steps: [
    { command: 'simulate_input', params: { action: '{{action}}' }, expect: { contains: ['jump'] } },
    { command: 'game_state', until: { timeout: 2, interval: 0.001 }, expect: { contains: ['alive'] } },
    { command: 'execute_script', params: { path: helperPath } },
    { command: 'execute_code', params: { code: 'report' }, report: true },
  ], cleanup: [{ command: 'unload_script', params: { path: helperPath } }] }), 'utf8');
  const reply = await client.callTool({ name: 'run_test_script', arguments: { script: scriptPath, args: { action: 'jump' } } });
  const result = JSON.parse(reply.content[0].text);
  assert.notEqual(reply.isError, true);
  assert.equal(result.passed, true);
  assert.equal(result.results[1].attempts, 2);
  assert.equal(result.report.checks[0].name, 'ready');
  assert.match(requests.find(request => request.method === 'execute_script').params.source, /class Helper/);
  assert.equal(requests.at(-1).params.name, 'helper');
  assert.equal(JSON.parse(await fs.readFile(result.resultsFile, 'utf8')).passed, true);

  await fs.writeFile(scriptPath, JSON.stringify({ steps: [{ command: 'list_bromaker_bros', wait: 1 }] }), 'utf8');
  const legacy = JSON.parse((await client.callTool({ name: 'run_test_script', arguments: { script: scriptPath } })).content[0].text);
  assert.equal(legacy.successfulSteps, 1);
  assert.equal(requests.at(-1).method, 'list_bromaker_bros');
  await fs.writeFile(scriptPath, JSON.stringify({ steps: [{ command: 'game_state', expect: { contains: ['impossible'] } }],
    cleanup: [{ command: 'set_game_speed', params: { speed: 1 } }] }), 'utf8');
  const failed = await client.callTool({ name: 'run_test_script', arguments: { script: scriptPath } });
  assert.equal(failed.isError, true);
  assert.equal(JSON.parse(failed.content[0].text).passed, false);
  assert.equal(requests.at(-1).method, 'set_game_speed');
});
