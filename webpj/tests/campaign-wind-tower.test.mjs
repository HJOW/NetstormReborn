// CPP1534 `CampaignWindTower_RightClick`의 JS 대응 통합 시험이다. 원시 저장에 준비 부품을 넣은 TheWarBegins를 실제 월드로 읽고,
// 로컬 로그인 전송·UserInput 우클릭 회전·좌클릭 Drop(25BYTE)·Session 수신(29BYTE)·Builder 완공·윈드 타워 4면 방어까지 한 흐름으로 잇는다.
// 새 게임 규칙 없이 구성 요소(커서 Drop·건설 진행·rawWindTowerDefense)를 실제 호출 순서로 연결한다. (2026-12-22 WB/EL-CP1546-4)
import test from 'node:test';
import assert from 'node:assert/strict';
import { parseFort, refreshFortObjectRecords, SECTION_NAMES } from '../www/assets/fort.js';
import { createFortTypes, TypeFlag1, TypeFlag2 } from '../www/assets/type-flags.js';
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
import { PacketConnection, RawPacketDispatch } from '../www/core/raw-packet-dispatch.js';
import { findAttachedProcess } from '../www/core/raw-wind-aviary-process.js';
import { RawPathProcess } from '../www/core/raw-path-process.js';
import { rawWindTowerDefense } from '../www/core/raw-special-damage.js';
import { realCaptureAssets } from './capture-assets-support.mjs';
import { loadOriginalForts, readData } from './helpers.mjs';

// 실제 캡처 자산의 표와 자료, 팔레트로 만든 게임 자산이다.
const data = realCaptureAssets(), game = new GameAssets(data.table, data.database, GamePalette.parse(readData('d/GIFCLOUD.COL')));
// 미션 요새를 꺼내 읽을 원본 아카이브이다.
const archive = new TaffArchive(readData(ARCHIVE_PATH));
// 원본 요새 목록에서 찾은 The War Begins 항목이다.
const entry = loadOriginalForts(archive).find((candidate) => /thewarbegins.fort$/iu.test(candidate.source));
// 예상하지 않은 외부 장치는 호출된 자리에서 중단한다.
const forbidden = (name) => () => { throw new Error(`외부 장치 미연결: ${name}`); };

