// 허용된1-1/1-3/1-5에서 아군 AI만 활성화하고 실제 자연 생산·완공과 매 프레임의 지갑을 관찰한다.
/* global window */
import assert from 'node:assert/strict';
import { RawMissionAiSettings, MISSION_AI_SETTINGS_SIZE } from '../../webpj/www/core/raw-mission-ai-settings.js';
import { AI_SETTINGS_ALLY_MASK_OFFSET } from '../../webpj/www/core/ai-alliance-side.js';
import { waitForAiUi, clickAiUiLabel } from './ai-production-ui.mjs';

// 현재 실제 Start 직후에만 이름/동맹/기술/자금을 보존하며 아군 AI를 만든다.
async function enableAlly(page, mission) {
    const defaults = new Uint8Array(MISSION_AI_SETTINGS_SIZE);
    new RawMissionAiSettings({ stuffRefreshRate: 3, startingSp: 2500 }, { get: () => '' }).initialize(defaults);
    await page.evaluate(({ defaults, allyOffset, mission }) => {
        const app = window.netstorm, prepare = app._prepareCampaignMissionStart;
        app._prepareCampaignMissionStart = function (...args) {
            const start = prepare.apply(this, args), original = start.start;
            start.start = function (...values) {
                const result = original.apply(this, values);
                if (app._clientGuide.current().script.name.toLowerCase() !== mission.toLowerCase()) throw new Error('자연 AI 검사의 허용 미션 불일치');
                const session = app._campaignWorld.session(), owner = session.localOwner(), records = session.playerRecords(), players = new DataView(records.buffer, records.byteOffset, records.byteLength);
                const name = records.subarray(owner * 180 + 12, owner * 180 + 44), nul = name.indexOf(0), length = Math.min(nul < 0 ? name.length : nul, 29);
                const snapshot = () => ({ money: session.sp(owner), allies: players.getUint32(owner * 180 + 0x54, true), name: Array.from(records.subarray(owner * 180 + 12, owner * 180 + 12 + length)), technology: Array.from({ length: session.core().types.length - 1 }, (_, index) => Boolean(session.findTechnology(owner, index + 1))) });
                const before = snapshot(), existing = session.participation().brain(owner); let token = existing;
                if (!token) {
                    const bytes = new Uint8Array(defaults), view = new DataView(bytes.buffer); bytes.fill(0, 0, 30); bytes.set(name.subarray(0, length), 0); bytes[0x1e] = 0;
                    view.setFloat32(0x224, session.missionAiSettings().stuffRefreshRate, true); view.setUint32(0x22c, Math.max(0, Math.min(0x7fffffff, Math.trunc(before.money))), true); view.setUint32(allyOffset, before.allies, true);
                    token = session.createAi(owner, bytes);
                }
                window.netstormNaturalAlly = { owner, token, before, after: snapshot(), brain: session.participation().brain(owner) }; return result;
            };
            return start;
        };
    }, { defaults: Array.from(defaults), allyOffset: AI_SETTINGS_ALLY_MASK_OFFSET, mission });
}

// 실제 Host의 생산 대기 Regular를 읽고 원래 호출/효과/반환은 그대로 유지한다.
async function observeProduction(page) {
    await page.evaluate(() => {
        const app = window.netstorm, session = app._campaignWorld.session(), core = session.core(), host = core.processes, attach = host.attachRegular;
        const initial = {}; // 시작 fort의 유닛을 새 생산으로 합산하지 않는다.
        // 시작할 때 있던 객체를 표시해 새로 생산된 유닛과 구별한다.
        for (const row of session.world().objects()) initial[`${row.sid}:${row.object.type}:${row.object.owner}`] = true;
        const observation = { frames: 0, minimum: {}, maximum: {}, reservations: [], completed: [], samples: [], seen: initial, terminal: null };
        window.netstormNaturalBudget = observation;
        host.attachRegular = function (...args) {
            const result = attach.apply(this, args), parent = args[1];
            if (result && parent) {
                const raw = core.pool.slot(parent), view = new DataView(raw.buffer, raw.byteOffset, raw.byteLength), flags = view.getUint16(20, true), kind = view.getUint16(18, true), container = view.getUint16(16, true);
                if (raw[10] < 74 && flags === 0x108 && kind < core.types.length) {
                    const records = session.playerRecords(), players = new DataView(records.buffer, records.byteOffset, records.byteLength);
                    for (let owner = 1; owner < 9; owner += 1) { // 실제 Player의 기술 부모와 같은 대기 내용물만 AI 생산으로 센다.
                        const token = session.participation().brain(owner);
                        if (!token || players.getUint32(owner * 180 + 0x9c, true) !== container) continue;
                        const body = session.aiMemory().bytes(token), wallet = new DataView(body.buffer, body.byteOffset, body.byteLength).getInt32(0x2d8, true), cost = core.types[kind].cost;
                        const enemy = owner !== session.localOwner() && session.alliances()[session.localOwner() * 9 + owner] === 0;
                        observation.reservations.push({ frame: observation.frames, owner, enemy, type: kind, cost, walletBeforeCharge: wallet });
                        if (cost > 0 && wallet < Math.trunc(Math.fround(cost))) throw new Error(`자연 AI 생산 예산 부족: owner${owner} TYPE${kind} ${wallet}/${cost}`);
                    }
                }
            }
            return result;
        };
        // 종료 시 실제 Host 원본을 되돌리기 위한 검사 전용 반납 함수다.
        window.netstormNaturalRestore = () => { host.attachRegular = attach; };
    });
}

