import { test } from 'node:test';
import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { parseOptions, runDualWorkshop, sameRoom } from '../scripts/start-dual-workshop.js';

function fixture(mode, mismatch = false) {
  const calls = [];
  const peers = Object.fromEntries(['local', 'remote'].map(side => [side, {
    offline: true, host: side === 'remote', layer: 'SteamLayer', scene: 'MainMenu',
    configMap: '454967403', configScene: 'ConfiguredScene', endpoint: 'existing.example:27045',
  }]));
  const io = {
    ensure: async () => calls.push(['ensure']),
    inspect: async side => ({ ...peers[side] }),
    validateMap: async (side, id) => calls.push(['validate', side, id]),
    configure: async (side, selected) => {
      calls.push(['configure', side, selected]);
      Object.assign(peers[side], { layer: selected.mode === 'frp' ? 'FrpDirectLayer' : 'SteamLayer',
        workshopId: selected.workshopId, scene: selected.sceneName, role: selected.role });
    },
    helper: async (side, name, args) => {
      calls.push(['helper', side, name, args]);
      if (name === 'dual-workshop-session') return;
      Object.assign(peers[side], { offline: false, ready: true, localPlayers: 1, players: 2,
        lobbyId: side === 'local' && mismatch ? '999' : '109775241101235164',
        hostId: 'frp-direct:host', epoch: side === 'local' && mismatch ? '222' : '111' });
    },
    wait: async (stage, observe) => { const value = await observe();
      if (!value) throw new Error(`not ready: ${stage}`); return value; },
  };
  return { io, calls, peers };
}
test('default/explicit modes, IDs retain decimal string precision', () => {
  assert.equal(parseOptions([]).mode, 'steam');
  assert.equal(parseOptions(['--mode', 'steam']).mode, 'steam');
  assert.equal(parseOptions(['--mode', 'frp', '--workshop-id', '18446744073709551615']).workshopId,
    '18446744073709551615');
});
test('invalid user input fails before any game I/O', () => {
  for (const args of [['--mode', 'lan'], ['--workshop-id', '1e3'], ['--workshop-id', '0'],
    ['--workshop-id', '18446744073709551616'], ['--scene-name', ' '], ['--unknown'],
    ['--mode', 'frp', '--frp-endpoint', 'host:0'], ['--mode', 'frp', '--frp-endpoint', 'host:65536'],
    ['--frp-endpoint', 'host:1234']]) assert.throws(() => parseOptions(args));
  const run = spawnSync(process.execPath, ['scripts/start-dual-workshop.js', '--mode', 'invalid'],
    { cwd: new URL('../', import.meta.url), encoding: 'utf8' });
  assert.equal(run.status, 1);
  assert.match(run.stderr, /--mode must/);
  assert.equal(run.stdout, '');
});
for (const mode of ['steam', 'frp']) test(`${mode} configures real overrides on both peers and uses its join helper`, async () => {
  const { io, calls } = fixture(mode);
  const options = parseOptions(['--mode', mode, '--workshop-id', '9007199254740993', '--scene-name', 'ChosenScene']);
  const result = await runDualWorkshop(options, io);
  assert.equal(result.mode, mode);
  assert.equal(result.workshopId, '9007199254740993');
  const configs = calls.filter(c => c[0] === 'configure');
  assert.equal(configs.length, 2);
  assert.deepEqual(configs.map(c => [c[1], c[2].role, c[2].workshopId, c[2].sceneName]),
    [['remote', 'host', options.workshopId, 'ChosenScene'], ['local', 'client', options.workshopId, 'ChosenScene']]);
  const helpers = calls.filter(c => c[0] === 'helper');
  const join = helpers.find(c => c[2].startsWith('quick-join'));
  assert.equal(join[2], mode === 'frp' ? 'quick-join-frp-workshop' : 'quick-join-workshop-lobby');
  assert.equal(join[3].workshopId, options.workshopId);
  assert.equal(helpers.find(c => c[2] === 'quick-online-workshop')[3].sceneName, 'ChosenScene');
  if (mode === 'frp') {
    assert.equal(configs[1][2].endpoint, 'existing.example:27045');
    assert.equal(join[3].lobbyId, undefined);
    assert.equal(helpers.some(c => c[2] === 'quick-join-workshop-lobby'), false);
  } else assert.equal(join[3].lobbyId, '109775241101235164');
});
test('omitted map/scene follow host; explicit FRP endpoint reaches Client configuration', async () => {
  const { io, calls } = fixture('frp');
  const result = await runDualWorkshop(parseOptions(['--mode', 'frp', '--frp-endpoint', 'public.example:16990']), io);
  assert.equal(result.sceneName, 'ConfiguredScene');
  assert.equal(result.workshopId, '454967403');
  assert.equal(calls.find(c => c[0] === 'configure' && c[1] === 'local')[2].endpoint, 'public.example:16990');
});
for (const mode of ['steam', 'frp']) test(`${mode} rejects final cross-room identities`, async () => {
  const { io } = fixture(mode, true);
  await assert.rejects(runDualWorkshop(parseOptions(['--mode', mode]), io), /Verifying both peers/);
});
test('incompatible active room fails before map validation/configuration/host runner', async () => {
  const { io, calls, peers } = fixture('frp');
  Object.assign(peers.remote, { offline: false, layer: 'SteamLayer' });
  await assert.rejects(runDualWorkshop(parseOptions(['--mode', 'frp']), io), /leave normally to MainMenu/);
  assert.equal(calls.some(c => c[0] === 'configure' || c[0] === 'validate'), false);
  assert.equal(calls.some(c => c[0] === 'helper' && c[2] === 'quick-online-workshop'), false);
  assert.equal(sameRoom({ layer: 'FrpDirectLayer', hostId: 'a', epoch: '1' },
    { layer: 'FrpDirectLayer', host: true, hostId: 'a', epoch: '2' }, 'frp'), false);
});
