// 실제 JS Kernel/Form과 Electron 기록 장치의 입력 관문·한 행 재생을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import vm from 'node:vm';
import { createRequire } from 'node:module';
import { SidPool } from '../../webpj/www/core/sid-pool.js';
import { SquidHash } from '../../webpj/www/core/squid-hash.js';
import { SquidUnpop } from '../../webpj/www/core/squid-unpop.js';
import { RawSquidDestroy } from '../../webpj/www/core/squid-destroy.js';
import { SquidFactory } from '../../webpj/www/core/squid-factory.js';
import { typeConstructorAddress } from '../../webpj/www/core/squid-constructors.js';
import { Kernel } from '../../webpj/www/core/kernel.js';
import { SquidProcessHost, SquidProcessState } from '../../webpj/www/core/squid-process.js';
import { ClientBuildReplayGlobals, currentBuildReplayIsLabel, notifyCurrentBuildReplay } from '../../webpj/www/core/client-build-replay.js';
import { InputCode, InputQueue } from '../../webpj/www/core/input-queue.js';
import { Netstorm } from '../../webpj/www/netstorm.js';
import { dispatchElectronBuildReplayKey, createBuildReplayExtensions } from '../src/platform/build-replay-runtime.js';
import { createElectronPlatform } from '../src/platform/game-platform.js';
// CommonJS 모듈을 불러오기 위한 require 함수이다.
const require = createRequire(import.meta.url);
// 시험에서 쓰는 건설 기록 파일 장치와 IPC 처리기이다.
const { BuildReplayFile, makeBuildReplayHandler } = require('../main/build-replay-file.js');

// 별도 풀·ProcessForm·Client 전역과 관찰 가능한 실제 Session 경계를 준비한다.
function scene() {
    const types = Array.from({ length: 188 }, (_, number) => ({ name: number === 44 ? 'Gun' : `type${number}`, cost: 0, flags1: 0, flags2: 0, footX: 0, footY: 0, ...([1, 2, 3, 6].includes(number) ? { constructorAddress: typeConstructorAddress(number) } : {}) }));
    const pool = new SidPool(32768, { server: false }), factory = new SquidFactory(pool, types), unpop = new SquidUnpop(pool, new SquidHash(), new Uint8Array(65536));
    const kernel = new Kernel(), destroy = new RawSquidDestroy(pool, unpop, types), processHost = new SquidProcessHost(pool, types, kernel, destroy, new SquidProcessState());
    const parent = factory.create(74, 2), records = new Uint8Array(180 * 9), sent = [], queued = [], updates = [], selected = []; new DataView(records.buffer).setUint32(0x9c, parent, true);
    const aux = { buildReplayProcessType: 49, constructionRequestHeader: Uint8Array.of(0x3e, 1), constructionRequestLength: 25 };
    const session = { sendLocalPacket: (target, packet) => sent.push([target, [...packet]]), core: () => ({ pool, display: { update: raw => updates.push(raw) } }) };
    const gameplay = { specialAuxiliary: 1, player: { battleOwner: 0 }, worldCells: () => ({ value: 256 }), gameAux: () => aux, requireSession: () => session };
    const storage = { types, processes: { host: processHost }, ownerMode: { challenge: false }, assertDisplay: () => assert.fail('선택하지 않은 진단') };
    let time = 10, paused = false, reads = 0; const host = { buildReplay: { loadLatest: () => { reads += 1; return new TextEncoder().encode('gun (1.25, 2.5) canon=4660 rotation=3 delta=0.5\n'); } } };
    const app = { _clientGameplay: gameplay, _surfaceStorage: storage, _clientKernel: kernel, _clientPlayers: { records: () => records }, _clientTrace: { buildReplay: new ClientBuildReplayGlobals() }, _gameClock: { paused: () => paused, time: () => ({ game: time }) }, _campaignWorld: { session: () => session, select: sid => selected.push(sid) }, _clientInputQueue: { pushCommand: (...args) => queued.push(args) } };
    return { app, host, gameplay, storage, kernel, pool, parent, sent, queued, updates, selected, reads: () => reads, setTime: value => { time = value; }, setPaused: value => { paused = value; } };
}

// 원문 관문 미선택·정지·메타·키 뗌은 파일을 열거나 다른 키 동작을 소비하지 않는다.
test('기록 재생 키는 원문 관문과 Ctrl+Shift 다음 단계 분기를 따른다', () => {
    const s = scene(), f7 = 0x760000 | InputCode.control;
    assert.equal(dispatchElectronBuildReplayKey(s.app, { code: 0x760000 }, s.host), false);
    assert.equal(dispatchElectronBuildReplayKey(s.app, { code: f7 | InputCode.release }, s.host), false);
    s.setPaused(true); assert.equal(dispatchElectronBuildReplayKey(s.app, { code: f7 }, s.host), false); s.setPaused(false);
    s.gameplay.specialAuxiliary = 0; assert.equal(dispatchElectronBuildReplayKey(s.app, { code: f7 }, s.host), false); s.gameplay.specialAuxiliary = 1;
    s.storage.ownerMode.challenge = true; assert.equal(dispatchElectronBuildReplayKey(s.app, { code: f7 }, s.host), false); s.storage.ownerMode.challenge = false;
    assert.equal(dispatchElectronBuildReplayKey(s.app, { code: f7 | InputCode.shift }, s.host), true);
    assert.deepEqual(s.queued, [[0x020000d3, 0, 0]]); assert.equal(s.reads(), 0);
    assert.deepEqual(createBuildReplayExtensions({}), {});
});

