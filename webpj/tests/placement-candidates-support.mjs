// 배치 가능 좌표 조회(WB/EL-MCP-1) 시험의 실제 TheWarBegins 월드·커서·입력 장면이다. webpj와 elecpj 시험이 함께 쓴다. (2026-12-23 WB/EL-MCP-1)
import { createHash } from 'node:crypto';
import { parseFort } from '../www/assets/fort.js';
import { createFortTypes } from '../www/assets/type-flags.js';
import { TypeTable } from '../www/assets/type-table.js';
import { decodeOriginalText } from '../www/assets/text-encoding.js';
import { GamePalette } from '../www/assets/palette.js';
import { GameAssets } from '../www/assets/game-assets.js';
import { ARCHIVE_PATH } from '../www/assets/game-data.js';
import { TaffArchive } from '../www/assets/taff.js';
import { SoundList } from '../www/audio/sound-list.js';
import { CampaignGameWorld } from '../www/core/campaign-game-world.js';
import { bindCampaignUserInputServices } from '../www/core/campaign-user-input-services.js';
import { CampaignUserInput } from '../www/core/campaign-user-input.js';
import { InputCode, InputQueue } from '../www/core/input-queue.js';
import { ClientGameplayGlobals } from '../www/core/client-gameplay-globals.js';
import { realCaptureAssets } from './capture-assets-support.mjs';
import { loadOriginalForts, readData } from './helpers.mjs';
import assert from 'node:assert/strict';

// 실제 캡처 자산의 표와 자료, 팔레트로 만든 게임 자산이다.
const data = realCaptureAssets(), game = new GameAssets(data.table, data.database, GamePalette.parse(readData('d/GIFCLOUD.COL')));
// 미션 요새를 꺼내 읽을 원본 아카이브이다.
const archive = new TaffArchive(readData(ARCHIVE_PATH));
// 원본 요새 목록에서 찾은 The War Begins 항목이다.
const entry = loadOriginalForts(archive).find((candidate) => /thewarbegins.fort$/iu.test(candidate.source));
// 예상하지 않은 외부 장치는 호출된 자리에서 중단한다.
const forbidden = (name) => () => { throw new Error(`외부 장치 미연결: ${name}`); };

// 실제 월드·커서·입력을 한 번 만든다. app은 조회 함수가 읽는 _campaignWorld·_layout만 가진 값이다.
export function scene() {
    const types = createFortTypes(TypeTable.fromArchive(archive, decodeOriginalText)), fort = parseFort(entry.bytes, types);
    const gameplay = new ClientGameplayGlobals(), queue = new InputQueue(), sent = [], mouse = { x: 0, y: 0 };
    gameplay.camera().initializeNativeRenderer(1024, 768, 256, { value: 0 }, { value: 0 });
    const localLogin = { configInt: (_key, fallback) => fallback, wallSeconds: () => 100.25, clock: () => 100250, log: () => {}, refresh: () => {}, playerUiBusy: () => false, playerNotice: () => {} };
    const services = {
        gameplayGlobals: gameplay, localLogin, unixSeconds: () => 1700000000, soundNames: new SoundList(), carrierRequest: forbidden('전송'), paused: () => false,
        install: { translateYou: () => Uint8Array.of(89, 111, 117, 0), setConfig: () => {}, refreshWindowTitle: () => {} },
        ownership: { refreshProduction: () => {}, themeMode: () => 0 }, assets: { postPop: { playImpactSound: () => {} }, queueCommand: (...args) => queue.pushCommand(...args) },
        construction: { refresh: () => {}, wallSeconds: () => 100.25 }, motion: { path: { stepSound: () => {} } },
        sound: { wallSeconds: () => 0, play: () => 1, playOnceAt: () => 1, playLoopAt: () => 1, stop: () => {}, isPlaying: () => false },
        missionOutcome: { demo: () => 0 }, player: { log: () => {} }, ai: { assertion: forbidden('AI 진단'), participation: { addChat: () => {}, clearChat: () => {} } },
        surfaceDisplay: { suppressed: () => false, invalidate: () => {} }, traceObject: () => {},
        cameraCommit: (context) => { const pixels = context.camera.target().pixels; context.camera.applyPixelsToRendererAndSnapshot(pixels[0], pixels[1]); },
    };
    const world = new CampaignGameWorld(game, { read: forbidden('파일') }, fort, 'thewarbegins', services, { x: 1024, y: 768 });
    const session = world.session();
    world.startLocalConnection(); session.pumpLocalConnection(); session.pollLocalConnectionState(); session.pumpLocalConnection(); assert.equal(world.completeLocalConnection(), true);
    const cursor = session.cursor(), drop = session.cursorDropSettings();
    cursor.setEffects({ lifecycle: { highlight: () => {}, selectCursor: () => {}, closePopups: () => {}, translate: (text) => text, measure: (text) => [text.length * 8, 16], mouse: () => mouse },
        placement: { gumpAt: () => 0, invalidate: () => {} },
        drop: { showSp: () => {}, battleRefresh: () => {}, refresh: () => {}, closeGump: () => {} },
        send: (target, packet) => { sent.push({ target, packet: Uint8Array.from(packet) }); } });
    cursor.snapToGrid.value = 1;
    bindCampaignUserInputServices({ paused: () => false, traceObject: () => {}, drawNativePathMarker: forbidden('이동 진단 표시'), presentNativeCursorClear: forbidden('커서 즉시 출력') }, world, () => {}, forbidden('희생 Tell'));
    const input = new CampaignUserInput(world, { readInt: (name) => ({ value: name === 'cursorSnapToGrid' ? 1 : -1 }) }, { paused: () => false, queue });
    const app = { _campaignWorld: world, _layout: { logicalWidth: 1024, logicalHeight: 768 } };
    return { world, session, cursor, drop, input, sent, mouse, app, core: session.core() };
}

