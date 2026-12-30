// 장면 음악이 묻는 희생 의식 판정과, 의식·대기실이 이어지는 동안 곡이 유지되는지를 확인한다. 창·음향 장치는 열지 않는다. (2026-12-30 WB04-E3079)
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { Netstorm } from '../www/netstorm.js';
import { SceneMusicDriver, musicSeconds } from '../www/audio/scene-music-driver.js';
import { SceneMusicState } from '../www/audio/scene-music.js';
import { bindSceneMusicWorld, sacrificingWith, sceneSacrificing, sceneWaitingRoom } from '../www/audio/scene-music-world.js';
import { SidPool } from '../www/core/sid-pool.js';
import { RawSurfaceStorage } from '../www/core/raw-surface-storage.js';
import { ClientGameplayGlobals } from '../www/core/client-gameplay-globals.js';
import { CampaignSessionAssets } from '../www/core/raw-campaign-session-owners.js';
import { PriestPlacementAssets } from '../www/core/priest-placement-assets.js';
import { GameAssets } from '../www/assets/game-assets.js';
import { GamePalette } from '../www/assets/palette.js';
import { readData } from './helpers.mjs';
import { realCaptureAssets } from './capture-assets-support.mjs';

// 슬롯 바이트에 little endian 으로 쓰고 읽는 보기다.
const view = (bytes) => new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength);
// 원본 관측 파일의 한 종류 행을 칸으로 나눠 돌려준다. cpppj·dotnetpj 와 같은 자료다.
const rows = (kind) => fs.readFileSync(new URL('../../cpppj/tests/fixtures/scene-world-queries-x86.tsv', import.meta.url), 'utf8').split(/\r?\n/).filter((line) => line && line[0] !== '#').map((line) => line.split('\t')).filter((row) => row[1] === kind);

test('희생 의식 판정은 원본 관측 768행의 반환·하위 호출 순서·프레임과 같다', () => {
    const list = rows('sacrificing'); assert.equal(list.length, 768);
    const pool = new SidPool(24000), priestSid = pool.allocate(2), altarSid = pool.allocate(2); assert.deepEqual([priestSid, altarSid], [5, 6]);
    // 관측 한 행마다 슬롯을 비우고 새 입력으로 한 번 판정한다.
    for (const row of list) {
        const [owner, priest, altar, frame, count, mutate] = row[2].split(',').map(Number), events = [];
        pool.allocated(priestSid).fill(0, 14, 40); pool.allocated(altarSid).fill(0, 14, 40);
        view(pool.allocated(priestSid)).setUint32(14, 0x42210000, true); view(pool.allocated(priestSid)).setUint32(18, 0x42250000, true); view(pool.allocated(altarSid)).setInt32(36, frame, true);
        const result = sacrificingWith(pool, owner, {
            priest: (player) => { events.push(`priest:${player}`); return priest; },
            altar: (x, y) => { const data = new DataView(new ArrayBuffer(8)); data.setFloat32(0, x); data.setFloat32(4, y); events.push(`altar:${data.getUint32(0)},${data.getUint32(4)},3,4194304`); return altar; },
            count: (sid) => { events.push(`count:${0x16000000 + sid * 50}`); if (mutate) view(pool.allocated(sid)).setInt32(36, 0, true); return count; },
        });
        assert.deepEqual([Number(result), events.join('|') || '-', view(pool.slot(altarSid)).getUint32(36, true)], [row[3] === '0' ? 0 : 1, row[4], Number(row[5])], row.join(' '));
    }
});

// 실제 10.78 자산의 저장소에 사제 하나와 제단 하나를 올린 장면이다. frame(n)은 제단 프레임을 바꾼다.
function altarScene() {
    const data = realCaptureAssets(), game = new GameAssets(data.table, data.database, GamePalette.parse(readData('d/GIFCLOUD.COL')));
    const globals = new ClientGameplayGlobals(), assets = new CampaignSessionAssets(game, { read: () => { throw new Error('선택하지 않은 파일'); } });
    const storage = new RawSurfaceStorage(assets.types, assets.frames, new PriestPlacementAssets(game.typeTable, game.shapes, assets.loadedTypes).shapes, { source: game, authority: globals.authority(), gameAux: globals.gameAux() });
    const priest = storage.pool.allocate(1), dais = storage.pool.allocate(1);
    // 슬롯을 비우고 종류와 좌표만 정해 공간 해시에 올린다.
    const place = (sid, type, x, y, level) => { const raw = storage.pool.allocated(sid); raw.fill(0); raw[10] = type; view(raw).setFloat32(14, x, true); view(raw).setFloat32(18, y, true); storage.hash.setBucket(level, x, y, sid); };
    place(priest, 158, 40.25, 41.25, 1); storage.pool.allocated(priest)[34] = 1; storage.sidLists.priests.append(priest);
    place(dais, 165, 44.5, 43.5, 2); view(storage.pool.allocated(dais)).setUint32(0, 0x507950, true);
    return { storage, globals, priest, dais, place, frame: (value) => view(storage.pool.allocated(dais)).setInt32(36, value, true) };
}
// 의식 중으로 판정되는 첫 제단 프레임이다.
function activeFrame(scene) { for (let frame = 0; frame < 200; frame += 1) { scene.frame(frame); if (sceneSacrificing(scene.storage, 1)) return frame; } throw new Error('의식 프레임 없음'); } // 낮은 프레임부터 찾는다.

