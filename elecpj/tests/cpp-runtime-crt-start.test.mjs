// 같은 C++ 실행의 실제 앱·자산·입력과 기록 IO를 대조한다. 성공/시각/난수를 대입하거나 실제 TCP를 다시 열지 않는다.
import './recorded-lan-choice-buttons.mjs'; // 기록 당시의 LAN 선택 단추를 재생한다(2026-12-25 E3023).
import { ClientLoginWindow } from '../src/network/client-login-window.js'; // LAN 선택 창의 실제 Native 창 공장이다.
import test from 'node:test';
import { compareSessionDumps } from '../../webpj/tools/session-dump-compare.mjs'; // 같은 실행의 전체 Session 행을 무시 항목 없이 비교한다.
import { CPP_GAME_AUX_FIELDS, dumpCppComparableClientGlobals, parseCppClientGlobals, readCppComparableClientOwners } from '../tools/cpp-client-globals.mjs'; // 같은 입력 직전의 장기 지형/SP 전체를 대조한다.
import { compareCppRuntimeLocalStateObservations } from '../tools/cpp-runtime-local-state-observation.mjs'; // 같은 요청의 실제 State와 미해결 관계를 비교한다.
import { compareCppRuntimeJoinedObservations } from '../tools/cpp-runtime-joined-observation.mjs'; // 같은 요청의 Registry와 State 토큰 관계를 함께 대조한다.
import { compareCppChunkMapObservations } from '../tools/cpp-runtime-chunk-map-observation.mjs'; // 같은 요청의 실제 청크 전체를 비교한다.
import { compareCppProductionDeckObservations } from '../tools/cpp-production-deck.mjs'; // 같은 요청 끝의 생산 Deck을 현재 JS Client와 비교한다.
import { compareCppSurfaceListsObservations } from '../tools/cpp-runtime-surface-lists-observation.mjs'; // 같은 요청의 실제 정적 목록과 섬 원문을 비교한다.
import { compareCppSurfaceSpatialObservations } from '../tools/cpp-runtime-spatial-observation.mjs'; // 같은 요청의 실제 풀·해시와 spot을 비교한다.
import { compareCppSurfaceTypeObservations } from '../tools/cpp-runtime-surface-observation.mjs'; // 같은 요청의 실제 가변 TYPE을 현재 저장소와 비교한다.
import { compareCppGameplayObservations } from '../tools/cpp-runtime-gameplay-observation.mjs'; // 같은 요청의 Gameplay 두 관측을 현재 저장소와 비교한다.
import { observeCppRuntimeClockSynchronization, cppRecordedClockWallSeconds } from '../tools/cpp-runtime-clock-observation.mjs'; // 실제 수신/Poll의 결과와 기록 위치만 읽는다.
import { cppFrameWallSeconds } from '../tools/cpp-lan-frame-order.mjs'; // 같은 C++ 프레임의 게임/벽시각 차이를 밀리초로 비교한다.
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { fileURLToPath } from 'node:url';
import { netstormNativeTitle } from '../../webpj/www/editor/netstorm-native-title.js';
import { cppRuntimeLanScene } from './cpp-runtime-lan-support.mjs';
import { MULTIPLAYER_CONNECT } from '../src/editor/netstorm-multiplayer-fort-ui.js';
import { readCppLanSocketInput } from '../tools/cpp-lan-socket-input.mjs';
import {CppCrtClockTapeSource} from '../tools/cpp-crt-clock-table.mjs'; // 실제 CRT 입력은 게임 시각과 독립된 공급원에 결속한다.
import {CppStateAllocationTapeSource} from '../tools/cpp-state-allocation-table.mjs'; // 빈 State의 실제 할당 입력만 기존 제품 장치에 공급한다.
import { CppIncomeAllocationTapeSource } from '../tools/cpp-income-allocation-table.mjs'; // 같은 실행 수입의 최초 할당 입력을 대여한다.
import { CppSocketTapeSource } from '../tools/cpp-socket-tape-source.mjs';
import { CppSocketReplayDevices } from '../tools/cpp-socket-replay-devices.mjs';
import { queueCommittedText } from '../../webpj/www/core/display-text-input.js';
import { InputCode } from '../../webpj/www/core/input-queue.js';
import { withCppRuntimeClockSources, startupDoubleBits } from '../tools/cpp-runtime-startup-replay.mjs';
import { planCppLanFrameOrder } from '../tools/cpp-lan-frame-order.mjs'; // 실제 소켓 개시 뒤에는 같은 번호 교대가 아니라 원래 절대 캡처 순서를 사용한다.
import { replayCppRuntimeTitle } from '../tools/cpp-runtime-title-replay.mjs';
import { replayCppRuntimeMenuFrame, replayCppRuntimeFortFrame, replayCppRuntimeLanWaitingFrame } from '../tools/cpp-runtime-menu-frame.mjs';
import { parseCppTitleCallers } from '../tools/cpp-title-callers.mjs'; // 같은 실행의 실제 링크 스택을 재생 호출자와 대조한다.
import { replayInputHash } from '../tools/cpp-lan-replay-input.mjs';
import { replayCppLanScreenInput } from '../tools/cpp-lan-screen-input.mjs'; // 기록된 화면 입력은 같은 큐와 폴링 상태로 전달한다.
import { findCppLanMenuPoint } from '../tools/cpp-lan-menu-point.mjs'; // 표시 중인 원래 메뉴의 실제 행 좌표만 읽는다.
import { findCppLanProductionPoint } from '../tools/cpp-lan-production-point.mjs'; // 생산 내용물의 이미지 적중 좌표만 읽는다.
import { ClientImageGump } from '../../webpj/www/ui/client-image-gump.js'; // 실제 게임 자산으로 이미지 적중을 검사한다.
import { findCppLanBridgeReachPoint } from '../tools/cpp-lan-bridge-reach-point.mjs'; // 현재 다리 패턴의 실제 허용 위치를 읽는다.

// 선택한 호출 스택에서 실제 시계 조회를 요청한 가장 구체적인 경로를 판별한다.
function runtimeCaller(stack) {
    const patterns = [['health', 'pollConnectionHealth'], ['ambient', 'stepAmbientSound'], ['text', 'TextEntryGump.idle'], ['warning', 'WarningMessages.idle'], ['write', 'writeSavedState'], ['save', 'pollSavedStateWrite'], ['completion', 'RawBattleCompletion.frame'], ['presentation', 'present']];
    for (const [name, marker] of patterns) if (stack.includes(marker)) return name; // 앞의 더 구체적인 경로가 우선이다.
    throw new Error('분류하지 않은 JS 시각 호출자');
}

// 실제 링크 주소의 함수명으로 C++ 호출 경로를 분류한다.
function nativeCaller(row) {
    const patterns = [['health', '?PollConnectionHealth@o@'], ['ambient', '?StepAmbientSound@'], ['text', '?Idle@TextEntryGump@'], ['warning', '?Idle@WarningMessages@'], ['write', '?WriteSavedState@'], ['save', '?PollSavedStateWrite@'], ['completion', '?Frame@RawBattleCompletion@'], ['presentation', '?WaitPresentation@'], ['presentation', '?Frame@Client@']];
    for (const [name, marker] of patterns) if (row.stack.some(item => BigInt('0x' + item.address) < 0x1000000n && item.name.includes(marker))) return name; // 게임 이미지의 관측 스택만 쓴다.
    throw new Error('분류하지 않은 C++ 시각 호출자');
}

// 실제 공유 프레임·난수·Native 상태를 해당 C++ 경계와 비교한다. 기록 위치를 맞추려고 시각을 읽지 않는다.
function assertBoundary(app, tape, row) {
    const frame = app._gameClock.time(), state = app._clientLocal.state();
    assert.equal(frame.number, row.frame); assert.deepEqual([frame.game, frame.wall, frame.delta].map(startupDoubleBits), [row.gameBits, row.wallBits, row.deltaBits]);
    assert.deepEqual([app._clientRandom.game.state, app._clientRandom.crt.state], [row.gameRandom, row.crtRandom]);
    assert.deepEqual([state.current[0], state.phase[0]], [row.current, row.statePhase]); assert.equal(tape.position().consumed, row.offset);
}