// cpppj tests/ReadyConstructionInput.h의 원시 저장 스캔을 그대로 옮긴다: 공장(factory) 객체의 내용물 목록 끝에 준비 항목(ready) 하나를 삽입한 섹션을 만든다.
// 사용: addReadyConstructionInput(fort, types, 124, 142). 섹션 0의 저장 형식은 건드리지 않고 Chaff와 Terr00~19만 바꾼 뒤 객체 해석을 다시 만든다. (2026-12-22 WB/EL-CP1546-4)
function addReadyConstructionInput(fort, types, factory, ready) {
    const storedOf = (type) => (fort.hasTypeConversion ? fort.typeConversion.indexOf(type) : type);
    const readyStored = storedOf(ready), readyType = types.records[ready]; assert.ok(readyStored >= 0, '준비 타입의 저장 번호');
    const payload = [readyStored];
    if (readyType.flags1 & TypeFlag1.saveQA) payload.push(0);
    if (readyType.flags1 & TypeFlag1.saveQB) payload.push(0, 0);
    const required = readyType.contentListFlags || types.records[factory].containerListFlags;
    if (!required) payload.push(0x10); else assert.ok(required & 0x10, '부모/내용물의 실제 목록은 10이어야 한다');
    if (readyType.flags1 & TypeFlag1.container) payload.push(0);
    let applied = 0;
    const sectionNames = ['Chaff', ...SECTION_NAMES.slice(SECTION_NAMES.length - 20)];
    // 원래 객체 스트림을 같은 폭으로 읽어 공장 내용물 개수와 끝 위치만 찾는다.
    for (const name of sectionNames) {
        const index = SECTION_NAMES.indexOf(name), bytes = fort.sections[index];
        if (!bytes || !bytes.length) continue;
        const patches = [];
        let position = 0;
        const byte = () => { assert.ok(position < bytes.length, `${name} 원시 BYTE 소진`); return bytes[position++]; };
        const word = () => { const low = byte(); return low | (byte() << 8); };
        const version = byte();
        const convert = (stored) => (stored >= 0xf6 ? types.bridgeType : (fort.hasTypeConversion ? fort.typeConversion[stored] : stored));
        const quantities = (flags) => { if (flags & TypeFlag1.saveQA) byte(); if (flags & TypeFlag1.saveQB) word(); };
        // 저장 스트림의 부모 내용물을 재귀로 읽어 넘기며 끝 위치를 찾는 도우미이다.
        const contents = (parent, selected) => {
            const countAt = position, count = byte();
            // 기존 형제/하위 내용물을 소비해 끝 위치를 찾는다.
            for (let item = 0; item < count; item += 1) {
                const stored = byte(), kind = fort.hasTypeConversion && stored < 0xf6 ? fort.typeConversion[stored] : stored, type = types.records[kind];
                assert.ok(kind, '내용물 타입 0');
                quantities(type.flags1);
                if (!type.contentListFlags && !types.records[parent].containerListFlags) byte();
                if (type.flags1 & TypeFlag1.container) contents(6, false);
            }
            if (selected) patches.push({ countAt, end: position, count });
        };
        // 저장 순서의 모든 청크를 소비한다.
        while (position < bytes.length) {
            assert.equal(byte(), 99, '청크 표지');
            for (let count = word(); count !== 0; count -= 1) {
                byte(); // 청크 내 배치
                const stored = byte(), kind = convert(stored);
                if (!kind) { assert.equal(byte(), 0); continue; }
                if (kind === types.islandType) { byte(); continue; }
                const type = types.records[kind];
                if (type.flags1 & TypeFlag1.saveFrame) byte();
                quantities(type.flags1);
                if (type.flags2 & TypeFlag2.bridge) byte();
                if (version === 0) byte();
                if (version > 1 && (type.flags2 & TypeFlag2.factory)) byte();
                if (version > 0 && (type.flags2 & TypeFlag2.ownerSavedMask)) byte();
                if (type.flags1 & TypeFlag1.container) contents(kind, kind === factory);
            }
        }
        if (!patches.length) continue;
        const next = Array.from(bytes);
        // 뒤 위치부터 삽입해 앞 위치를 보존한다.
        for (const patch of patches.reverse()) { next[patch.countAt] = patch.count + 1; next.splice(patch.end, 0, ...payload); applied += 1; }
        fort.sections[index] = Uint8Array.from(next);
    }
    assert.ok(applied > 0, '준비 입력의 실제 원시 공장');
    refreshFortObjectRecords(fort, types);
}

// cpppj GeneralConstructionPoint: 첫 공장과 5~15칸 떨어진 같은 Graph의 3×3 지면을 지도 순서로 찾는다.
function generalConstructionPoint(core, owner) {
    const factory = core.bookkeeping.ownerFactories[owner].items()[0];
    assert.ok(factory, '실제 공장');
    const raw = core.pool.slot(factory), view = new DataView(raw.buffer, raw.byteOffset, raw.byteLength);
    const fx = Math.trunc(view.getFloat32(14, true) + 0.9999), fy = Math.trunc(view.getFloat32(18, true) + 0.9999);
    const surface = core.hash.cell(0, fx, fy); assert.ok(surface, '공장 표면');
    const graph = core.pool.slot(surface)[30];
    // 원본 지도 순서로 후보를 읽는다.
    for (let y = 4; y < 248; y += 1) for (let x = 4; x < 248; x += 1) {
        const distance = Math.abs(x - fx) + Math.abs(y - fy);
        if (distance < 5 || distance > 15) continue;
        let free = true;
        // 3×3 전체 지면과 점유 비트를 확인한다.
        for (let dy = 0; dy < 3 && free; dy += 1) for (let dx = 0; dx < 3; dx += 1) {
            const sid = core.hash.cell(0, x + dx, y + dy), spot = core.spots[(y + dy) * 256 + x + dx];
            if (!sid || core.pool.slot(sid)[30] !== graph || !(spot & 6) || (spot & 0x38)) { free = false; break; }
        }
        if (free) return { x: x + 2, y: y + 2 };
    }
    throw new Error('일반 건설 지면 부재');
}

// cpppj CommandPlacementPoint: 후보 주변에서 실제 MayPlace가 처음 허용하는 좌표다.
function commandPlacementPoint(session, owner) {
    const base = generalConstructionPoint(session.core(), owner);
    // 주변 후보를 실제 현재 MayPlace에 전달한다.
    for (let dy = -8; dy <= 8; dy += 1) for (let dx = -8; dx <= 8; dx += 1) {
        if (session.mayPlaceConstruction({ type: 75, argument: 0, x: base.x + dx, y: base.y + dy, flags: 0, owner, mode: 0 })) return { x: base.x + dx, y: base.y + dy };
    }
    throw new Error('현재 MayPlace가 허용하는 지면 부재');
}