test('실제 저장소에서 사제 3칸 안의 제단이 의식 중일 때만 참이다', () => {
    const scene = altarScene(); assert.equal(scene.storage.types[165].flags2 & 0x400000, 0x400000);
    scene.frame(0); assert.equal(sceneSacrificing(scene.storage, 1), false);
    activeFrame(scene); assert.equal(sceneSacrificing(scene.storage, 2), false);
    scene.storage.pool.allocated(scene.priest)[11] = 2; assert.equal(sceneSacrificing(scene.storage, 1), false);
    scene.storage.pool.allocated(scene.priest)[11] = 0; assert.equal(sceneSacrificing(scene.storage, 1), true);
    scene.storage.hash.setBucket(2, 44.5, 43.5, 0); view(scene.storage.pool.allocated(scene.dais)).setFloat32(14, 60.5, true); scene.storage.hash.setBucket(2, 60.5, 43.5, scene.dais);
    assert.equal(sceneSacrificing(scene.storage, 1), false);
});

// 곡을 바로 해독된 것으로 두는 재생기 대역과 조절 가능한 시계로 구동기를 만든다.
function driverFor(state) {
    const clock = { now: 0 }, audio = { music: new Map(), playMusic: () => true, closed: false };
    const driver = new SceneMusicDriver({ audio, state, prepare: (name) => { audio.music.set(name, true); return Promise.resolve(); }, release: (name) => audio.music.delete(name), wallSeconds: () => clock.now, random: { next: () => 0 } });
    return { clock, driver };
}

test('의식이 이어지는 동안은 곡 기한이 지나도 희생 곡이 그대로고 끝나면 원소 곡으로 넘어간다', () => {
    const scene = altarScene(), app = { _surfaceStorage: scene.storage, _clientGameplay: scene.globals }, state = bindSceneMusicWorld(new SceneMusicState(), app);
    scene.globals.player.playerKnown = 1; scene.globals.player.battleOwner = 1; activeFrame(scene);
    const { clock, driver } = driverFor(state); driver.begin(); driver.request('sacrifice.mus'); assert.equal(driver.selected, 'sacrifice.mus');
    // 희생 곡 길이의 세 배 동안 프레임을 돌린다.
    for (; clock.now < musicSeconds('sacrifice.mus') * 3; clock.now += 1) { driver.frame(); assert.equal(driver.selected, 'sacrifice.mus'); }
    scene.frame(0); driver.frame(); assert.match(driver.selected, /^(wind|rain|thu|sun)22\.mus$/);
});

test('메타 대기실에 있는 동안은 대기 곡이 이어지고 나가면 메뉴 곡이며, 웹처럼 메타 기록이 없으면 거짓이다', () => {
    const state = new SceneMusicState(); let waiting = true; state.currentWaitingRoom = () => waiting;
    const { clock, driver } = driverFor(state); driver.beginMenu(); driver.request('anticipation.mus');
    // 대기 곡 길이의 두 배를 넘겨 프레임을 돌린다.
    for (; clock.now < musicSeconds('anticipation.mus') * 2 + 5; clock.now += 1) { driver.frame(); assert.equal(driver.selected, 'anticipation.mus'); }
    waiting = false; clock.now += 200; driver.frame(); assert.equal(driver.selected, 'ser22.mus');
    assert.equal(sceneWaitingRoom(false, 1, () => { throw new Error('묻지 않는다'); }, null), false); assert.equal(sceneWaitingRoom(true, 0, () => { throw new Error('묻지 않는다'); }, null), false);
    assert.equal(sceneWaitingRoom(true, 1, () => 3, undefined), false);
});

test('실제 앱의 장면 음악 상태는 만들 때 현재 월드에 연결되고 월드가 없으면 조용히 거짓이다', () => {
    const app = new Netstorm(); app._initializeClientRuntime(false); const state = app._clientSceneMusicState;
    assert.equal(state.currentPlayersReady(), app._clientGameplay.player.playerKnown); app._clientGameplay.player.battleOwner = 6; assert.equal(state.currentLocalPlayer(), 6);
    assert.equal(state.currentSacrificing(1), false); assert.equal(state.currentWaitingRoom(), false);
    app._clientGameplay = null; assert.equal(state.currentPlayersReady(), 0); assert.equal(state.currentLocalPlayer(), 0); assert.equal(state.currentWaitingRoom(), false);
});
