import { execFile, spawn } from 'node:child_process';
import { readFile } from 'node:fs/promises';
import os from 'node:os';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { promisify, parseArgs } from 'node:util';
import { setTimeout as delay } from 'node:timers/promises';
import { UnityConnection } from '../unity-connection.js';

export function parseOptions(args) {
  const { values } = parseArgs({ args, options: {
    mode: { type: 'string', default: 'steam' },
    'workshop-id': { type: 'string' }, 'scene-name': { type: 'string' },
    'frp-endpoint': { type: 'string' }, help: { type: 'boolean', short: 'h' },
  } });
  if (!['steam', 'frp'].includes(values.mode)) throw new Error('--mode must be steam or frp');
  if (values['workshop-id'] !== undefined) validateId(values['workshop-id']);
  if (values['scene-name'] !== undefined && !values['scene-name'].trim())
    throw new Error('--scene-name must not be empty');
  if (values['frp-endpoint'] !== undefined) {
    if (values.mode !== 'frp') throw new Error('--frp-endpoint requires --mode frp');
    validateEndpoint(values['frp-endpoint']);
  }
  return { mode: values.mode, workshopId: values['workshop-id'], sceneName: values['scene-name'],
    endpoint: values['frp-endpoint'], help: values.help };
}
function validateId(id) {
  if (!/^[0-9]+$/.test(id) || BigInt(id) === 0n || BigInt(id) > 18446744073709551615n)
    throw new Error('Workshop ID must be a positive UInt64 decimal string');
}
function validateEndpoint(endpoint) {
  const match = /^(\[[0-9a-fA-F:]+\]|[^\s:/]+):(\d+)$/.exec(endpoint);
  if (!match || Number(match[2]) < 1 || Number(match[2]) > 65535)
    throw new Error('FRP endpoint must be HOST:PORT (port 1..65535)');
}
const expectedLayer = mode => mode === 'frp' ? 'FrpDirectLayer' : 'SteamLayer';
function target(peer, options, host) {
  return peer.layer === expectedLayer(options.mode) && !peer.offline && peer.host === host
    && peer.workshopId === options.workshopId && peer.scene === options.sceneName
    && peer.localPlayers > 0 && peer.ready;
}
export function sameRoom(client, host, mode) {
  if (client.layer !== expectedLayer(mode) || host.layer !== expectedLayer(mode)) return false;
  if (client.offline || host.offline || client.host || !host.host) return false;
  return mode === 'steam'
    ? host.lobbyId !== '0' && !!host.lobbyId && client.lobbyId === host.lobbyId
    : !!host.hostId && client.hostId === host.hostId && host.epoch !== '0'
      && !!host.epoch && client.epoch === host.epoch;
}