// 실제 운반 경로를 끝까지 진행하고 건설 Form/표시를 완공까지 실행한다(cpppj FinishGeneralConstruction).
function finishGeneralConstruction(session, builder, target) {
    const core = session.core(), form = findAttachedProcess(core.pool, builder, 23); assert.ok(form, '운반 경로 Form');
    const path = core.processes.fromForm(form); assert.ok(path instanceof RawPathProcess);
    const pid = core.kernel.find(path), began = core.processState.now;
    // 도착이 경로를 지우거나 PID를 재사용하면 이전 주소를 더 읽지 않는다.
    for (let step = 0; step < 4000 && core.kernel.get(pid) === path; step += 1) { core.processState.now = began + step * 0.02; path.runFrame(); }
    assert.ok(core.pool.slot(builder)[11] & 3);
    const construction = findAttachedProcess(core.pool, target, 30), visualForm = findAttachedProcess(core.pool, target, 17);
    assert.ok(construction && visualForm);
    const process = core.processes.fromForm(construction), visual = core.processes.fromForm(visualForm); assert.ok(process && visual);
    const end = process.fields.end;
    session.prepareFrame({ game: end + 0.001, wall: 0, delta: 0.601, number: 1 }, true); process.runFrame();
    assert.equal(core.pool.slot(target)[40] & 1, 0); assert.equal(core.pool.slot(target)[11] & 7, 0);
    const slot = core.pool.slot(target);
    assert.equal(new DataView(slot.buffer, slot.byteOffset, slot.byteLength).getUint32(26, true), core.types[slot[10]].maxHitPoints);
    assert.equal(findAttachedProcess(core.pool, target, 30), 0);
    visual.runFrame(); assert.equal(findAttachedProcess(core.pool, target, 17), 0);
}