// 제품 플랫폼은 실제 preload 기능이 있을 때만 재생 입력 확장을 등록한다.
test('Electron 제품 플랫폼은 고정 기록 파일 장치가 있을 때 입력 확장을 제공한다', () => {
    const base = { display: { read: () => ({ width: 1024, height: 768 }), apply: () => ({}) }, storage: { getItem: () => null, setItem: () => {}, removeItem: () => {} }, resetAll: () => {}, quit: () => {} };
    assert.equal(createElectronPlatform(base).extensions['input.buildReplayKey'], undefined);
    assert.equal(typeof createElectronPlatform({ ...base, buildReplay: { loadLatest: () => null } }).extensions['input.buildReplayKey'], 'function');
});

// 실제 사용자 파일 공급과 Kernel을 잇고 헤더·좌표·인수·자연 종료를 관찰한다.
test('기록 재생 키는 고정 파일을 실제 ProcessForm에 붙이고 Session에 건설 요청을 보낸다', () => {
    const s = scene(); const key = { code: 0x760000 | InputCode.control };
    assert.equal(dispatchElectronBuildReplayKey(s.app, key, s.host), true); assert.equal(s.reads(), 1); assert.equal(s.kernel.size, 1);
    s.setTime(11); s.kernel.runFrame(); assert.equal(s.sent.length, 1); assert.equal(s.sent[0][0], 9);
    const packet = Uint8Array.from(s.sent[0][1]), view = new DataView(packet.buffer);
    assert.deepEqual([...packet.subarray(0, 5)], [1, 0x3e, 25, 0, 44]); assert.equal(view.getFloat32(5, true), 1.25); assert.equal(view.getFloat32(9, true), 2.5);
    assert.deepEqual([...packet.subarray(13, 17)], [0x34, 0x12, 3, 0]);
    s.kernel.runFrame(); assert.equal(s.kernel.size, 0); assert.equal(s.app._clientTrace.buildReplay.playing, 0);
});

// 파일이 없을 때도 Ctrl+F7은 소비하지만 프로세스나 빈 성공 기록을 만들지 않는다.
test('기록이 없는 경우 키만 소비하고 현재 Client 상태는 보존한다', () => {
    const s = scene(); s.host.buildReplay.loadLatest = () => null;
    assert.equal(dispatchElectronBuildReplayKey(s.app, { code: 0x760000 | InputCode.control }, s.host), true);
    assert.equal(s.kernel.size, 0); assert.equal(s.app._clientTrace.buildReplay.playing, 0);
});

// 라벨은 실제 현재 대상의 선택 비트·표시 갱신·World 선택으로 이어진다.
test('기록 라벨 통지는 현재 객체를 표시 갱신한 뒤 실제 World에 선택한다', () => {
    const s = scene(); new DataView(s.pool.physical(s.parent).buffer, s.pool.physical(s.parent).byteOffset, 4).setUint32(0, 0x50f210, true);
    s.host.buildReplay.loadLatest = () => new TextEncoder().encode('RLtarget (0, 0) canon=-1 rotation=-1 delta=0\n');
    assert.equal(dispatchElectronBuildReplayKey(s.app, { code: 0x760000 | InputCode.control }, s.host), true);
    const replay = s.app._clientTrace.buildReplay; assert.equal(currentBuildReplayIsLabel(replay), true);
    notifyCurrentBuildReplay(replay, s.parent); assert.equal(s.pool.slot(s.parent)[40] & 4, 4);
    assert.equal(s.updates.length, 2); assert.deepEqual(s.selected, [s.parent]); s.kernel.clear();
});

// 프레임 사이 Client 세대가 교체되면 이전 프로세스가 새 게임에 송신하지 않는다.
test('기록 재생은 Client 세대가 바뀐 뒤 이전 Session에 접근하지 않는다', () => {
    const s = scene(); assert.equal(dispatchElectronBuildReplayKey(s.app, { code: 0x760000 | InputCode.control }, s.host), true);
    s.app._clientGameplay = {}; s.setTime(11); assert.throws(() => s.kernel.runFrame(), /Client 수명 종료/);
    assert.deepEqual(s.sent, []); s.app._clientGameplay = s.gameplay; s.kernel.clear();
});