// 조회 전후로 비교할 게임 상태다: 객체 풀 전체 바이트(재고·미리보기 객체 포함)·게임/CRT 난수·커서 Drop·배치 상태의 값 필드·송신 수.
export function stateDigest(s) {
    const hash = createHash('sha256'), pool = s.core.pool;
    // 풀의 모든 슬롯 바이트를 해시에 더한다.
    for (let sid = 0; sid < pool.capacity; sid++) hash.update(pool.slot(sid));
    const fields = (value) => Object.fromEntries(Object.entries(value).filter(([key, field]) => key !== 'sharedScreenOrigin' && (typeof field !== 'object' || ArrayBuffer.isView(field))).map(([key, field]) => [key, ArrayBuffer.isView(field) ? Array.from(field) : field]));
    return { pool: hash.digest('hex'), random: (() => { const random = s.session.randomGlobals(); assert.ok(random.game && random.crt, '실제 난수 owner'); return JSON.stringify([random.game.state, random.crt.state, random.gameMode]); })(), drop: fields(s.drop), placement: fields(s.cursor.placement), packets: s.sent.length };
}

// 조회 후보를 실제 커서 갱신과 좌클릭으로 놓아 건설 요청이 나가는지 본다.
export function placeAt(s, candidate) {
    s.mouse.x = candidate.x; s.mouse.y = candidate.y; s.cursor.update(candidate.x, candidate.y);
    assert.equal(s.drop.legal, 1, `조회 좌표 ${candidate.x},${candidate.y}의 실제 허용`);
    const before = s.sent.length;
    s.input.updateCursor({ code: InputCode.leftButton, x: candidate.x, y: candidate.y }); s.input.event({ code: InputCode.leftButton, x: candidate.x, y: candidate.y });
    assert.equal(s.sent.length, before + 1, '건설 요청 송신'); const packet = s.sent.at(-1).packet;
    assert.deepEqual([packet[0], packet[1]], [1, 0x3e]); return packet;
}

// 실제 기술 부모에 바로 쓸 수 있는 다리 하나를 만들어 커서로 집는다. 반환은 다리 TYPE이다.
export function holdBridge(s) {
    const technology = s.session.currentTechnologyParent(); assert.ok(technology, '현재 기술 부모');
    const bridgeType = s.core.bridgeState.bridgeType, bridge = s.cursor.contents.create(technology, bridgeType, 0, 0x40, 0x10, 0);
    s.core.pool.slot(bridge)[30] = 2; // 생산 유지의 quickBridges처럼 바로 쓸 수 있는 다리다.
    s.cursor.take(bridge, 0); assert.equal(s.drop.preview, bridge); assert.equal(s.drop.lockDepth, 0);
    return bridgeType;
}
// 실제 커서 판정으로 처음 허용되는 화면점을 찾아 그 위에 마우스를 둔다(조회의 중심). 없으면 null 이다.
export function moveToFirstLegal(s) {
    // 화면을 훑어 처음으로 배치가 허용되는 지점에 마우스를 놓는다.
    for (let y = 40; y < 740; y += 11) for (let x = 100; x < 1000; x += 16) { s.cursor.update(x, y); if (s.drop.legal) { s.mouse.x = x; s.mouse.y = y; return { x, y }; } }
    return null;
}
// 내 워크샾에 윈드 타워(142)를 만들어 집고, 허용 칸이 생기도록 에너지(제네레이터 76)·윈드 원소(윈드 배터리 75) 공급원을 원본 MayPlace 위치에 놓는다.
// campaign-wind-tower.test.mjs 의 준비와 같은 순서다. 반환은 유닛 TYPE이다.
export function holdWindTower(s) {
    s.session.setSp(1, 5000); s.session.addTechnology(1, s.core.types[142].name);
    // 공급원 둘을 지면의 첫 허용 칸에 실제 Pop으로 둔다.
    for (const [type, theme] of [[76, 0], [75, 2]]) {
        let placed = false;
        // 지도 칸을 훑어 배치 가능한 첫 위치에 공급원 객체를 놓는다.
        for (let y = 20; y < 236 && !placed; y++) for (let x = 20; x < 236 && !placed; x++) {
            if (!s.session.mayPlaceConstruction({ type, argument: 0, x, y, flags: 0, owner: 1, mode: 0 })) continue;
            const sid = s.session.world().create(type, theme); s.core.owner.set(sid, 1); s.session.world().pop(sid, x, y, 0); placed = true;
        }
        assert.ok(placed, `공급원 ${type}`);
    }
    const factory = s.core.bookkeeping.ownerFactories[1].items()[0]; assert.ok(factory, '내 워크샾');
    s.cursor.take(s.cursor.contents.create(factory, 142, 0, 8, 0x10, 3), 0x41);
    return 142;
}