// 자금/전략/재고/생산 선택을 고정하지 않고 같은 제품의 실제 모든 프레임과 렌더러를 실행한다.
export async function runAiNaturalBudgetUi(page, { url, screenshot, mission = 'SaveTheIsland', expectProduction = true, limit = 12000, progress = () => {} }) {
    if (!['TheWarBegins', 'SaveTheIsland', 'ThunderingPower'].includes(mission)) throw new Error('자연 AI 자금 검사는 허용된1-1/1-3/1-5만 실행한다.');
    await page.goto(url); await page.waitForFunction(() => ['title', 'clickToStart'].includes(window.netstorm?.state), null, { timeout: 120000 });
    await waitForAiUi(page, () => window.netstorm.state === 'clickToStart'); await page.locator('canvas').click({ position: { x: 1, y: 1 } }); await waitForAiUi(page, () => window.netstorm.state === 'mainMenu');
    await enableAlly(page, mission); await page.evaluate(mission => window.netstorm._beginCampaignFromDialog(mission), mission);
    // 1-5는 두 장 브리핑이라 A1. 단추로 둘째 장에 간다(2026-12-25 E3013, EL-AIPROD-2).
    await waitForAiUi(page, () => window.netstorm._mainMenu.dialog?.buttons?.some(button => button.label === 'Play Mission' || button.command?.argument === 'A1.'));
    const next = await page.evaluate(() => window.netstorm._mainMenu.dialog.buttons.find(button => button.command?.name === 'Tell' && button.command.argument === 'A1.')?.label);
    if (next) { await clickAiUiLabel(page, next); await waitForAiUi(page, () => window.netstorm._mainMenu.dialog?.buttons?.some(button => button.label === 'Play Mission')); }
    await observeProduction(page); await clickAiUiLabel(page, 'Play Mission');
    const activation = await page.evaluate(() => window.netstormNaturalAlly); assert.ok(activation?.token); assert.equal(activation.brain, activation.token); assert.deepEqual(activation.after, activation.before);
    try {
        for (let frame = 0; frame < limit; frame += 200) { //200프레임 각각의25ms 입력을 생략하지 않고 관측한다.
            const state = await page.evaluate(async count => {
                const observation = window.netstormNaturalBudget;
                for (let index = 0; index < count; index += 1) { // 원래 프레임 완료 뒤 현재 본체만 읽는다.
                    const app = window.netstorm; await app.stepFixedFrames(1); observation.frames += 1;
                    const session = app._campaignWorld.session(), core = session.core();
                    for (let owner = 1; owner < 9; owner += 1) { // 반납한 AI는 현재 Player 조회에서 자연스럽게 제외한다.
                        const token = session.participation().brain(owner); if (!token) continue;
                        const body = session.aiMemory().bytes(token), wallet = new DataView(body.buffer, body.byteOffset, body.byteLength).getInt32(0x2d8, true);
                        observation.minimum[owner] = Math.min(observation.minimum[owner] ?? wallet, wallet); if (wallet < 0) throw new Error(`자연 AI 음수 지갑 owner${owner}: ${wallet}`);
                        observation.maximum[owner] = Math.max(observation.maximum[owner] ?? wallet, wallet);
                    }
                    if (observation.frames % 100 === 0) {
                        for (const row of session.world().objects()) { // 실제 새 유료 유닛의 정상 완공만 기록한다.
                            const { sid, object } = row, key = `${sid}:${object.type}:${object.owner}`, raw = core.pool.slot(sid), type = core.types[object.type];
                            const enemy = object.owner > 0 && object.owner < 9 && object.owner !== session.localOwner() && session.alliances()[session.localOwner() * 9 + object.owner] === 0;
                            if (observation.seen[key] || !enemy || !type || !(type.flags2 & 0x70000) || !(type.cost > 0) || (raw[11] & 15) || (raw[40] & 1)) continue;
                            observation.seen[key] = true; observation.completed.push({ frame: observation.frames, sid, type: object.type, owner: object.owner, cost: type.cost });
                        }
                    }
                    const buttons = app._mainMenu.dialog?.buttons?.map(button => button.label) ?? [];
                    if (buttons.some(label => ['Next Mission', 'Leave Mission'].includes(label))) { observation.terminal = buttons; break; }
                }
                const sample = { frames: observation.frames, time: window.netstorm._gameClock.gameSeconds(), reservations: observation.reservations.length, enemyReservations: observation.reservations.filter(row => row.enemy).length, completed: observation.completed.length, minimum: { ...observation.minimum }, maximum: { ...observation.maximum }, terminal: observation.terminal }; observation.samples.push(sample); return sample;
            }, Math.min(200, limit - frame));
            if (state.frames % 2000 === 0 || state.terminal) progress(state); if (state.terminal) break;
            // 1-5의 중간 시간 안내는 항복하지 않는 닫기(DoNothing) 단추만 누른다.
            const safe = await page.evaluate(() => window.netstorm._mainMenu.dialog?.buttons?.findLast?.(button => button.command?.name === 'DoNothing')?.label);
            if (safe) await clickAiUiLabel(page, safe);
        }
        const report = await page.evaluate(() => { const result = { ...window.netstormNaturalBudget }; delete result.seen; return result; });
        if (expectProduction) { assert.ok(report.reservations.some(row => row.enemy && row.cost > 0), '적 AI의 자연 생산 예약 필요'); assert.ok(report.completed.length > 0, '적 AI의 새 유료 유닛 정상 완공 필요'); }
        else { assert.equal(report.maximum[2], 0, '1-1 적의 실제 관측 예산0'); assert.equal(report.reservations.filter(row => row.enemy).length, 0); assert.equal(report.completed.length, 0); }
        assert.ok(Object.values(report.minimum).every(value => value >= 0)); await screenshot('natural-budget'); return { mission, activation, ...report };
    } finally { await page.evaluate(() => window.netstormNaturalRestore?.()).catch(() => {}); }
}
