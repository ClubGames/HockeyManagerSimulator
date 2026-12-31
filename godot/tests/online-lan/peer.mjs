// The web app's side of the online lobby for godot/tests/online-lan: the Windows app's own sockets (desktop/lan.cjs)
// under the web's own OnlineSession (src/net/session.ts, bundled here as the app has it). The C# test plays it.
//   node peer.mjs host <port> <beaconPort> <packFile>   — creates a game, waits for the Godot guest
//   node peer.mjs guest <port> <beaconPort> <packFile>  — finds the Godot host's beacon, joins it
// It prints what happens (FOUND …, LOBBY …, MATCH …, GOT …) and exits 0 once the match has begun and a match
// message came through; anything else is a failure (exit 1).
import { createRequire } from 'node:module';
import { mkdtempSync, readFileSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { build } from 'esbuild';

const [role, portText, beaconText, packFile] = process.argv.slice(2);
const port = Number(portText), beaconPort = Number(beaconText), pack = JSON.parse(readFileSync(packFile, 'utf8'));
const require = createRequire(import.meta.url);
const { createLan } = require('../../../desktop/lan.cjs');
const dir = mkdtempSync(join(tmpdir(), 'online-peer-'));
writeFileSync(join(dir, 'entry.ts'), `export { OnlineSession } from '${process.cwd()}/src/net/session';\n`);
await build({ entryPoints: [join(dir, 'entry.ts')], bundle: true, platform: 'node', format: 'cjs', outfile: join(dir, 'session.cjs'), logLevel: 'error' });
const { OnlineSession } = require(join(dir, 'session.cjs'));

const say = (s) => console.log(s);
const fail = (s) => { console.log('FAIL ' + s); process.exit(1); };
setTimeout(() => fail('timed out'), 45000).unref();

let link = null, session = null, matched = false;
const lan = createLan((e) => {
  if (e.type === 'peer') { link = newLink(); start('host'); }
  else if (e.type === 'message') { let m = null; try { m = JSON.parse(e.data); } catch { /* not ours */ } if (m && link) link.onMessage?.(m); }
  else if (e.type === 'closed') { const l = link; link = null; l?.onClose?.(e.reason || 'closed'); }
  else if (e.type === 'found') { try { const b = JSON.parse(e.data); if (b.khl === 'lan' && !found) { found = b; say(`FOUND ${e.host} ${e.data}`); } } catch { /* not ours */ } }
});
let found = null;
function newLink() {
  return { kind: 'windows', send: (m) => lan.send({ data: JSON.stringify(m) }), close: () => { void lan.close(); }, onMessage: null, onClose: null };
}
function start(r) {
  session = new OnlineSession(link, r, { name: 'Веб-игрок', mods: [{ id: 'HL_2627', name: 'ХЛ', version: '1' }], platform: 'windows', app: 'web-test' });
  let picked = false, readied = false;
  session.subscribe((st) => {
    if (st.stage === 'closed') { if (!matched) fail('closed: ' + st.closed); return; }
    if (st.stage === 'lobby' && st.peer && !picked) { picked = true; say(`LOBBY peer=${st.peer.name} platform=${st.peer.platform} mods=${JSON.stringify(st.mods)}`); session.pickTeam(pack); }
    if (r === 'host' && st.stage === 'lobby' && st.peerPack && !readied) { readied = true; session.setSettings({ periodMinutes: 3 }); }
    if (st.stage === 'lobby' && st.peerPack && st.myPack && !st.myReady && (r === 'guest' || st.settings.periodMinutes === 3)) session.setReady(true);
    if (st.stage === 'match' && !matched) {
      matched = true;
      say(`MATCH ${st.packs[0].team.short} ${st.packs[1].team.short} settings=${JSON.stringify(st.settings)} rtt=${st.rtt}`);
      session.setMatchHandler((m) => { say(`GOT ${JSON.stringify(m)}`); session.send({ t: 'loaded' }); setTimeout(() => { session.leave('тест окончен'); setTimeout(() => process.exit(0), 300); }, 200); });
    }
  });
}

if (role === 'host') {
  const r = await lan.host({ port, beaconPort, beacon: JSON.stringify({ khl: 'lan', port, name: 'Веб-хозяин', app: 'web-test', v: 4 }) });
  say(`HOSTING ${r.port}`);
} else {
  await lan.scan({ port: beaconPort });
  say('SCANNING');
  const t0 = Date.now();
  while (!found && Date.now() - t0 < 8000) await new Promise((r) => setTimeout(r, 100));
  if (!found) say('NOBEACON');
  await lan.join({ host: '127.0.0.1', port });
  link = newLink();
  start('guest');
}