// 실제 저장 자료·로컬 로그인·UserInput 우클릭 회전·25BYTE/29BYTE·완공·4면 방어를 방향별로 독립 실행한다.
for (const direction of [0, 2, 4, 6]) {
    test(`CampaignSession TheWarBegins: 윈드 타워 우클릭 방향 ${direction} 건설과 4면 방어`, () => {
        const types = createFortTypes(TypeTable.fromArchive(archive, decodeOriginalText));
        const fort = parseFort(entry.bytes, types);
        addReadyConstructionInput(fort, types, 124, 142);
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
        try {
            const session = world.session();
            world.startLocalConnection(); session.pumpLocalConnection(); session.pollLocalConnectionState(); session.pumpLocalConnection(); assert.equal(world.completeLocalConnection(), true);
            const core = session.core(), cursor = session.cursor(), drop = session.cursorDropSettings();
            cursor.setEffects({ lifecycle: { highlight: () => {}, selectCursor: () => {}, closePopups: () => {}, translate: (text) => text, measure: (text) => [text.length * 8, 16], mouse: () => mouse },
                placement: { gumpAt: () => 0, invalidate: () => {} },
                drop: { showSp: () => {}, battleRefresh: () => {}, refresh: () => {}, closeGump: () => {} },
                send: (target, packet) => { sent.push({ target, packet: Uint8Array.from(packet) }); } });
            cursor.snapToGrid.value = 1;
            session.setSp(1, 5000); session.addTechnology(1, core.types[142].name);
            // 에너지 공급(제네레이터 76)과 윈드 원소 공급(윈드 배터리 75)을 실제 Pop으로 놓는다.
            const energyAt = commandPlacementPoint(session, 1), energy = session.world().create(76, 0); core.owner.set(energy, 1); session.world().pop(energy, energyAt.x, energyAt.y, 0);
            const windAt = commandPlacementPoint(session, 1), wind = session.world().create(75, 2); core.owner.set(wind, 1); session.world().pop(wind, windAt.x, windAt.y, 0);
            bindCampaignUserInputServices({ paused: () => false, traceObject: () => {}, drawNativePathMarker: forbidden('이동 진단 표시'), presentNativeCursorClear: forbidden('커서 즉시 출력') },
                world, () => {}, forbidden('희생 Tell'));
            const input = new CampaignUserInput(world, { readInt: (name) => ({ value: name === 'cursorSnapToGrid' ? 1 : -1 }) }, { paused: () => false, queue });
            const factory = core.bookkeeping.ownerFactories[1].items()[0];
            const form = cursor.contents.create(factory, 142, 0, 8, 0x10, 3);
            cursor.take(form, 0x41);
            // 허용되는 실제 칸을 찾아 마우스를 옮긴다(cpppj CursorPlacementPoint).
            const placement = cursor.placement; let point = null;
            // 건설 가능한 지도 칸을 훑어 첫 배치 지점을 찾는다.
            for (let y = 4; y < 248 && !point; y += 1) for (let x = 4; x < 248 && !point; x += 1) {
                if (!session.energySupply().evaluate('', x, y, drop.type, drop.localPlayer).value) continue;
                if (!session.mayPlaceConstruction({ type: drop.type, argument: drop.argument, x, y, flags: drop.direction, owner: drop.localPlayer, mode: 1 })) continue;
                mouse.x = x * 16 - placement.screenOriginX() - placement.hotspotX + Math.trunc(placement.imageWidth / 2);
                mouse.y = y * 11 - placement.screenOriginY() - placement.hotspotY + Math.trunc(placement.imageHeight / 2);
                cursor.update(mouse.x, mouse.y); if (drop.legal) point = { x, y };
            }
            assert.ok(point, '현재 실제 커서 허용 위치');
            // 실제 UserInput 우클릭이 현재 커서 방향을 한 단계(2)씩 돌린다.
            for (let turn = 0; turn < direction / 2; turn += 1) input.event({ code: InputCode.rightButton, x: mouse.x, y: mouse.y });
            assert.equal(drop.direction, direction);
            input.updateCursor({ code: InputCode.leftButton, x: mouse.x, y: mouse.y }); input.event({ code: InputCode.leftButton, x: mouse.x, y: mouse.y });
            assert.equal(sent.length, 1);
            const packet = sent[0].packet, view = new DataView(packet.buffer, packet.byteOffset, packet.byteLength);
            assert.deepEqual([packet[0], packet[1], packet[4], packet[15]], [1, 0x3e, 142, direction]);
            assert.deepEqual([view.getFloat32(5, true), view.getFloat32(9, true)], [point.x, point.y]);
            // 서버 수신기가 같은 25BYTE를 분배해 29BYTE 배치 통지를 만든다.
            const dispatch = new RawPacketDispatch({ now: () => 77, record: () => {}, terminate: forbidden('연결 종료'), close: forbidden('연결 닫기'), release: forbidden('연결 반납') });
            session.registerConstructionCommands(dispatch);
            assert.equal(dispatch.dispatch(new PacketConnection({ sender: 1 }), packet), true);
            const notice = session.construction().lastPacket(); assert.equal(notice.length, 29);
            const target = notice[27] | (notice[28] << 8);
            const builders = session.world().objects().filter(({ object }) => object.type === 134).map(({ sid }) => sid);
            assert.equal(builders.length, 1);
            finishGeneralConstruction(session, builders[0], target);
            const slot = core.pool.slot(target); assert.equal(slot[10], 142);
            assert.equal(new DataView(slot.buffer, slot.byteOffset, slot.byteLength).getUint32(0, true), 0x50ead0);
            const frame = new DataView(slot.buffer, slot.byteOffset, slot.byteLength).getUint32(36, true);
            assert.equal(core.frames[142].codes[frame].side, 'L'.charCodeAt(0) + direction / 2);
            const source = session.world().create(133, 2); core.owner.set(source, 2); // 실제 지상 객체 생성자와 현재 발자국을 사용한다.
            // 네 면 각각을 실제 좌표/프레임 기반 방어 몸체에 전달한다.
            for (const incoming of [0, 2, 4, 6]) {
                const x = point.x + (incoming === 2 ? 8 : incoming === 6 ? -8 : 0), y = point.y + (incoming === 4 ? 8 : incoming === 0 ? -8 : 0);
                session.world().pop(source, x, y, 0);
                assert.equal(rawWindTowerDefense(core.pool, core.types, core.frames, target, source), incoming === direction, `면 ${incoming}`);
                session.world().unpop(source, 0);
            }
            session.world().destroy(source, 0);
        } finally { world.dispose(); }
    });
}
