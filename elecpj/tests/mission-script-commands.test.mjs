// 사용자 제작 미션 본문 명령의 예약·관문·실행 순서와 실제 Session 몸체를 확인한다. (2026-12-25 E3020)
import test from 'node:test';
import assert from 'node:assert/strict';
import { createMissionScriptCommands, missionScriptCode, missingFortBody, userMissionSource, findType, destroyAt, createAt } from '../src/platform/mission-script-commands.js';
import { ConfigRegistry } from '../../webpj/www/assets/config.js';
import { multiplayerFortScene, acceptPlayerName } from './netstorm-multiplayer-connect-support.mjs';

// 최소 App 대역이다. World가 없거나(Init) 설치된 상태를 바꿔 가며 쓴다.
function fakeApp() {
    const runtime = {}, session = { loaded: true }; // 실제 Guide처럼 current()는 매번 새 객체를 준다.
    return { session, _clientGuide: { current: () => ({ runtime }) }, _surfaceStorage: { ownerMode: { battle: true, fort: false, challenge: false } }, _clientGameplay: { world: { missionPost: true, editor: 0 } }, _campaignWorld: null, _campaignDisplayActive: () => true };
}

test('사용자 제작 미션이 쓰는 이름은 원본 번호로 바뀐다', () => {
    assert.equal(missionScriptCode('AddRandom'), 0x02000098); assert.equal(missionScriptCode('GetTechnology'), 0x0200009f); assert.equal(missionScriptCode('changeMoney'), 0x02000061);
    assert.equal(missionScriptCode('StartSmoke'), 0x02000035); assert.equal(missionScriptCode('InflictDamage'), 0x030000e2); assert.equal(missionScriptCode('VIEWPRIEST'), 0x020000b8);
    assert.equal(missionScriptCode('Config'), 0); assert.equal(missionScriptCode('Tell'), 0);
});

test('Init의 명령은 World 설치 뒤 순서대로 한 번 실행되고 40개를 넘어도 남는다', () => {
    const app = fakeApp(), seen = [], commands = createMissionScriptCommands((_, event) => seen.push([event.code, event.text ?? event.y]));
    // MakeMine 명령 60개를 예약해 40개를 넘어도 예약이 받아들여지는지 확인한다.
    for (let i = 0; i < 60; i += 1) assert.equal(commands.queue(app, { name: 'MakeMine', argument: String(6000 + i) }), true);
    commands.queue(app, { name: 'DestroyAt', argument: '(193x164)' }); commands.queue(app, { name: 'Lightning', argument: '' });
    commands.run(app); assert.equal(seen.length, 0);
    app._campaignWorld = { connecting: false, session: () => app.session }; app.session.loaded = false; commands.run(app); assert.equal(seen.length, 0);
    app.session.loaded = true; commands.run(app); commands.run(app);
    assert.equal(seen.length, 62); assert.deepEqual(seen[59], [0x030000af, 6059]); assert.deepEqual(seen[60], [0x020000e1, '(193x164)']); assert.deepEqual(seen[61], [0x020000b6, 0]);
});

test('LAN 전투·메타는 맡지 않고, 바뀐 미션의 옛 예약은 버리며, 한 실패가 다음을 막지 않는다', () => {
    const app = fakeApp(), seen = [], commands = createMissionScriptCommands((_, event) => { if (event.y === 1) throw new Error('없는 객체'); seen.push(event.y); });
    app._campaignWorld = { connecting: false, session: () => app.session };
    app._clientGameplay.world.missionPost = false; assert.equal(commands.queue(app, { name: 'ChangeMoney', argument: '5000' }), false);
    app._clientGameplay.world.missionPost = true; app._surfaceStorage.ownerMode.challenge = true; assert.equal(commands.queue(app, { name: 'ChangeMoney', argument: '5000' }), false);
    app._surfaceStorage.ownerMode.challenge = false;
    commands.queue(app, { name: 'Salvage', argument: '1' }); commands.queue(app, { name: 'Salvage', argument: '2' }); commands.run(app); assert.deepEqual(seen, [2]);
    commands.queue(app, { name: 'Salvage', argument: '3' }); app._clientGuide.current = () => ({ runtime: {} }); commands.run(app); assert.deepEqual(seen, [2]);
});