// 실제 사용자 파일→sandbox preload→제품 재생 프로세스→Session 송신을 한 번 이어 본다.
test('고정 사용자 기록이 preload를 거쳐 실제 Kernel과 Session 송신에 도달한다', t => {
    const parent = path.resolve(os.tmpdir()), root = fs.mkdtempSync(path.join(parent, 'netstorm-build-replay-runtime-'));
    t.after(() => { assert.equal(path.dirname(root), parent); assert.ok(path.basename(root).startsWith('netstorm-build-replay-runtime-')); fs.rmSync(root, { recursive: true, force: true }); });
    const directory = path.join(root, 'Captures', 'BuildRecords', 'd'); fs.mkdirSync(directory, { recursive: true });
    fs.writeFileSync(path.join(directory, '0.rec'), 'gun (1.25, 2.5) canon=4660 rotation=3 delta=0.5\r\n');
    const file = new BuildReplayFile(root), handler = makeBuildReplayHandler({ getFile: () => file, isTrustedSender: () => true }); let host;
    vm.runInNewContext(fs.readFileSync(new URL('../preload/preload.js', import.meta.url), 'utf8'), {
        require: () => ({ contextBridge: { exposeInMainWorld: (_name, value) => { host = value; } }, ipcRenderer: { sendSync: (channel, ...args) => { assert.equal(channel, 'netstorm:build-replay'); const event = {}; handler(event, ...args); return structuredClone(event.returnValue); } } }), console,
    });
    const s = scene(), app = new Netstorm({ platform: { extensions: createBuildReplayExtensions(host) } }); Object.assign(app, s.app);
    app._campaignWorld.inputMode = () => 0; app._campaignWorld.session().cursorDropSettings = () => ({ lockDepth: 0 });
    app._clientInputQueue = new InputQueue(); app._clientGuide = null; app._mainMenu = { dialog: null };
    app._campaignUserInput = { updateCursor: () => {}, event: () => {} }; app._clientGump = { notifyPointer: () => ({ overlay: 1 }), input: () => ({ route: () => false }) };
    app._applyPendingViewSpot = () => {}; app._prepareClientPointer = () => ({}); app._campaignCameraDevice = () => ({ pollEdgeScroll: () => {}, pollCameraPan: () => false });
    app._campaignInputDialogOpen = () => false; app._campaignChatInputActive = () => false;
    app._clientInputQueue.push(0x760000 | InputCode.control, 0, 0); app._runCampaignInputFrame();
    assert.equal(app._clientInputQueue.empty, true); assert.equal(s.kernel.size, 1);
    s.setTime(11); s.kernel.runFrame(); assert.equal(s.sent.length, 1); assert.equal(s.sent[0][0], 9); assert.equal(s.sent[0][1][4], 44);
    s.kernel.runFrame(); assert.equal(s.kernel.size, 0); assert.equal(s.app._clientTrace.buildReplay.playing, 0);
});

// 파일 열기→동기 판독→현재 Player 조회→실제 Host 부착→닫기의 C++ 순서를 확인한다.
test('기록 파일의 실제 OS 수명은 ProcessForm 부착 복귀까지 유지된다', t => {
    const parent = path.resolve(os.tmpdir()), root = fs.mkdtempSync(path.join(parent, 'netstorm-replay-lease-'));
    t.after(() => fs.rmSync(root, { recursive: true, force: true }));
    const directory = path.join(root, 'Captures', 'BuildRecords', 'd'); fs.mkdirSync(directory, { recursive: true });
    fs.writeFileSync(path.join(directory, '0.rec'), 'gun (1.25, 2.5) canon=0 rotation=0 delta=0\n');
    let descriptor; const order = [];
    const file = new BuildReplayFile(root, { io: { ...fs,
        openSync: (...args) => { order.push('open'); descriptor = fs.openSync(...args); return descriptor; },
        closeSync: fd => { order.push('close'); return fs.closeSync(fd); },
    } });
    const s = scene(), attach = s.storage.processes.host.attach.bind(s.storage.processes.host);
    s.host.buildReplay = { openLatest: () => file.openLatest(), release: token => file.release(token) };
    s.storage.processes.host.attach = (...args) => { assert.ok(fs.fstatSync(descriptor).isFile()); order.push('attach'); return attach(...args); };
    assert.equal(dispatchElectronBuildReplayKey(s.app, { code: 0x760000 | InputCode.control }, s.host), true);
    assert.deepEqual(order, ['open', 'attach', 'close']); assert.throws(() => fs.fstatSync(descriptor), { code: 'EBADF' });
    s.kernel.clear();
    s.app._clientPlayers.records = () => { assert.ok(fs.fstatSync(descriptor).isFile()); throw new Error('현재 Player 조회 실패'); };
    assert.throws(() => dispatchElectronBuildReplayKey(s.app, { code: 0x760000 | InputCode.control }, s.host), /Player 조회 실패/);
    assert.deepEqual(order, ['open', 'attach', 'close', 'open', 'close']); assert.throws(() => fs.fstatSync(descriptor), { code: 'EBADF' });
});