// 수집 당시 cpppj(1546 이하)의 LAN 선택 창에는 멀티플레이어 서버 단추 둘(Connect 7·9, EL-MPIP-1 E3007)이 없었다. 단추 수는 창 serial과 단추 좌표(마우스 위치)를 바꾸므로
// 이 재생에서만 그 두 줄을 뺀 수집 당시 본문으로 같은 Native 창을 연다. 현재 단추 구성은 netstorm-lan-choice.test.mjs가 본다(2026-12-25 E3021).
const showLanHtml = ClientLoginWindow.prototype.showHtml;
ClientLoginWindow.prototype.showHtml = function (body, ...rest) { return showLanHtml.call(this, body.replace(/\$(?:Button|Menu)=[^\n]*,Connect,[79]\n/gu, ''), ...rest); };

// 각 독립 실행의 부팅/IO/CRT·할당 입력을 섞지 않고 같은 실제 부모로 각각 재생한다.
// 2026-12-22 사용자 결정(E2926): 옛 CPP 조기 저장 시계 기준의 과거 LAN 재생 15건(e2233·e2238·e2247·e2250~e2254·e2254-zero·e2259·e2261·e2264·e2267·e2286·e2303)은 폐기하고 현재 CPP 수집 재생으로 대체한다.
// 2026-12-23(EL-9-81, E2945): 재접속 자료 e2937의 첫 송신 차이는 새 State 할당의 초기화하지 않은 바이트였다. 같은 실행의 할당 입력을 넣은 뒤 원격 끊김 프레임(729)까지 통과해 기본 재생에 넣는다.
// 그 fixture 폴더는 관측 형식 파서·표 검사 등 다른 시험이 계속 입력으로 쓰므로 남기고, 이 재생 목록에서만 뺀다. 아래 e2233 등의 옛 캡처 분기는 더는 실행되지 않는다.
for (const name of ['e2895', 'e2897', 'e2900', 'e2901', 'e2914', 'e2918', 'e2923', 'e2924', 'e2937']) {
const capture = name === 'e2254-zero' ? 'e2254' : name; // 같은 실제 실행을 웹 기본 0 입력으로도 독립 재생한다.
const recorded = readCppLanSocketInput(fileURLToPath(new URL('./fixtures/cpp-lan-socket-input-' + capture, import.meta.url)));
// 재접속 자료(E2937)의 네 번째 프로세스(remote2)는 별도 기동이므로 처음 세 앱의 재생에는 넣지 않는다. (2026-12-22 EL-9-81)
const input = recorded.manifest.reconnect ? { ...recorded, clients: recorded.clients.slice(0, 3) } : recorded;
// 재접속 자료의 기본 재생은 원격이 끝난 뒤 남은 역할을 reconnected 관측까지 잇고 remote2를 새로 올리는 연장 재생이다. NETSTORM_REPLAY_RECONNECT=0이면 처음 세 앱 범위만 본다. (2026-12-23 EL-9-85)
const reconnect = recorded.manifest.reconnect === true && process.env.NETSTORM_REPLAY_RECONNECT !== '0'; // 2026-12-23 EL-9-85: remote2 재기동·복구 Yes·reconnected까지 통과해 기본 재생으로 올렸다. 0이면 옛 세 앱 범위만 돈다.
if (name === 'e2254-zero') for (const client of input.clients) client.spAllocation = null; // 다른 실제 시각·IO·상태는 그대로 유지한다.
const actions = {clients:reconnect ? recorded.clients : input.clients}; // 같은 실행의 실제 문자/확인 동작 프레임이다.
test('실제 세 LAN 앱의 독립 입력 ' + name + '는 연속 프레임/Ready의 C++ 경계와 같다', async () => {
    const cleanups = [], lifetime = { after: callback => cleanups.push(callback) }, clockObservation = capture === 'e2238' ? observeCppRuntimeClockSynchronization() : null;
    let callerRows = null, callerChecked = false, deadlineChecks = 0, thunderChecked = false; // 각 선택 관측은 같은 실행에서만 대조한다.
    if (capture === 'e2250' || capture === 'e2253') {
        const folder = new URL('./fixtures/cpp-lan-socket-input-' + capture + '/', import.meta.url), manifest = input.manifest;
        const selection = capture === 'e2250' ? { role: 'peer', state: 14, frame: 1379, phase: 2, limit: 16 } : { role: 'host', state: 14, frame: 2285, phase: 2, limit: 16, deadlinesDue: true, minimumFrame: 600 };
        assert.deepEqual(manifest.callerSelection, selection);
        const read = name => { const bytes = fs.readFileSync(new URL(name, folder)); assert.equal(replayInputHash(bytes), manifest.files[name]); return bytes.toString('utf8'); };
        callerRows = parseCppTitleCallers(read(selection.role + '.callers.tsv'), read('symbols.tsv'));
        assert.equal(callerRows.length, capture === 'e2250' ? 16 : 11);
    }
    try {
        await withCppRuntimeClockSources(async scope => {
            const clients = [], replays = new Map(), crtReplays = new Map(), allocationReplays = new Map(), incomeReplays = new Map(), snapshots = new Set(), auxDifferences = [], arrayDifferences = [], wireDifferences = [], ownerDifferences = [], ownerObservations = [], reconnectedCores = new Map(); // 같은 역할의 시계/할당 입력과 Native 부모 수명이다.
            // 한 역할의 앱을 그 역할의 실제 기록 장치로 올린다. 처음 세 앱과 재접속의 remote2가 같은 절차를 쓴다. (2026-12-23 EL-9-85)
            const startClient = async client => {
                let phase = 0; const scene = cppRuntimeLanScene(lifetime, client, { ports: input.result.ports, startupStateCheck: client.startup.startupStateCheck, recovery: true, incomeAllocationReplay: capture === 'e2286' || capture === 'e2303' || capture === 'e2897' || capture === 'e2900' || capture === 'e2901' || capture === 'e2918' || capture === 'e2923' || capture === 'e2937' || capture === 'e2924' || capture === 'e2914' || capture === 'e2895' ? ({app,tape}) => { const source = new CppIncomeAllocationTapeSource(client.incomeAllocation,()=>({frame:app._gameClock.time().number,phase,offset:tape.position().consumed})); incomeReplays.set(client.role,source); return source; } : null, stateAllocationReplay: client.stateAllocation ? ({app,tape}) => { const source = new CppStateAllocationTapeSource(client.stateAllocation,()=>({frame:app._gameClock.time().number,phase,offset:tape.position().consumed}));allocationReplays.set(client.role,source);return source; } : null, crtReplay({app,tape}) { const source=new CppCrtClockTapeSource(client.crtClock,()=>({frame:app._gameClock.time().number,phase,offset:tape.position().consumed}));crtReplays.set(client.role,source);return source; }, socketReplay(channel, { app, tape }) { const source = new CppSocketTapeSource(client.socketTable, () => ({ frame: app._gameClock.time().number, phase, offset: tape.position().consumed })), replay = new CppSocketReplayDevices(source); replay.bind(channel); replays.set(client.role,{source,replay}); return replay; } });
                const result = await scope.start(client, {
                    createApp: scene.createApp, prepareAssets: scene.prepareAssets,
                    afterCapture(app, tape) { const boundary = tape.frameBoundary.bind(tape); tape.frameBoundary = value => { boundary(value); phase = value; }; assertBoundary(app, tape, client.frameTable.rows[0]); assert.equal(app._clientGameplay.gameServerPort().value, input.result.ports[client.owner]); clockObservation?.watch(client.role,app,tape,()=>phase); return { app, tape, state: scene.state(), network: scene.network(), openedSessions: scene.openedSessions }; },
                });
                clients.push({ ...result.body, client, lastDraw: 0 });
                return clients.at(-1);
            };
            // 입력에 있는 세 Client를 모두 시작한다.
            for (const client of input.clients) await startClient(client);
            // 생성 순서 host/peer/remote와 다른 순서로 제목과 프레임을 진행해 마지막 생성자의 테이프가 섞이지 않게 검사한다.
            const order = [clients[2], clients[0], clients[1]];
            // 앱 하나의 제목 표시를 재생한다.
            const showTitle = current => {
                const { app, tape, state, client } = current;
                assert.equal(state.poll(), true); assert.equal(netstormNativeTitle(app).waiting(), true);
                assert.equal(tape.position().consumed, client.frameTable.rows[0].offset);
                const title = replayCppRuntimeTitle(app);
                assert.ok(title.pumps > 0); assert.equal(title.walls, title.pumps + 5);
                assert.equal(title.presentations.length, 4); assert.ok(title.presentations.slice(0, 3).every(pixels => pixels.some(value => value !== 0)));
                assert.ok(title.presentations[3].every(value => value === 0)); assert.equal(state.poll(), true);
            };
            // 섞은 순서로 각 앱의 제목 표시를 재생한다.
            for (const current of order) showTitle(current);
            // 앱 하나의 메뉴 프레임을 재생한다. connect는 처음 세 앱만 같은 위치에서 Multiplayer 명령을 넣는다.
            const menuFrame = (current, at, connect) => {
                    const { app, tape, state, client } = current, rows = client.frameTable.rows;
                    if (at) state.poll(); // 다음4는 원래 공통 확정이며 이후 next0의 Poll은 실제 아무 작업 없이 반환한다.
                    app._clientSoundPlayer.recount(); app._clientGuide.run();
                    assert.equal(tape.position().consumed, rows[at + 1].offset - 1, client.role+' menu '+at); tape.frameBoundary(2); assertBoundary(app, tape, rows[at + 1]);
                    if (at === 6 && connect) { // C++ 수집기의 같은 프레임4 입력 위치에서 실제 Multiplayer 명령을 소비한다.
                        app._clientInputQueue.pushCommand(MULTIPLAYER_CONNECT, 0, 0); assert.equal(state.multiplayerFrame(), true);
                        assert.equal(app._clientFort.pending(), ['SceneHost', 'ScenePeer', 'SceneRemote'][client.owner - 1]); assert.equal(app._clientLocal.state().next[0], 6);
                        assert.equal(app._clientInputQueue.empty, true); assert.equal(app._campaignWorld, null);
                    }
                    const ending = replayCppRuntimeMenuFrame(app, { lastDraw: current.lastDraw });
                    current.lastDraw = ending.lastDraw; assert.equal(ending.rendered, true);
                    if (!at) { assert.equal(ending.waitQueries, 1); assert.equal(ending.sleepHints, 0); }
                    else assert.ok(ending.waitQueries > 1); // 실제 기본75 표시 대기의 반복 조회를 생략하거나 한 프레임으로 합치지 않는다.
                    tape.frameBoundary(1); assertBoundary(app, tape, rows[at + 2]);
                    app._gameClock.captureFrame(); tape.frameBoundary(0); assertBoundary(app, tape, rows[at + 3]);
            };
            for (let at = 0; at <= 6; at += 3) { // 세 앱 각각 첫 메뉴2·다음 State4·유지 프레임4를 같은 실제 Native 부모로 실행한다.
                // 섞은 순서로 각 앱의 메뉴 프레임을 진행한다.
                for (const current of order) menuFrame(current, at, true);
            }
            // 메뉴 다음 Poll이 Fort를 설치하는 프레임5를 재생한다.
            const installFort = async ({ app, tape, state, client, network }) => {
                assert.equal(await state.poll(), true); app._clientSoundPlayer.recount();
                const handled = await app.platform.extensions.invoke('network.pump', () => assert.fail('실제 LAN slot4 미연결'), app);
                if (!handled) app._campaignWorld.session().pumpLocalConnection();
                app._clientGuide.run(); tape.frameBoundary(2); assertBoundary(app, tape, client.frameTable.rows[10]);
                assert.equal(app._campaignWorld.session().loaded, true); assert.equal(app._surfaceStorage.ownerMode.fort, true);
                assert.equal(app._clientGameplay.world.editor, 0); assert.equal(app.platform.extensions.invoke('network.client', () => assert.fail('같은 LAN owner 미연결'), app), network);
                const current = clients.find(value => value.app === app), ending = await (app._surfaceStorage.ownerMode.battle?replayCppRuntimeLanWaitingFrame:replayCppRuntimeFortFrame)(app, { lastDraw: current.lastDraw });
                current.lastDraw = ending.lastDraw;
                assert.equal(ending.waitQueries, 1); assert.equal(ending.sleepHints, 0); assert.equal(ending.rendered, true);
                if (!client.startupFort) assert.ok(app.platform.extensions.invoke('input.dialog', () => assert.fail('정식 이름 입력 창 미연결'), app));
                tape.frameBoundary(1); assertBoundary(app, tape, client.frameTable.rows[11]);
                app._gameClock.captureFrame(); tape.frameBoundary(0); assertBoundary(app, tape, client.frameTable.rows[12]);
            };
            // 각 앱에 Fort를 설치하는 프레임을 차례로 재생한다.
            for (const current of order) await installFort(current);
            // 같은 역할의 실제 입력/네 경계를 공유하고 OS 순서 때문에 조회/성공을 임의 보충하지 않는다.
            async function fortFrame(current, frame) {
                const { app, tape, state, client } = current, rows = client.frameTable.rows, at = (frame - 2) * 3;
                // 시각을 새로 조회하지 않고 같은 경계의 장기 기한과 주변음 선택값을 비트로 읽는다.
                const checkDeadline = index => {
                    if (capture !== 'e2251' && capture !== 'e2252' && capture !== 'e2253') return;
                    const expected = client.deadlines[index], local = app._clientLocal, ambient = local.ambientSound();
                    const actual = [local.activityEnd().value, local.reconnectSaveEnd().value, local.captureEnd().value].map(startupDoubleBits);
                    assert.deepEqual(actual, [expected.activityBits, expected.saveBits, expected.captureBits], client.role+' frame'+frame+' phase'+expected.phase+' 기한');
                    assert.deepEqual([(ambient?.kind ?? 0) >>> 0, (ambient?.forced ?? 0) >>> 0], [expected.kind, expected.forced], client.role+' frame'+frame+' 주변음');
                    if (((capture === 'e2252' && client.role === 'remote' && frame === 714) || (capture === 'e2253' && client.role === 'host' && frame === 2285)) && expected.phase === 1) {
                        const before = client.deadlines[at + 1]; // 같은 C++ 프레임에서 두 기한이 실제 갱신됐는지 확인한다.
                        assert.notEqual(before.activityBits, expected.activityBits); assert.notEqual(before.saveBits, expected.saveBits); assert.equal(expected.kind, 0);
                    }
                    deadlineChecks++;
                };
                const connectFrame=client.actions.find(action=>action.argument===(client.role==='host'?'Host Local Battle':'Join Local Battle'))?.frame ?? -2; // remote2는 메뉴 참가 대신 복구 질문(Yes)으로 잇는다. // 같은 실행의 Host71·Join70 입력을 서로 바꾸지 않는다.
                await state.poll(); app._clientSoundPlayer.recount();
                if (!await app.platform.extensions.invoke('network.pump', () => assert.fail('실제 Fort slot4 미연결'), app)) app._campaignWorld?.session().pumpLocalConnection(); // 복구 질문을 보는 remote2는 아직 World가 없다.
                if(app._surfaceStorage.ownerMode.battle)app._prepareFrameWorldAfterNetwork(); // 실제 일반 Ready/표시 준비만 같은 부모로 실행한다.
                app._clientGuide.run(); tape.frameBoundary(2); assertBoundary(app, tape, rows[at + 1]); checkDeadline(at + 1);
                // MCP가 원래 덤프를 읽은 입력 직전2에서 같은 실제 API를 두 번 읽고 시각/난수/기록 위치 보존도 확인한다.
                if (capture !== 'e2233') for (const label of ['begin', 'settled', 'reconnected']) {
                    const expected = client.snapshots[label];
                    if (!expected) continue;
                    if (frame !== Number(expected.dump.rows.get('frame')[1])) continue;
                    const actual = app.sessionDump(); assert.equal(actual, app.sessionDump()); assertBoundary(app, tape, rows[at + 1]);
                    assert.deepEqual(compareSessionDumps(expected.text, actual), { differences: [], ignored: [] }, client.role + ' ' + label + ' 전체 Session');
                    // reconnected 관측의 객체 풀 전체 해시(32768×50BYTE, free 잔여 포함)와 두 난수 상태를 역할별로 남겨 EL-9-11 판정에 쓴다. 비교 자체는 위 전체 Session 대조가 한다. (2026-12-23 EL-9-11)
                    if (label === 'reconnected') reconnectedCores.set(client.role, { pool: expected.dump.rows.get('pool'), random: expected.dump.rows.get('random'), actualPool: actual.split('\n').find(line => line.startsWith('pool\t')), actualRandom: actual.split('\n').find(line => line.startsWith('random\t')) });
                    const gameplayDifferences = compareCppGameplayObservations(app._clientGameplay, client, label); // 원래 두 시점의 관측만 같은 실제 owner에서 읽는다.
                    assert.deepEqual(gameplayDifferences, [], client.role + ' ' + label + ' Gameplay 전역');
                    const surfaceDifferences = compareCppSurfaceTypeObservations(app._surfaceStorage?.types, client, label); // 같은 시점의 실제 TYPE만 비교한다.
                    assert.deepEqual(surfaceDifferences, [], client.role + ' ' + label + ' 표면 TYPE');
                    const spatialDifferences=compareCppSurfaceSpatialObservations(app._surfaceStorage,client,label); // 같은 시점의 모든 공간 물리다.
                    assert.deepEqual(spatialDifferences,{count:0,examples:[]},client.role+' '+label+' 표면 공간');
                    const listsDifferences=compareCppSurfaceListsObservations(app._surfaceStorage,client,label); // 관측이 있는 경우에만 실제 저장소 전체를 대조한다.
                    if(listsDifferences) assert.deepEqual(listsDifferences,{count:0,examples:[]},client.role+' '+label+' 표면 목록');
                    const chunkDifferences=compareCppChunkMapObservations(app._surfaceStorage,client,label); // 관측이 있는 경우만 실제 전체 청크를 비교한다.
                    if(chunkDifferences) assert.deepEqual(chunkDifferences,{count:0,examples:[]},client.role+' '+label+' 청크 지도');
                    const deckDifferences=compareCppProductionDeckObservations(app,client,label); // 같은 요청 끝의 생산 Deck 블록 352바이트를 모두 비교한다(관측이 있는 경우만).
                    if(deckDifferences) assert.deepEqual({count:deckDifferences.count,examples:deckDifferences.examples},{count:0,examples:[]},client.role+' '+label+' 생산 Deck'); // 의미 있는 바이트 차이0이며 할당 직후 힙 잔여 구간의 차이는 residue로 따로 센다.
                    if(client.connectionRegistry){ // 같은 요청에 Registry가 있으면 공유 토큰 관계와 모든 표를 함께 대조한다.
                        const joined=compareCppRuntimeJoinedObservations(app,client,label);
                        assert.deepEqual(joined.stateDifferences,[],client.role+' '+label+' State');
                        assert.equal(joined.registryDifferences,0,client.role+' '+label+' Registry '+JSON.stringify(joined.registryExamples));
                        assert.deepEqual(joined.unresolved,[],client.role+' '+label+' Registry 미해결 물리');
                    } else { // 이전 기록의 미관측 Registry를 임의로 합성하지 않는다.
                        const localState=compareCppRuntimeLocalStateObservations(app,client,label);
                        if(localState){ // 연결 token은 Registry 결합 전까지 성공으로 간주하지 않는다.
                            assert.deepEqual(localState.differences,[],client.role+' '+label+' State');
                            assert.deepEqual(localState.unresolved,[],client.role+' '+label+' State 미해결 관계');
                        }
                    }
                    assertBoundary(app, tape, rows[at + 1]);
                    if(client.clientGlobals){
                        const wanted=client.clientGlobals[label].data, options={gameAux:Object.hasOwn(wanted,'gameAux'),gameAuxArrays:Object.hasOwn(wanted,'missionSettings'),gameAuxWire:Object.hasOwn(wanted,'transmissionBuffer')}, globals=dumpCppComparableClientGlobals(app._clientGameplay,app._clientSp.store(),options),parsed=parseCppClientGlobals(globals); // 실제 공개 저장소의 원소만 읽는다.
                        assert.equal(dumpCppComparableClientGlobals(app._clientGameplay,app._clientSp.store(),options),globals);assertBoundary(app,tape,rows[at+1]);
                        const differences=[]; // 어떤 물리 원소도 비교에서 빼지 않는다.
                        for(const name of Object.keys(wanted)){ // 원문 행의 정수 배열을 끝까지 비교한다.
                            if(name==='ownerValues'||name==='sessionEvent')continue; // 별도 소유자와 Session 사건은 아래에서 각각 판정한다.
                            for(let index=0;index<Math.max(wanted[name].length,parsed[name].length);index++){ // 폭 차이도 같은 위치의 오류로 남긴다.
                                if(wanted[name][index]!==parsed[name][index])differences.push({name,index,expected:wanted[name][index],actual:parsed[name][index]});
                            }
                        }
                        console.info('실제 Runtime 장기 전역',JSON.stringify({role:client.role,label,frame,differences: differences.length,first:differences.slice(0,12)}));
                        if(options.gameAux){ // 필드 이름과 역할을 보존해 여섯 실제 관측을 한꺼번에 판정한다.
                            assert.equal(wanted.gameAux.length,CPP_GAME_AUX_FIELDS.length);
                            auxDifferences.push(...differences.filter(value=>value.name==='gameAux').map(value=>({...value,field:CPP_GAME_AUX_FIELDS[value.index]?.name,role:client.role,label,frame})));
                        }
                        const arrayNames=['missionSettings','worldDecorationTypes','manoSpellTypes','centralPosition','typeUse']; // 각 배열의 모든 원소와 폭을 별도로 확인한다.
                        if(options.gameAuxArrays){
                            assert.deepEqual(arrayNames.map(key=>wanted[key].length),[7,4,3,2,256]);
                            arrayDifferences.push(...differences.filter(value=>arrayNames.includes(value.name)).map(value=>({...value,role:client.role,label,frame})));
                        }
                        const wireNames=['wireHeaderBytes','wireHeaderValues','transmissionHeaders','transmissionState','transmissionBuffer']; // 헤더·상태와 버퍼의 마지막 바이트까지 별도로 보존한다.
                        if(options.gameAuxWire){
                            assert.deepEqual(wireNames.map(key=>wanted[key].length),[24,9,18,9,2048]);
                            wireDifferences.push(...differences.filter(value=>wireNames.includes(value.name)).map(value=>({...value,role:client.role,label,frame})));
                        }
                        if(Object.hasOwn(wanted,'ownerValues')){ // 실제 별도 저장소의 여덟 값과 미연결 기록 TYPE을 분리한다.
                            const native=wanted.ownerValues, actual=readCppComparableClientOwners(app._clientGameplay,app._surfaceStorage), indices=[0,1,2,3,4,6,7,8];
                            assert.equal(native.length,9); assert.equal(actual.length,8);
                            assert.equal(app._clientGameplay.gameAux().buildReplayProcessType,native[5]); // 현재 TYPE을 비교하며 재생 경로 실행 여부는 별도로 남긴다.
                            for(const [position,index] of indices.entries()) if(native[index]!==actual[position]) ownerDifferences.push({role:client.role,label,frame,index,expected:native[index],actual:actual[position]}); // 대응하는 여덟 원소를 각각 보존한다.
                            ownerObservations.push({role:client.role,label,frame,buildReplayType:native[5]});
                            assert.deepEqual(readCppComparableClientOwners(app._clientGameplay,app._surfaceStorage),actual); assertBoundary(app,tape,rows[at+1]);
                        }
                        if(Object.hasOwn(wanted,'sessionEvent')) { // 같은 실제 Session 소유 사건을 표면의 별도 사건과 섞지 않는다.
                            assert.notEqual(wanted.sessionEvent,null); assert.equal(app._campaignWorld.session().contentUnpopEvent(),wanted.sessionEvent,client.role+' '+label+' Session 사건');
                        }
                        assert.deepEqual(differences.filter(value=>value.name!=='spPools'&&value.name!=='gameAux'&&!arrayNames.includes(value.name)&&!wireNames.includes(value.name)),[],client.role+' '+label+' 장기 지형/SP 메타데이터');
                        const expectedDifferences = name === 'e2254-zero' ? { begin:{host:247,peer:235,remote:254},settled:{host:236,peer:235,remote:254} }[label] : capture === 'e2254' || capture === 'e2259' || capture === 'e2261' || capture === 'e2264' || capture === 'e2267' || capture === 'e2286' || capture === 'e2303' || capture === 'e2897' || capture === 'e2900' || capture === 'e2901' || capture === 'e2918' || capture === 'e2923' || capture === 'e2937' || capture === 'e2924' || capture === 'e2914' || capture === 'e2895' ? { host:0,peer:0,remote:0,remote2:0 } : capture === 'e2253' ? { begin: { host:215,peer:260,remote:241 }, settled: { host:202,peer:260,remote:241 } }[label] : capture === 'e2252' ? { begin: { host:250,peer:251,remote:253 }, settled: { host:244,peer:251,remote:253 } }[label] : capture === 'e2251' ? { host:236,peer:284,remote:280 } : capture === 'e2250' ? { begin: { host: 204, peer: 235, remote: 255 }, settled: { host: 189, peer: 235, remote: 255 } }[label] : { host:236,peer:253,remote:255 }; // 관측하지 않은 실행의 원시 차이도 숨기지 않는다.
                        assert.equal(differences.filter(value=>value.name==='spPools').length,expectedDifferences[client.role],client.role+' 최초 할당에 따른 SP 원시 차이 수');
                        // 캡처 E2247에는 최초 malloc36BYTE×32 입력이 없다. 원시 차이는 위 로그에 유지하고 실제 Get이 읽는 비트만 독립 검증한다.
                        for(let bit=0;bit<32;bit++){ // 같은 현재 offset의 값 비트32개를 모든 소유자에 적용한다.
                            const mask=(1<<((wanted.spPhysical[1]+bit)&31))>>>0; // 원문 Get의 현재 값 비트다.
                            for(let owner=0;owner<9;owner++){ // 잡음과 분리된 실제9소유자의 값 비트는 모두 같아야 한다.
                                const index=wanted.spPermutation[bit]*9+owner; // 같은 실제 순열이 고른 물리 DWORD다.
                                assert.equal((wanted.spPools[index]&mask)>>>0,(parsed.spPools[index]&mask)>>>0,client.role+' '+label+' SP 값 비트 '+bit+'/'+owner);
                            }
                        }
                    }
                    snapshots.add(client.role + ':' + label);
                }
                const source = actions.clients.find(value => value.role === client.role), action = source.actions.find(value => value.frame === frame);
                if (action?.operation === 'text') assert.equal(queueCommittedText(app._clientInputQueue, action.argument), true);
                else if (action && !replayCppLanScreenInput(app, action)) {
                    assert.equal(action.operation, 'click');
                    if ((capture === 'e2303' || capture === 'e2897' || capture === 'e2900' || capture === 'e2914') && client.role === 'peer' && action.argument.startsWith('production:')) { // 현재 생산 아이콘의 실제 적중점에 같은 클릭을 보낸다.
                        const type = Number(action.argument.slice('production:'.length));
                        const image = new ClientImageGump(app._clientGump, app._gameAssets, { localOwner: 0, ownerMaps: new Uint32Array(188), shadowOffset: { x: 5, y: 5 } }, () => { throw new Error('생산 적중의 색표 호출'); }, () => 0);
                        const point = findCppLanProductionPoint(app._clientGump, app._surfaceStorage.pool, image, type); assert.ok(point, action.argument);
                        replayCppLanScreenInput(app, { operation: 'click', argument: `screen:${point.x},${point.y}` });
                    } else if ((capture === 'e2303' || capture === 'e2897' || capture === 'e2900' || capture === 'e2914') && client.role === 'peer' && action.argument.startsWith('placement-reach:')) { // 현재 커서·월드로 원본 다리 배치점을 찾는다.
                        const match = /^placement-reach:(\d+),(\d+)$/u.exec(action.argument); assert.ok(match);
                        const session = app._campaignWorld.session(), core = session.core(), camera = app._clientGameplay.camera().snapshot().pixels;
                        const point = findCppLanBridgeReachPoint({ cursor: session.cursor(), drop: session.cursorDropSettings(), world: session.world(), frames: core.frames, bridgeType: core.bridgeState.bridgeType, camera, width: app._layout.logicalWidth, height: app._layout.logicalHeight, targetX: Number(match[1]), targetY: Number(match[2]) });
                        assert.ok(point, action.argument); replayCppLanScreenInput(app, { operation: 'click', argument: `screen:${point.x},${point.y}` });
                    } else if ((capture === 'e2303' || capture === 'e2897' || capture === 'e2900' || capture === 'e2914') && client.role === 'peer' && action.argument.startsWith('cell:')) { // 원본과 같은 현재 카메라 투영으로 월드 칸 내부를 클릭한다.
                        const match = /^cell:(\d+),(\d+)$/u.exec(action.argument); assert.ok(match);
                        const point = app._clientGameplay.camera().snapshot().project(Number(match[1]) - 0.5, Number(match[2]) - 0.5);
                        replayCppLanScreenInput(app, { operation: 'click', argument: `screen:${point.x},${point.y}` });
                    } else if ((capture === 'e2303' || capture === 'e2897' || capture === 'e2900' || capture === 'e2914') && client.role === 'peer' && frame >= (capture === 'e2914' ? 1061 : capture === 'e2900' ? 1069 : capture === 'e2897' ? 1082 : 1011)) { // 실제 메뉴의 현재 행만 찾아 같은 마우스 사건을 보낸다.
                        const match = /^menu-command:([0-9a-f]+),([0-9a-f]+)$/u.exec(action.argument);
                        const selector = match ? { command: Number.parseInt(match[1], 16), parameter: Number.parseInt(match[2], 16) } : { label: action.argument };
                        const point = findCppLanMenuPoint(app._clientGump, app._clientChatWindows.uiOwner.text.styleState().fragments, selector); assert.ok(point, action.argument);
                        replayCppLanScreenInput(app, { operation: 'click', argument: `screen:${point.x},${point.y}` });
                    } else if (client.role === 'remote2' && action.argument === 'Yes') { // 시작 복구 질문의 같은 단추를 누른다. (2026-12-23 EL-9-85)
                        const point = app._mainMenu.dialog?.controlPoint('Yes'); assert.ok(point, '복구 질문의 Yes 단추'); Object.assign(app._input.pointer, { x: point.x, y: point.y, inside: true, buttons: 0 });
                        app._mainMenu.pointerDown(point.x, point.y); app._mainMenu.pointerUp(point.x, point.y);
                        assert.equal(app.platform.extensions.invoke('input.frame', () => assert.fail('복구 질문의 입력 미연결'), app), true); // 메뉴 프레임 재생기는 처리된 입력 뒤를 잇는다.
                        await app.platform.extensions.invoke('input.pending', () => null, app); // 복구 저장 읽기 등 비동기 인수는 같은 프레임에서 끝낸다.
                    } else {
                        if (action.argument === 'Start Battle') assert.equal(client.role,'host'); else { assert.equal(frame, connectFrame); assert.equal(action.argument, client.role === 'host' ? 'Host Local Battle' : 'Join Local Battle'); }
                        const point = app._mainMenu.controlPoint(action.argument); assert.ok(point); Object.assign(app._input.pointer, { x: point.x, y: point.y, inside: true, buttons: 0 });
                        app._mainMenu.pointerDown(point.x, point.y); app._mainMenu.pointerUp(point.x, point.y); // 표시기는 같은 raw 입력만 예약하고 Native 버튼이 실제 기한/명령을 만든다.
                        assert.equal(app._clientInputQueue.peek()?.code, InputCode.leftButton);
                    }
                }
                let ending; // 실패한 실제 입력/준비 위치의 표시 문맥만 읽고 시각/수신/성공 상태는 변경하지 않는다.
                const observeCallers = (capture === 'e2250' && client.role === 'peer' && frame === 1379) || (capture === 'e2253' && client.role === 'host' && frame === 2285), clock = app._gameClock, originalWall = clock.wallSeconds, calls = []; // 반환을 변경하지 않고 선택한 접두만 읽는다.
                if (observeCallers) clock.wallSeconds = function () { const offset = tape.position().consumed, value = originalWall.call(this); if (calls.length < 16) calls.push({ offset, value, family: runtimeCaller(new Error().stack) }); return value; };
                const observeThunder = (capture === 'e2252' && client.role === 'remote' && frame === 714) || (capture === 'e2253' && client.role === 'host' && frame === 2285), originalThunder = app._startThunderFlash; let thunderRequests = 0; // 실제 번개 호출을 그대로 진행하며 횟수만 읽는다.
                if (capture === 'e2253' && observeThunder) { const local = app._clientLocal, wall = clock.time().wall; assert.ok(local.activityEnd().value <= wall && local.reconnectSaveEnd().value <= wall); } // 같은 고정 시각에서 두 실제 기한이 도달했다.
                if (observeThunder) app._startThunderFlash = function (...args) { thunderRequests++; return originalThunder.apply(this, args); };
                try { ending = await (!app._campaignWorld ? replayCppRuntimeMenuFrame : app._surfaceStorage.ownerMode.battle?replayCppRuntimeLanWaitingFrame:replayCppRuntimeFortFrame)(app, { lastDraw: current.lastDraw }); }
                catch (error) { throw new Error(client.role + ' frame' + frame + ' dialog=' + app._mainMenu.dialog?.content?.styleText, { cause: error }); }
                finally { if (observeCallers) clock.wallSeconds = originalWall; if (observeThunder) app._startThunderFlash = originalThunder; }
                if (observeThunder) { assert.equal(thunderRequests, 1); thunderChecked = true; }
                if (observeCallers) {
                    assert.equal(calls.length, callerRows.length);
                    for (let index = 0; index < callerRows.length; index++) { // 각 호출의 실제 위치·경로·WallSeconds double을 같은 입력과 대조한다.
                        const actual = calls[index], native = callerRows[index];
                        assert.equal(actual.offset + 1, native.offset); assert.equal(actual.family, nativeCaller(native));
                        assert.equal(startupDoubleBits(actual.value), startupDoubleBits(cppRecordedClockWallSeconds(client, { frame, offset: native.offset })));
                    }
                    callerChecked = true;
                }
                if (capture === 'e2303' && client.role === 'peer' && frame === 2145) assert.equal(app._campaignWorld.selected(), 15371); // 원래 선택 관측과 같은 골렘을 월드 입력으로 선택한다.
                if (capture === 'e2303' && client.role === 'peer' && frame === 2130) { // 첫 다리가 자연 소멸하기 전의 실제 생성 경계에서만 검사한다.
                    const bridge = app._campaignWorld.session().world().objects().find(value => value.sid === 15372); assert.ok(bridge, '원래 첫 다리');
                    assert.deepEqual([bridge.object.type, bridge.object.owner, bridge.object.x, bridge.object.y], [82, 2, 114, 48]);
                }
                if (capture === 'e2303' && client.role === 'peer' && frame === 1999) { // 다리 생산 클릭 뒤 현재 미리보기의 실제 TYPE을 확인한다.
                    const session = app._campaignWorld.session(), preview = session.cursorDropSettings().preview; assert.ok(preview);
                    const raw = session.core().pool.slot(preview); assert.equal(raw[18] | (raw[19] << 8), 82);
                }
                if (capture === 'e2303' && client.role === 'peer' && frame === 1795) { // 실제 생산 클릭 뒤의 미리보기 TYPE을 해당 프레임에서 확인한다.
                    const session = app._campaignWorld.session(), preview = session.cursorDropSettings().preview; assert.ok(preview);
                    const raw = session.core().pool.slot(preview); assert.equal(raw[18] | (raw[19] << 8), 133);
                }
                current.lastDraw = ending.lastDraw;
                tape.frameBoundary(1); assertBoundary(app, tape, rows[at + 2]); checkDeadline(at + 2);
                if (frame >= 42 && client.role !== 'remote2') {
                    const bytes = app._clientSubscriber.handle(), name = String.fromCharCode(...bytes.subarray(0, bytes.indexOf(0)));
                    assert.equal(name, source.actions[1].argument); if (!client.startupFort) assert.equal(app.platform.extensions.invoke('input.dialog', () => assert.fail('실제 이름 입력 창 미연결'), app), 0);
                }
                if (frame >= source.actions.find(value => value.argument === 'screen:40,746')?.frame && frame < connectFrame) { assert.ok(app._mainMenu.controlPoint('Host Local Battle')); assert.equal(current.openedSessions(), 0); } // 메뉴 진입 시점은 각 실제 입력에서 읽는다.
                if (frame === connectFrame) { assert.equal(current.openedSessions(), 1); assert.ok(current.network.lanLobby().current()); assert.equal(current.network.lanLobby().current().isHost(), client.role === 'host'); }
                if (frame === connectFrame+1) { const lobby = current.network.lanLobby().current(); console.info('LAN 재생 수신 관측', JSON.stringify({ role: client.role, frame, failed: lobby?.failed(), error: lobby?.error(), participants: lobby?.participants() })); } // 경계 일치와 실제 명단/전송 상태를 구분해 후속 수신 대조에 남긴다.
                app._gameClock.captureFrame(); tape.frameBoundary(0); assertBoundary(app, tape, rows[at + 3]);
            }
            for (let frame = 6; frame <= 69; frame++) { // TCP 개시 전에는 세 역할의 이름/Connect 입력을 같은 독립 접두로 대조한다.
                // TCP 개시 전 프레임 6~69를 세 역할에서 차례로 재생한다.
                for (const current of order) await fortFrame(current, frame);
            }
            const stopFrame = reconnect ? Number(input.clients[1].snapshots.reconnected.dump.rows.get('frame')[1]) + 80 : capture === 'e2233' ? 929 : capture === 'e2238' ? 788 : capture === 'e2247' ? 802 : capture === 'e2250' ? 1588 : capture === 'e2251' ? 1553 : capture === 'e2252' ? 1564 : capture === 'e2253' ? 1546 : capture === 'e2259' ? 755 : capture === 'e2261' ? 795 : capture === 'e2264' ? 787 : capture === 'e2267' ? 693 : capture === 'e2286' ? 2337 : capture === 'e2937' ? 729 : capture === 'e2924' ? 774 : capture === 'e2923' ? 739 : capture === 'e2918' ? 759 : capture === 'e2914' ? 2173 : capture === 'e2901' ? 739 : capture === 'e2900' ? 6890 : capture === 'e2897' ? 2804 : capture === 'e2895' ? 749 : capture === 'e2303' ? 6440 : 712, plan = planCppLanFrameOrder(input, { firstFrame: 70, stopRole: reconnect ? 'peer' : capture === 'e2233' ? 'peer' : 'remote', stopFrame, endedRoles: reconnect ? ['remote'] : [] }); // E2303은 자연 수입 뒤 세 역할의 안정화 관측까지 실제 시각·소켓 경계를 대조한다.
            if (!reconnect) assert.equal(plan.jobs.length,capture === 'e2233' ? 2606 : capture === 'e2238' ? 4568 : capture === 'e2247' ? 4375 : capture === 'e2250' ? 6894 : capture === 'e2251' ? 6778 : capture === 'e2252' ? 6818 : capture === 'e2253' ? 6777 : capture === 'e2259' ? 4378 : capture === 'e2261' ? 4531 : capture === 'e2264' ? 4499 : capture === 'e2267' ? 4228 : capture === 'e2286' ? 9161 : capture === 'e2937' ? 4299 : capture === 'e2924' ? 4434 : capture === 'e2923' ? 4348 : capture === 'e2918' ? 4389 : capture === 'e2914' ? 8421 : capture === 'e2901' ? 4342 : capture === 'e2900' ? 21707 : capture === 'e2897' ? 9897 : capture === 'e2895' ? 4376 : capture === 'e2303' ? 20384 : 4278);
            const lastRemoteJob = reconnect ? plan.jobs.filter(job => job.role === 'remote').at(-1) : null; // C++ 원격 기록의 마지막 완성 프레임이다.
            const jobs = [...plan.jobs], rejoin = reconnect ? recorded.clients[3] : null; // 재접속 프로세스의 기록이다.
            const afterRemote = new Map(); // 원격 종료 뒤 역할별 프레임 경계 대조 횟수다(EL-9-12).
            if (rejoin) { // remote2의 기동과 프레임을 같은 벽시계 순서에 넣는다. 끝은 참가자 reconnected 관측 뒤의 자기 reconnected 프레임이다.
                const rows = rejoin.frameTable.rows, last = Number(rejoin.snapshots.reconnected.dump.rows.get('frame')[1]);
                for (let index = 0; index < rows.length; index++) { // 다른 역할과 같은 네 경계의 캡처 행을 작업으로 만든다.
                    const capture = rows[index]; if (capture.phase !== 0 || capture.frame > last) continue;
                    if (capture.frame === 2) jobs.push({ role: 'remote2', frame: 0, wall: cppFrameWallSeconds(capture.wallBits), capture });
                    else if (capture.frame >= 5) jobs.push({ role: 'remote2', frame: capture.frame, wall: cppFrameWallSeconds(capture.wallBits), capture });
                }
                jobs.sort((left, right) => left.wall - right.wall);
            }
            for (const job of jobs) { // 세 역할의 원래 벽시계 순서로 실제 수락/MOD/명단을 진행한다.
                if (job.role === 'remote2' && job.frame === 0) { // 새 프로세스의 제목과 첫 메뉴 프레임(2~4)까지의 접두다. 이후는 다른 역할과 같은 순서로 진행한다.
                    const second = await startClient(rejoin); showTitle(second);
                    // 다시 접속한 프로세스의 첫 메뉴 프레임들을 재생한다.
                    for (let at = 0; at <= 6; at += 3) menuFrame(second, at, false);
                    continue;
                }
                // 재접속 재생에서는 원격 종료 뒤(재입장 장면)에 C++ 프레임 경계를 몇 번 대조했는지 역할별로 센다(EL-9-12 판정 기록, 2026-12-23).
                if (reconnect && job.wall > lastRemoteJob.wall) afterRemote.set(job.role, (afterRemote.get(job.role) ?? 0) + 1);
                const current = clients.find(value => value.client.role === job.role); assertBoundary(current.app, current.tape, job.capture); await fortFrame(current, job.frame);
                await new Promise(resolve => setImmediate(resolve)); // 실제 OS/MessagePort 콜백 기회이며 시각/상태를 쓰지 않는다.
                // C++ 원격 프로세스가 끝난 지점에서 그 앱의 기록 장치를 반납한다. 뒤의 호스트/참가자는 자기 기록만 소비한다. (2026-12-23 EL-9-85)
                if (job === lastRemoteJob) replays.get('remote').replay.abort();
            }
            if (reconnect) { // 재접속 재생은 세 역할의 reconnected 관측까지 대조한다. (2026-12-23 EL-9-85)
                assert.deepEqual([...snapshots].filter(name => name.endsWith(':reconnected')).sort(), ['host:reconnected', 'peer:reconnected', 'remote2:reconnected']);
                // 재기동한 remote2를 포함한 모든 관측의 GameAux 원시·배열·송신 물리와 별도 소유자도 차이0이어야 한다. (2026-12-23 EL-9-85·86)
                assert.deepEqual(auxDifferences, [], '재접속 GameAux 원시 비트'); assert.deepEqual(arrayDifferences, [], '재접속 GameAux 배열 원소'); assert.deepEqual(wireDifferences, [], '재접속 GameAux 송신 물리'); assert.deepEqual(ownerDifferences, [], '재접속 별도 소유자');
                assert.ok(ownerObservations.some(value => value.role === 'remote2' && value.label === 'reconnected'), 'remote2 reconnected 별도 소유자 관측');
                // host·peer(와 remote2)의 reconnected에서 전체 객체 풀 50BYTE 원문 해시와 비영 게임/CRT 난수 상태가 C++와 같아야 한다. (2026-12-23 EL-9-11)
                for (const role of ['host', 'peer', 'remote2']) { // 세 역할의 관측을 각각 확인한다.
                    const core = reconnectedCores.get(role);
                    assert.ok(core, role + ' reconnected 객체 풀 관측');
                    assert.deepEqual(core.pool.slice(0, 3), ['pool', '32768', '50'], role + ' 객체 풀 크기·폭');
                    assert.equal(core.actualPool, core.pool.join('\t'), role + ' 객체 풀 전체 해시');
                    assert.equal(core.actualRandom, core.random.join('\t'), role + ' 게임/CRT 난수 상태');
                    assert.ok(Number(core.random[1]) !== 0 && Number(core.random[2]) !== 0, role + ' 비영 난수 상태');
                }
                // 원격 종료 뒤 재입장 장면의 모든 프레임이 C++ 경계(시계·게임/CRT 난수·State·입력 위치)와 대조됐다. remote2는 기동부터 reconnected까지다. (EL-9-12)
                for (const role of ['host', 'peer', 'remote2']) assert.ok((afterRemote.get(role) ?? 0) > 0, role + ' 원격 종료 뒤 프레임 경계 대조');
                console.info('EL-9-12 원격 종료 뒤 프레임 경계 대조', JSON.stringify(Object.fromEntries(afterRemote)));
                console.info('EL-9-11 재접속 객체 풀·난수', JSON.stringify(Object.fromEntries([...reconnectedCores].map(([role, core]) => [role, { pool: core.pool.at(-1), random: core.random.slice(1) }]))));
                return;
            }
            assert.deepEqual(clients.map(value => value.openedSessions()), [1, 1, 1]); assert.equal(clients[0].app._clientLocal.state().phase[0],14); assert.equal(clients[0].app._campaignWorld.connecting,false);
            if (capture === 'e2286' || capture === 'e2303' || capture === 'e2897' || capture === 'e2900' || capture === 'e2901' || capture === 'e2918' || capture === 'e2923' || capture === 'e2937' || capture === 'e2924' || capture === 'e2914' || capture === 'e2895') for (const source of incomeReplays.values()) source.assertComplete(); // 빈 관측은 호출0, 실제 수입 관측은 기록된 최초 할당1회를 모두 요구한다.
            if (capture === 'e2303') assert.deepEqual([...incomeReplays.values()].map(source => source.progress()), [{ consumed: 1, remaining: 0 }, { consumed: 0, remaining: 0 }, { consumed: 0, remaining: 0 }]); // 호스트만 실제 수입 패킷의 최초 할당을 한 번 소비한다.
            assert.equal(clients[capture === 'e2233' ? 1 : 2].app._gameClock.time().number,stopFrame+1);
            if (capture === 'e2233') assert.equal(clients[1].app._clientLocal.state().phase[0],10); // 옛 실행은 다음 Ready 입력 전까지의 증거만 유지한다.
            else for (const current of clients) { // 새 실행은 세 역할 모두 실제 완료하며 할당 입력도 완전 소비한다.
                assert.equal(current.app._clientLocal.state().phase[0],14);assert.equal(current.app._campaignWorld.connecting,false);if (current.client.stateAllocation) allocationReplays.get(current.client.role).assertComplete(); // 기존 Fort 시작은 새 State 할당 관측이 없다.
            }
            
            if (capture === 'e2238') assert.deepEqual([...snapshots].sort(), ['host:begin','host:settled','peer:begin','peer:settled','remote:begin','remote:settled']);
            if (capture === 'e2247') assert.deepEqual([...snapshots].sort(), ['host:begin','host:settled','peer:begin','peer:settled','remote:begin','remote:settled']);
            if (capture === 'e2250') { assert.equal(callerChecked, true); assert.deepEqual([...snapshots].sort(), ['host:begin','host:settled','peer:begin','peer:settled','remote:begin','remote:settled']); }
            if (capture === 'e2251') { assert.equal(deadlineChecks, (192 + plan.jobs.length) * 2); assert.deepEqual([...snapshots].sort(), ['host:begin','host:settled','peer:begin','peer:settled','remote:begin','remote:settled']); }
            if (capture === 'e2252') { assert.equal(thunderChecked, true); assert.equal(deadlineChecks, (192 + plan.jobs.length) * 2); assert.deepEqual([...snapshots].sort(), ['host:begin','host:settled','peer:begin','peer:settled','remote:begin','remote:settled']); }
            if (capture === 'e2253') { assert.equal(callerChecked, true); assert.equal(thunderChecked, true); assert.equal(deadlineChecks, (192 + plan.jobs.length) * 2); assert.deepEqual([...snapshots].sort(), ['host:begin','host:settled','peer:begin','peer:settled','remote:begin','remote:settled']); }
            if (capture === 'e2254') assert.deepEqual([...snapshots].sort(), ['host:begin','host:settled','peer:begin','peer:settled','remote:begin','remote:settled']); // 같은 최초 할당을 포함한 여섯 전역 물리를 모두 비교한다.
            if (capture === 'e2303') { // 수입 뒤 여섯 전체 관측과 같은 장기 소유자를 확인한다.
                assert.deepEqual([...snapshots].sort(), ['host:begin', 'host:settled', 'peer:begin', 'peer:settled', 'remote:begin', 'remote:settled']);
                assert.deepEqual(auxDifferences, []); assert.deepEqual(arrayDifferences, []); assert.deepEqual(wireDifferences, []); assert.deepEqual(ownerDifferences, []);
                assert.equal(ownerObservations.length, 6);
                for (const current of clients) { // 원래 수집의 같은 SID·소유자·TYPE과 완성 HP다.
                    const session = current.app._campaignWorld.session(), temple = session.world().objects().find(value => value.sid === 15369);
                    assert.equal(session.sp(input.result.remoteIncome.owner), input.result.remoteIncome.afterSp); // 실제 자원 반납 뒤 소유자2의 SP1300을 세 Client에서 확인한다.
                    assert.ok(temple, current.client.role); assert.deepEqual([temple.object.type, temple.object.owner], [123, 2]);
                    const raw = session.core().pool.slot(temple.sid); assert.equal(new DataView(raw.buffer, raw.byteOffset, raw.byteLength).getInt32(26, true), 5000);
                    const golem = session.world().objects().find(value => value.sid === 15371); assert.ok(golem, current.client.role + ' 골렘'); assert.deepEqual([golem.object.type, golem.object.owner], [133, 2]); // 같은 실제 골렘 SID·TYPE·소유자를 세 Client에서 확인한다.
                }
            }
            if (capture === 'e2259' || capture === 'e2261' || capture === 'e2264' || capture === 'e2267' || capture === 'e2286' || capture === 'e2895' || capture === 'e2897' || capture === 'e2900' || capture === 'e2901' || capture === 'e2918' || capture === 'e2923' || capture === 'e2937' || capture === 'e2924' || capture === 'e2914') { // 실제 같은 요청의 103필드와 여섯 Session을 모두 확인한다.
                assert.deepEqual([...snapshots].sort(), ['host:begin','host:settled','peer:begin','peer:settled','remote:begin','remote:settled']);
                assert.deepEqual(auxDifferences,[], '같은 입력의 GameAux 원시 비트');
                assert.deepEqual(arrayDifferences,[], '같은 입력의 GameAux 배열 원소');
                assert.deepEqual(wireDifferences,[], '같은 입력의 GameAux 송신 물리');
                if(capture==='e2267'||capture==='e2286') { assert.equal(ownerObservations.length,6); console.info('별도 소유자 재생 관측',JSON.stringify({observations:ownerObservations,differences:ownerDifferences})); assert.deepEqual(ownerDifferences,[], '같은 입력의 별도 소유자'); }
            }
            if (clockObservation) {
                const observations=clockObservation.records(),changes=observations.filter(row=>row.kind==='poll');
                assert.deepEqual(['host','peer','remote'].map(role=>observations.filter(row=>row.kind==='receive'&&row.role===role).length),[0,10,10]);
                console.info('실제 Runtime 시간 관측',JSON.stringify(observations)); // 실제 원문/위치만 검사 로그에 남긴다.
                // 시간 응답의 앞24BYTE는 실제 Native 원문이며 수신 시각은 같은 C++ OS 조회의 정확한 WallSeconds다.
                for(const received of observations.filter(row=>row.kind==='receive')){
                    const current=clients.find(value=>value.client.role===received.role),sample=Buffer.from(received.sample,'hex');
                    const native=current.client.packets.find(row=>!row.outgoing&&row.packet[1]===5&&row.packet.subarray(0,24).equals(sample.subarray(0,24)));
                    assert.ok(native);assert.ok(received.frame>=native.frame);
                    assert.equal(startupDoubleBits(sample.readDoubleLE(24)),startupDoubleBits(cppRecordedClockWallSeconds(current.client,received)));
                }
                // 실제 Poll의 마지막 보정은 다음 같은 C++ 캡처의 게임/벽시각 차이와 같아야 한다.
                for(const change of changes){
                    const current=clients.find(value=>value.client.role===change.role),next=current.client.frameTable.rows.find(row=>row.phase===0&&row.offset>change.offset);
                    assert.ok(next);assert.equal(Math.round((cppFrameWallSeconds(next.wallBits)-cppFrameWallSeconds(next.gameBits))*1000),change.next|0);
                }
                // 역할별 C++ 전이 프레임을 비교한다. 서로 다른 역할의 콜백 순서는 실제 관측 로그에 보존한다.
                assert.deepEqual(['host','peer','remote'].map(role=>changes.filter(row=>row.role===role).map(row=>[row.frame,row.next|0])),[
                    [], [[1027,238],[1037,-3],[1183,-16],[1240,5],[1307,-6],[1367,8],[1431,-1],[1498,14],[1542,17]], [[160,-28],[351,-9],[489,-14],[608,-7],[751,3]],
                ]);
            }
            for (const current of clients) { // 선택한 완료 프레임의 API/CRT를 소비하고 이후 프레임은 미소비로 남긴다.
                const {source}=replays.get(current.client.role),frame=current.app._gameClock.time().number,wanted=current.client.socketTable.rows.filter(row=>row.frame<frame).length;
                assert.equal(source.progress().consumed,wanted);assert.ok(source.progress().remaining>0);const crt=crtReplays.get(current.client.role);assert.equal(crt.progress().consumed,current.client.crtClock.rows.filter(row=>row.offset<current.tape.position().consumed).length);if(capture === 'e2238')crt.assertComplete();else if(capture === 'e2233')assert.ok(crt.progress().remaining>0);if(current.network.lanLobby().current())assert.equal(current.network.lanLobby().current().failed(),false);
            }
        });
    } finally {
        clockObservation?.stop(); // 대조 기록을 닫은 뒤 정리 중의 정상 배송은 원래 제품 메서드로 수행한다.
        // 기록 재생 범위를 끝낸 뒤 실제 부모부터 생성 역순으로 반납한다. 정리 시계는 다음 C++ 프레임으로 세지 않는다.
        for (const cleanup of cleanups.reverse()) await cleanup();
    }
});
}