// I/O functions also allow offline verification of the actual orchestration branches.
export async function runDualWorkshop(options, io) {
  await io.ensure();
  await Promise.all(['local', 'remote'].map(side => io.helper(side, 'dual-workshop-session', {})));
  let [client, host] = await Promise.all(['local', 'remote'].map(io.inspect));
  const selected = { ...options, workshopId: options.workshopId ?? host.configMap,
    sceneName: options.sceneName ?? host.configScene };
  validateId(selected.workshopId);
  if (!selected.sceneName?.trim()) throw new Error('Host Workshop scene is empty; pass --scene-name');
  if (selected.mode === 'frp') {
    selected.endpoint = options.endpoint ?? client.endpoint;
    validateEndpoint(selected.endpoint);
  }
  for (const [side, peer, isHost] of [['remote', host, true], ['local', client, false]]) {
    if (!peer.offline && (!target(peer, selected, isHost)
      || selected.mode === 'frp' && (peer.role !== (isHost ? 'host' : 'client')
        || !isHost && peer.endpoint !== selected.endpoint)))
      throw new Error(`${side}: active room differs; leave normally to MainMenu before changing mode/map/endpoint`);
    if (peer.offline && peer.scene !== 'MainMenu')
      throw new Error(`${side}: return normally to MainMenu before configuring the room`);
  }
  if (!client.offline && !host.offline && !sameRoom(client, host, selected.mode))
    throw new Error('Peers are in different active rooms; leave normally to MainMenu');
  await Promise.all(['local', 'remote'].map(side => io.validateMap(side, selected.workshopId)));
  for (const [side, peer, role] of [['remote', host, 'host'], ['local', client, 'client']]) {
    if (peer.offline) await io.configure(side, { ...selected, role, playerLimit: '3' });
  }
  await io.wait('Waiting for selected connection layers', async () => {
    const peers = await Promise.all(['local', 'remote'].map(io.inspect));
    return peers.every(p => p.layer === expectedLayer(selected.mode));
  });
  if (host.offline) await io.helper('remote', 'quick-online-workshop', {
    workshopId: selected.workshopId, sceneName: selected.sceneName, playerLimit: '3' });
  host = await io.wait('remote: waiting for Workshop host', async () => {
    const current = await io.inspect('remote');
    return target(current, selected, true) ? current : false;
  });
  client = await io.inspect('local');
  if (!sameRoom(client, host, selected.mode)) await io.helper('local',
    selected.mode === 'frp' ? 'quick-join-frp-workshop' : 'quick-join-workshop-lobby', {
      workshopId: selected.workshopId, sceneName: selected.sceneName,
      ...(selected.mode === 'frp' ? { hostId: host.hostId } : { lobbyId: host.lobbyId }),
    });
  const peers = await io.wait('Verifying both peers in the same Workshop room', async () => {
    const pair = await Promise.all(['local', 'remote'].map(io.inspect));
    return target(pair[0], selected, false) && target(pair[1], selected, true)
      && pair[0].players >= 2 && pair[0].players === pair[1].players
      && sameRoom(pair[0], pair[1], selected.mode) ? pair : false;
  });
  return { mode: selected.mode, workshopId: selected.workshopId, sceneName: selected.sceneName,
    room: selected.mode === 'steam' ? peers[1].lobbyId : { hostId: peers[1].hostId, epoch: peers[1].epoch },
    ...(selected.mode === 'frp' ? { endpoint: peers[0].endpoint, resolvedEndpoint: peers[0].resolvedEndpoint,
      route: 'FRP Direct UDP via configured endpoint; public forwarding requires tunnel evidence' } : {}), peers };
}