test('실제 Session에서 CreateAt·DestroyAt·AddRandom이 객체를 만들고 지운다', (t) => {
    const scene = multiplayerFortScene(t, { nativeClientDevices: true }), { app } = scene;
    app._gameData.set('lastMultiplayerFort', 'ScriptBody'); app._runScriptCommand({ name: 'Connect', argument: '0' }); app.platform.extensions.invoke('input.frame', () => assert.fail(), app); scene.poll(); acceptPlayerName(app, 'Own');
    // 이름 입력 뒤 Fort World가 설치될 때까지 같은 State를 진행한다.
    for (let i = 0; i < 200 && !app._campaignWorld?.session().loaded; i += 1) scene.poll();
    const session = app._campaignWorld.session(), core = session.core(), pool = core.pool, types = core.types;
    assert.ok(session.loaded); assert.equal(findType(types, ''), 0); assert.ok(findType(types, 'SUNWALKER') >= 70); assert.equal(findType(types, '없는이름'), -1);
    // 할당된 객체 번호 목록이다. 할당되지 않은 칸은 allocated가 거부한다.
    const live = () => { const found = []; for (let sid = 1; sid < pool.capacity; sid += 1) try { pool.allocated(sid); found.push(sid); } catch { /* 빈 칸 */ } return found; };
    // 지상에 놓인 객체 하나를 골라 그 자리에서 지운 뒤, 같은 종류를 다시 만든다.
    const target = live().find((sid) => { const raw = pool.slot(sid); return (types[raw[10]]?.flags2 & 0x7c77ef00) && !(raw[40] & 8); }), raw = pool.slot(target), view = new DataView(raw.buffer), type = raw[10];
    const spot = `(${Math.trunc(view.getFloat32(14, true))}x${Math.trunc(view.getFloat32(18, true))})`, same = () => live().filter((sid) => pool.slot(sid)[10] === type).length;
    const first = same(); session.runScriptBody((owner) => destroyAt(owner, spot)); const removed = same(); assert.equal(removed, first - 1, `지우지 못함 ${spot} TYPE ${type}`);
    session.runScriptBody((owner) => createAt(owner, `${spot}${types[type].name.split('\0', 1)[0]}`)); assert.equal(same(), first);
    assert.equal(typeof session.runScriptBody((owner) => owner.installModules.addRandomObjects(134, 1)), 'number');
});

test('사용자 제작 미션 읽기: 언어 대본이 없으면 영어, 대본이 없으면 null, 섬 파일이 없으면 안내', () => {
    const files = new Map([['d/one.english', 'loadFort="two"\n'], ['d/two.fort', 'F'], ['d/alone.english', 'title="x"\n']]), opened = [];
    const app = { _gameData: { language: 'korean', registry: new ConfigRegistry(), files: { read: () => null }, pathSpec: (key, name) => `\\d\\${name}.${key === 'fortSpec' ? 'fort' : 'korean'}` }, _openTell: (name, options) => opened.push([name, options.serverBody]) };
    const read = (path) => { const key = path.replaceAll('\\', '/'); return files.has(key) ? new TextEncoder().encode(files.get(key)) : null; }; // 호스트처럼 역슬래시 경로도 받는다.
    const source = userMissionSource(app, read, 'one'); assert.equal(typeof source, 'function'); assert.ok(source('\\d\\one.korean')); assert.ok(source('\\d\\two.fort')); assert.equal(source('\\d\\three.fort'), null);
    assert.equal(userMissionSource(app, read, 'none'), null); assert.equal(opened.length, 0);
    assert.equal(userMissionSource(app, read, 'alone'), null); assert.equal(opened.length, 1); assert.match(opened[0][1], /맵 파일 alone\.fort이 없습니다/u);
    assert.match(missingFortBody('klingon', 'a<b'), /The map file a&lt;b\.fort is missing/u);
});
