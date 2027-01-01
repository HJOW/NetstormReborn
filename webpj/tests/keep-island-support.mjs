// 21차 캠페인 시험이 함께 쓰는 도우미이다: 실제 자료와 원본 fort 로 화면 없는 세션을 만들고 스테이지 배치를 놓은 뒤 프레임을 돌린다.
// 사용: const run = openKeepIsland('KeepIsland1', { difficulty: 2 }); run.step(초); run.island.waves.phase; run.close(). (2026-12-29 E3056)
import fs from 'node:fs';
import path from 'node:path';
import { game } from './campaign-visual-session-support.mjs';
import { REPO_ROOT } from './helpers.mjs';
import { RawCampaignSession } from '../www/core/raw-campaign-session.js';
import { parseFort } from '../www/assets/fort.js';
import { createFortTypes } from '../www/assets/type-flags.js';
import { SoundList } from '../www/audio/sound-list.js';
import { ClientGameplayGlobals } from '../www/core/client-gameplay-globals.js';
import { findKeepIslandStage, makeKeepIslandWorldFort, parseKeepIslandStages } from '../www/core/keep-island-setup.js';

// 저장소의 파일을 바이트로 읽는다.
export const readRepo = (name) => new Uint8Array(fs.readFileSync(path.join(REPO_ROOT, name)));
// 공통 스테이지 자료와 기준 fort 이다.
export const stages = parseKeepIslandStages(readRepo('assets/keep-your-island/stages.json'), readRepo('assets/keep-your-island/endless.json')); // 끝의 KeepIsland7 이 무한 모드다.
export const baseFort = readRepo('assets/game-data/d/FWOS9.fort');

// 스테이지를 연다. override 로 자료의 일부(예: waves)를 바꿔 짧은 시험을 만들 수 있다.
export function openKeepIsland(name, { difficulty = 2, stage: override = {}, build = true } = {}) {
    const stage = { ...findKeepIslandStage(stages, name), ...override }, sections = [], pauses = [], statuses = [], records = [], diagnostics = [], told = [];
    const gameplay = new ClientGameplayGlobals(); gameplay.camera().initializeNativeRenderer(640, 480, 256, { value: 0 }, { value: 0 });
    const plan = { data: stages, stage, difficulty, status: (status) => { statuses.push(status); }, record: (wave) => { records.push(wave); } };
    const session = new RawCampaignSession(game, { read: () => { throw new Error('시험에서 읽지 않는 파일'); } }, parseFort(makeKeepIslandWorldFort(baseFort, stage), createFortTypes(game.typeTable)), stage.id, {
        gameplayGlobals: gameplay, unixSeconds: () => 1700000000, soundNames: new SoundList(),
        install: { translateYou: () => Uint8Array.of(89, 111, 117, 0), setConfig: () => {}, refreshWindowTitle: () => {}, resetCamera: () => {} }, ownership: { refreshProduction: () => {}, themeMode: () => 0 }, deletion: { selected: () => 0 },
        assets: { postPop: { playImpactSound: () => {}, refreshProduction: () => {} }, queueCommand: () => {} }, player: { log: () => {} }, sound: { wallSeconds: () => 0, play: () => 0, playOnceAt: () => 0, playLoopAt: () => 0, stop: () => {}, isPlaying: () => false },
        ai: { assertion: (text) => { diagnostics.push(text); }, keepIsland: () => plan },
        motion: { path: { stepSound: () => {} } }, unitLost: () => { told.push('unitLost'); }, factoryTell: (section) => { told.push(section); }, construction: { refresh: () => {}, configInt: (_key, fallback) => fallback, wallSeconds: () => 0 },
        missionOutcome: { demo: () => 0, tellBlocked: () => false, section: (section) => { sections.push(section); return true; }, closeTransient: () => {}, onSection: () => { pauses.push(sections.at(-1)); } },
    });
    session.load(); if (build) session.buildKeepIslandWorld();
    const owner = session.runScriptBody((value) => value), pool = owner.core.pool; let now = 0, number = 0;
    return {
        session, owner, pool, stage, plan, sections, pauses, statuses, records, diagnostics, told, island: session.keepIsland(),
        // 슬롯의 현재 값이다.
        at: (sid) => { const raw = pool.slot(sid), view = new DataView(raw.buffer, raw.byteOffset, raw.byteLength); return { type: raw[10], state: raw[11], x: view.getFloat32(14, true), y: view.getFloat32(18, true), hp: view.getInt32(26, true), owner: raw[34], frame: view.getUint32(36, true), quantity: view.getUint16(12, true) }; },
        // 초만큼 프레임을 돌린다. each(현재 초) 가 있으면 프레임마다 부르고 참을 돌려주면 멈춘다.
        step: (seconds, each = null, delta = 0.04) => {
            // 게임 시간을 delta씩 올려 지정 초만큼 프레임을 돌리고 each가 참이면 멈춘다.
            for (let left = Math.round(seconds / delta); left > 0; left -= 1) { now += delta; number += 1; session.runFrame({ game: now, wall: now, number, delta }, false); if (each?.(now)) return; }
        },
        now: () => now, close: () => { session.dispose(); },
    };
}
