// AI 자금 검사는 실제 공유 Session·현재 Client TYPE·정상 건설 장면을 사용한다.
import fs from 'node:fs';
import path from 'node:path';
import assert from 'node:assert/strict';
import { GameFiles } from '../www/assets/game-files.js';
import { TaffArchive } from '../www/assets/taff.js';
import { loadClientWorldAssets } from '../www/core/client-world-assets.js';
import { RawCampaignSession } from '../www/core/raw-campaign-session.js';
import { parseFort } from '../www/assets/fort.js';
import { createFortTypes } from '../www/assets/type-flags.js';
import { SoundList } from '../www/audio/sound-list.js';
import { makeSkirmishEmptyWorldFort, makeSkirmishWorldPlan, buildSkirmishLaunch, createSkirmishSettings } from '../www/core/skirmish-setup.js';
import { readData, readDataMap, REPO_ROOT } from './helpers.mjs';

// 실제 일반 TYPE 우선순위로200/300 SP를 읽으며 별도 가격표를 만들지 않는다.
const GAME = loadClientWorldAssets(new GameFiles({ loose: readDataMap(['d/_shapes.shp', 'd/GIFCLOUD.COL', 'd/sunArcher.type', 'd/sunBlocker.type']), archives: [new TaffArchive(readData('netstorm.tarc'))] }));
// 원본 공통 fort는 읽기만 하고 시험용 빈 월드와 시작 계획만 별도로 만든다.
function readFort(name) { return new Uint8Array(fs.readFileSync(path.join(REPO_ROOT, 'assets/game-data/d', name + '.fort'))); }
// 실제 생성 입력600BYTE이며 독립 배치 검사 동안 다른 주기 전략은 오래 기다린다.
function aiSettings() {
    const bytes = new Uint8Array(600), view = new DataView(bytes.buffer);
    bytes.set(new TextEncoder().encode('AI funds'));
    for (const at of [0x220, 0x224, 0x228]) view.setFloat32(at, 100000, true); // 배치 결과를 만드는 건설/Kernel은 실제 시각대로 실행한다.
    view.setUint32(0x22c, 20000, true); view.setUint32(0x240, 1, true); return bytes;
}