const scriptDirectory = path.dirname(fileURLToPath(import.meta.url));
async function main(options) {
  const remoteHost = process.env.UNITY_INSPECTOR_REMOTE_LAUNCH_HOST;
  if (!remoteHost) throw new Error('Set UNITY_INSPECTOR_REMOTE_LAUNCH_HOST to the remote Inspector host');
  const connections = { local: new UnityConnection({ host: '127.0.0.1', port: 9999 }),
    remote: new UnityConnection({ host: remoteHost, port: 9999 }) };
  const helpers = [];
  let stage = 'Preparing games';
  async function wait(label, observe) {
    stage = label;
    console.log(label);
    const deadline = Date.now() + 120000;
    let last = 'not ready';
    while (Date.now() < deadline) {
      try { const value = await observe(); if (value) return value; last = 'not ready'; }
      catch (error) { last = error.message; }
      await delay(1500);
    }
    throw new Error(`${label}: timed out (${last})`);
  }
  async function code(side, expression) {
    const result = await connections[side].sendCommand('execute_code', { code: expression });
    if (!result.success || result.resultSet === false) throw new Error(result.error || JSON.stringify(result));
    return result.result;
  }
  const session = method => `((System.Type)System.AppDomain.CurrentDomain.GetData("UnityInspector.DualWorkshop")).GetMethod("${method}")`;
  async function helper(side, name, args) {
    stage = `${side}: ${name}`;
    const source = await readFile(path.join(scriptDirectory, 'csharp', `${name}.cs`), 'utf8');
    // Remember even a failed submission so any partially installed context is unloaded.
    helpers.push({ side, name });
    const result = await connections[side].sendCommand('execute_script', { name, source, args });
    if (!result.success) throw new Error(result.error || `Cannot execute ${name}`);
  }
  async function inspect(side) {
    const [v, state] = await Promise.all([code(side, `${session('Read')}.Invoke(null,null)`),
      connections[side].sendCommand('game_state')]);
    return { host: v[0] === 'True', offline: v[1] === 'True', layer: v[2], lobbyId: v[3],
      hostId: v[4], epoch: v[5], workshopId: v[6], localPlayers: Number(v[7]), ready: v[8] === 'True',
      configMap: v[9], configScene: v[10], endpoint: v[11], role: v[12], resolvedEndpoint: v[13],
      transportStatus: v[14], localPort: v[15], scene: state.scene, players: state.playerCount };
  }
  async function ensure(side, launch) {
    try { await connections[side].sendCommand('ping'); console.log(`${side}: reusing running game`); }
    catch { console.log(`${side}: launching game`); await launch();
      await wait(`${side}: waiting for Inspector`, () => connections[side].sendCommand('ping')); }
    await wait(`${side}: waiting for menu or game`, async () => {
      const state = await connections[side].sendCommand('game_state');
      return state.scene === 'MainMenu' || state.isInGame;
    });
  }
  try {
    const result = await runDualWorkshop(options, {
      ensure: () => Promise.all([
        ensure('local', () => new Promise((resolve, reject) => {
          const child = spawn('explorer.exe', [process.env.UNITY_INSPECTOR_LOCAL_LAUNCH_URL
            || path.join(os.homedir(), 'Desktop', 'Broforce.url')], { windowsHide: true, stdio: 'ignore' });
          child.once('error', reject); child.once('spawn', () => { child.unref(); resolve(); });
        })),
        ensure('remote', () => {
          const task = process.env.UNITY_INSPECTOR_REMOTE_LAUNCH_TASK;
          if (!task) throw new Error('Set UNITY_INSPECTOR_REMOTE_LAUNCH_TASK to launch the remote game');
          const args = ['/Run', '/S', remoteHost, '/TN', task];
          if (process.env.UNITY_INSPECTOR_REMOTE_LAUNCH_USER)
            args.push('/U', process.env.UNITY_INSPECTOR_REMOTE_LAUNCH_USER,
              '/P', process.env.UNITY_INSPECTOR_REMOTE_LAUNCH_PASSWORD || '');
          return promisify(execFile)('schtasks.exe', args, { windowsHide: true, timeout: 15000 });
        }),
      ]), helper, inspect, wait,
      validateMap: (side, id) => code(side, `${session('ValidateMap')}.Invoke(null,new object[]{${JSON.stringify(id)}})`),
      configure: (side, selected) => code(side, `${session('Configure')}.Invoke(null,new object[]{${[
        selected.mode, selected.workshopId, selected.sceneName, selected.role, selected.endpoint || '',
      ].map(v => JSON.stringify(v)).join(',')}})`),
    });
    console.log(JSON.stringify({ event: 'dual_workshop_ready', ...result }, null, 2));
  } catch (error) {
    console.error(`${stage}: ${error.message}`);
    process.exitCode = 1;
  } finally {
    for (const { side, name } of helpers.reverse()) {
      try {
        const result = await connections[side].sendCommand('unload_script', { name });
        if (!result.success) throw new Error(result.error || JSON.stringify(result));
      } catch (error) { console.error(`Cannot unload ${side}/${name}: ${error.message}`); process.exitCode = 1; }
    }
    Object.values(connections).forEach(connection => connection.disconnect());
  }
}
if (process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  try {
    const options = parseOptions(process.argv.slice(2));
    if (options.help) console.log('start-dual-workshop.cmd [--mode steam|frp] [--workshop-id ID] [--scene-name NAME] [--frp-endpoint HOST:PORT]\n'
      + 'The configured remote PC hosts; this PC joins. Default: steam, host configured map/scene. Keeps games open.\n'
      + 'Set UNITY_INSPECTOR_REMOTE_LAUNCH_HOST and, for launching, UNITY_INSPECTOR_REMOTE_LAUNCH_TASK.\n'
      + 'start-dual-workshop.cmd --mode steam\n'
      + 'start-dual-workshop.cmd --mode frp --frp-endpoint HOST:PORT\n'
      + 'start-dual-workshop.cmd --mode frp --workshop-id 454967403 --scene-name "Test Evan2"\n'
      + 'Overrides apply in memory, without saving settings. Mode/map remain in the current game processes.\n'
      + 'Incompatible active rooms must first leave normally to MainMenu.');
    else await main(options);
  } catch (error) { console.error(error.message); process.exitCode = 1; }
}