// 실제2인 스커미시에서 충분한 예산으로 신전/워크샾을 건설·완공한 뒤 시험 대상 재고만 준비한다.
// aiServices(2026-12-24 E3011 추가): 실제 Session 의 ai 서비스에 덧붙일 선택 항목(난이도 조회 difficulty·테스트 자동 플레이 testPlay 등)이다. 생략하면 기존 장면과 같다.
export function aiProductionScene({ foundation = true, aiServices = {} } = {}) {
    const launch = buildSkirmishLaunch(createSkirmishSettings(), 7);
    launch.islands = [{ fort: 'LCA', territory: 0 }, { fort: 'LCA', territory: 1 }];
    launch.central = Uint8Array.of(54, 9, 0, 176, 0, 0); launch.mapSize = 1; // 시작 섬 후보 수가 바뀌어도 같은 중앙 지형에서 검사한다. (2027-01-02 WB04-E3097)
    const plan = makeSkirmishWorldPlan(launch, readFort), fort = parseFort(makeSkirmishEmptyWorldFort(readFort('FWOS9')), createFortTypes(GAME.typeTable));
    const mode = { demo: 0 }; // 실제 현재 데모 조회를 테스트별로 선택한다.
    const requests = []; // 명시 전송 입력은 실제 원문 요청 바이트를 보존하며 검사에서 같은 수신 본문으로 전달한다.
    const session = new RawCampaignSession(GAME, { read: () => { throw new Error('AI 자금 검사 외부 파일 요청'); } }, fort, 'Skirmish', {
        unixSeconds: () => 1700000000, soundNames: new SoundList(), carrierRequest: (target, packet) => requests.push({ target, packet: packet.slice() }),
        install: { translateYou: () => Uint8Array.of(89, 111, 117, 0), setConfig: () => {}, refreshWindowTitle: () => {}, resetCamera: () => {} },
        ownership: { refreshProduction: () => {}, themeMode: () => 0 }, deletion: { selected: () => 0 },
        assets: { postPop: { playImpactSound: () => {}, refreshProduction: () => {} }, queueCommand: () => {} }, player: { log: () => {} },
        sound: { wallSeconds: () => 0, play: () => 0, playOnceAt: () => 0, playLoopAt: () => 0, stop: () => {}, isPlaying: () => false },
        production: { allocationBytes: bytes => bytes.fill(0), effects: { configInt: () => 0 } }, motion: { path: { stepSound: () => {} } },
        construction: { refresh: () => {}, configInt: (_key, fallback) => fallback, wallSeconds: () => 0 }, missionOutcome: { demo: () => mode.demo },
        ai: { names: { language: () => 1, translate: text => text, substitute: text => text }, allocationBytes: bytes => bytes.fill(0), defaultName: () => 'AI funds', participation: { clearChat: () => {}, addChat: () => {}, sendAlliance: () => {} }, assertion: text => { throw new Error(text); }, skirmishWorld: () => plan, ...aiServices },
    });
    let number = 0, gameTime = 0; // 실제 Kernel에 전달할 단조 프레임/시각이다.
    const brains = new Map(); // 현재 실제 Player별 AI 본체만 참조한다.
    try {
        session.load(); session.buildSkirmishWorld(); const core = session.core();
        // 새 AI는 실제 생성/초기 갱신과 기술 등록을 통과한다.
        const addAi = owner => { const token = session.createAi(owner, aiSettings()), bytes = session.aiMemory().bytes(token); brains.set(owner, new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength)); session.addTechnology(owner, 'all'); return token; };
        const token = addAi(2), records = session.playerRecords(), technology = new DataView(records.buffer, records.byteOffset, records.byteLength).getUint32(2 * 180 + 0x9c, true);
        // 표시 SP와 내부 지갑이 서로 다른 입력임을 명시하고 실제 지갑 가산 API로 예산을 맞춘다.
        const wallet = owner => brains.get(owner).getInt32(0x2d8, true);
        const setWallet = (amount, owner = 2) => session.creditAiWallet(owner, amount - wallet(owner));
        setWallet(20000); session.setSp(1, 777); session.setSp(2, 5000);
        // 판정 결과를 강제하지 않고 실제 MayPlace가 허용하는 첫 위치만 고른다.
        const point = (type, accept = () => true) => {
            for (let y = 40; y < 108; y += 1) { // 해당 참가자 시작 섬/건설 범위의 실제 칸을 순서대로 확인한다.
                for (let x = 98; x < 158; x += 1) { // 앞선 건설을 피하는 추가 조건도 위치 선택에만 적용한다.
                    if (accept(x, y) && session.mayPlaceConstruction({ type, argument: 0, x, y, flags: 0, owner: 2, mode: 0 })) return { x, y };
                }
            }
            throw new Error('AI 자금 검사에서 정상 배치 가능한 위치 없음: ' + type);
        };
        // 일관된25ms 입력으로 실제 AI·Kernel을 실행한다. 다른 검사도 같은 단조 시계를 이어 쓴다.
        const step = (frames = 1) => {
            for (let index = 0; index < frames; index += 1) { // 프레임을 건너뛰거나 결과 상태를 직접 만들지 않는다.
                number += 1; gameTime = number * 0.025;
                session.runFrame({ game: gameTime, wall: gameTime, delta: 0.025, number }, false);
            }
        };
        // 일관된25ms 프레임으로 현재 건설이 끝날 때까지 실제 Kernel을 실행하며 상태/HP를 직접 쓰지 않는다.
        const advance = () => {
            const targets = session.world().objects().filter(row => row.object.owner === 2 && (core.pool.slot(row.sid)[40] & 1)).map(row => row.sid);
            for (let index = 0; index < 20000; index += 1) { //500초 한도 안에서 현재 대상의 정상 완공을 기다린다.
                if (targets.every(sid => !(core.pool.slot(sid)[40] & 1))) return;
                step();
            }
            throw new Error('AI 자금 검사 건설 완공500초 한도');
        };
        let workshop = 0; // 실제 완공한 생산 시설이며 미생성 장면은0이다.
        if (foundation) {
            for (const type of [123, 85]) { // 신전 뒤 워크샾을 정상 AI 배치와 비용 차감으로 만든다.
                const at = point(type); assert.equal(session.deployAi(2, type, at.x, at.y, 0, 0), true); advance();
                const built = session.world().objects().find(row => row.object.type === type && row.object.owner === 2);
                assert.ok(built); assert.equal(core.pool.slot(built.sid)[40] & 1, 0);
                if (type === 85) workshop = built.sid;
            }
        }
        // 기존 생산 등록과 같은 두 내용물 종류를 실제 공장에서 준비한다. 자금/건설 결과를 대신 만들지 않는다.
        const stock = type => {
            assert.ok(workshop);
            if (!session.priests().carrier.findContained(workshop, 0x10, type, 0)) session.createContained(workshop, type, 0, 0x10, 0x10, 0);
            return session.priests().carrier.findContained(technology, 8, type, 0) || session.createContained(technology, type, 0, 8, 0x10, 0);
        };
        // 실제 AI 관리가 고른 업그레이드 대기 한 건을 초기 전략 입력으로 준비한다.
        const queueUpgrade = () => {
            const body = brains.get(2), queue = session.aiMemory().bytes(body.getUint32(0x318, true));
            new DataView(queue.buffer, queue.byteOffset, queue.byteLength).setUint32(0, workshop, true);
            body.setUint32(0x314, 0, true); body.setUint32(0x320, 1, true); body.setUint32(0x2cc, 1, true); body.setFloat64(0x5a8, 0, true);
        };
        // 원문이 송신한 실제58h를 같은 Session의 고정 수신으로 전달한다. 수신 성공/효과를 대신 만들지 않는다.
        const flushRequests = () => {
            for (const { target, packet } of requests.splice(0)) { // 이 검사에서 다른 메시지를 임의 성공 처리하지 않는다.
                assert.equal(target, 9); assert.equal(packet[1], 0x58); session.receiveFixedConstructionPacket(0x00453d70, 2, packet);
            }
        };
        return { session, core, token, brains, technology, workshop, mode, addAi, wallet, setWallet, point, step, advance, stock, requests, queueUpgrade, flushRequests };
    } catch (error) { session.dispose(); throw error; }
}
