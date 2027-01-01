// 같은 C++ 실행의 실제 앱 자산·제목42·메뉴3을 시각/난수 성공값 대입 없이 대조한다. 창은 열지 않고 Host/Join에서 실제 로컬 TCP를 연다.
import './recorded-lan-choice-buttons.mjs'; // 기록 당시의 LAN 선택 단추를 재생한다(2026-12-25 E3023).
import test from 'node:test';
import assert from 'node:assert/strict';
import { fileURLToPath } from 'node:url';
import { netstormNativeTitle } from '../../webpj/www/editor/netstorm-native-title.js';
import { cppRuntimeLanScene } from './cpp-runtime-lan-support.mjs';
import { MULTIPLAYER_CONNECT } from '../src/editor/netstorm-multiplayer-fort-ui.js';
import { readCppLanReplayInput } from '../tools/cpp-lan-replay-input.mjs';
import { readCppLanActionInput } from '../tools/cpp-lan-action-input.mjs';
import { queueCommittedText } from '../../webpj/www/core/display-text-input.js';
import { InputCode } from '../../webpj/www/core/input-queue.js';
import { withCppRuntimeClockSources, startupDoubleBits } from '../tools/cpp-runtime-startup-replay.mjs';
import { planCppLanFrameOrder } from '../tools/cpp-lan-frame-order.mjs'; // 실제 소켓 개시 뒤에는 같은 번호 교대가 아니라 원래 절대 캡처 순서를 사용한다.
import { replayCppRuntimeTitle } from '../tools/cpp-runtime-title-replay.mjs';
import { replayCppRuntimeMenuFrame, replayCppRuntimeFortFrame } from '../tools/cpp-runtime-menu-frame.mjs';

// 새 임시 사용자 디렉터리의 고정 reader만 사용한다. C++에서 전투 뒤 저장한 checkpoint를 부팅 입력으로 바꾸지 않는다.
const input = readCppLanReplayInput(fileURLToPath(new URL('./fixtures/cpp-lan-frame-input-e2199/', import.meta.url)));
const actions = readCppLanActionInput(fileURLToPath(new URL('./fixtures/cpp-lan-actions-e2211/', import.meta.url)), input); // 같은 실행의 실제 문자/확인 동작 프레임이다.

// 실제 공유 프레임·난수·Native 상태를 해당 C++ 경계와 비교한다. 기록 위치를 맞추려고 시각을 읽지 않는다.
function assertBoundary(app, tape, row) {
    const frame = app._gameClock.time(), state = app._clientLocal.state();
    assert.equal(frame.number, row.frame); assert.deepEqual([frame.game, frame.wall, frame.delta].map(startupDoubleBits), [row.gameBits, row.wallBits, row.deltaBits]);
    assert.deepEqual([app._clientRandom.game.state, app._clientRandom.crt.state], [row.gameRandom, row.crtRandom]);
    assert.deepEqual([state.current[0], state.phase[0]], [row.current, row.statePhase]); assert.equal(tape.position().consumed, row.offset);
}

test('실제 세 LAN 앱은 Connect70 캡처 뒤 전역 Host854·Peer71까지 C++ 경계와 같다', async () => {
    const cleanups = [], lifetime = { after: callback => cleanups.push(callback) };
    try {
        await withCppRuntimeClockSources(async scope => {
            const clients = []; // 실제 세 앱과 각자의 공급원/Native 부모를 함께 살려 역할이 바뀌어도 시계를 재결속하지 않는다.
            // 입력의 Client마다 실제 앱 장면을 시작한다.
            for (const client of input.clients) {
                const scene = cppRuntimeLanScene(lifetime, client, { ports: input.result.ports });
                const result = await scope.start(client, {
                    createApp: scene.createApp, prepareAssets: scene.prepareAssets,
                    afterCapture(app, tape) { assertBoundary(app, tape, client.frameTable.rows[0]); assert.equal(app._clientGameplay.gameServerPort().value, input.result.ports[client.owner]); return { app, tape, state: scene.state(), network: scene.network(), openedSessions: scene.openedSessions }; },
                });
                clients.push({ ...result.body, client, lastDraw: 0 });
            }
            // 생성 순서 host/peer/remote와 다른 순서로 제목과 프레임을 진행해 마지막 생성자의 테이프가 섞이지 않게 검사한다.
            const order = [clients[2], clients[0], clients[1]];
            // 각 앱이 제목 대기 상태인지 확인하고 제목을 재생한다.
            for (const current of order) {
                const { app, tape, state, client } = current, index = client.owner - 1;
                assert.equal(state.poll(), true); assert.equal(netstormNativeTitle(app).waiting(), true);
                assert.equal(tape.position().consumed, client.frameTable.rows[0].offset);
                const title = replayCppRuntimeTitle(app);
                assert.equal(tape.position().consumed, [795395714, 791962202, 793135506][index]);
                assert.equal(title.pumps, [397697826, 395981073, 396567724][index]); assert.equal(title.walls, title.pumps + 5);
                assert.equal(title.presentations.length, 4); assert.ok(title.presentations.slice(0, 3).every(pixels => pixels.some(value => value !== 0)));
                assert.ok(title.presentations[3].every(value => value === 0)); assert.equal(state.poll(), true);
            }
            for (let at = 0; at <= 6; at += 3) { // 세 앱 각각 첫 메뉴2·다음 State4·유지 프레임4를 같은 실제 Native 부모로 실행한다.
                // 세 앱의 메뉴 프레임을 섞은 순서로 진행하며 경계를 대조한다.
                for (const current of order) {
                    const { app, tape, state, client } = current, rows = client.frameTable.rows;
                    if (at) state.poll(); // 다음4는 원래 공통 확정이며 이후 next0의 Poll은 실제 아무 작업 없이 반환한다.
                    app._clientSoundPlayer.recount(); app._clientGuide.run();
                    assert.equal(tape.position().consumed, rows[at + 1].offset - 1); tape.frameBoundary(2); assertBoundary(app, tape, rows[at + 1]);
                    if (at === 6) { // C++ 수집기의 같은 프레임4 입력 위치에서 실제 Multiplayer 명령을 소비한다.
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
                }
            }
            for (const { app, tape, state, client, network } of order) { // 실제 다음 Poll이 Fort/옵션을 설치한 뒤 원래 slot3/4/8을 실행한다.
                assert.equal(await state.poll(), true); app._clientSoundPlayer.recount();
                const handled = await app.platform.extensions.invoke('network.pump', () => assert.fail('실제 LAN slot4 미연결'), app);
                if (!handled) app._campaignWorld.session().pumpLocalConnection();
                app._clientGuide.run(); tape.frameBoundary(2); assertBoundary(app, tape, client.frameTable.rows[10]);
                assert.equal(app._campaignWorld.session().loaded, true); assert.equal(app._surfaceStorage.ownerMode.fort, true);
                assert.equal(app._clientGameplay.world.editor, 0); assert.equal(app.platform.extensions.invoke('network.client', () => assert.fail('같은 LAN owner 미연결'), app), network);
                const current = clients.find(value => value.app === app), ending = await replayCppRuntimeFortFrame(app, { lastDraw: current.lastDraw });
                current.lastDraw = ending.lastDraw;
                assert.equal(ending.waitQueries, 1); assert.equal(ending.sleepHints, 0); assert.equal(ending.rendered, true);
                assert.ok(app.platform.extensions.invoke('input.dialog', () => assert.fail('정식 이름 입력 창 미연결'), app));
                tape.frameBoundary(1); assertBoundary(app, tape, client.frameTable.rows[11]);
                app._gameClock.captureFrame(); tape.frameBoundary(0); assertBoundary(app, tape, client.frameTable.rows[12]);
            }
            // 같은 역할의 실제 입력/네 경계를 공유하고 OS 순서 때문에 조회/성공을 임의 보충하지 않는다.
            async function fortFrame(current, frame) {
                const { app, tape, state, client } = current, rows = client.frameTable.rows, at = (frame - 2) * 3;
                await state.poll(); app._clientSoundPlayer.recount();
                if (!await app.platform.extensions.invoke('network.pump', () => assert.fail('실제 Fort slot4 미연결'), app)) app._campaignWorld.session().pumpLocalConnection();
                app._clientGuide.run(); tape.frameBoundary(2); assertBoundary(app, tape, rows[at + 1]);
                const source = actions.clients.find(value => value.role === client.role), action = source.actions.find(value => value.frame === frame);
                if (action?.operation === 'text') assert.equal(queueCommittedText(app._clientInputQueue, action.argument), true);
                else if (action) {
                    assert.equal(action.operation, 'click');
                    if (action.argument.startsWith('screen:')) {
                        const [x, y] = action.argument.slice(7).split(',').map(Number); // 원래 MCP 좌표의 down/up과 같은 release 포인터를 보존한다.
                        Object.assign(app._input.pointer, { x, y, inside: true, buttons: 0 }); app._clientInputQueue.push(InputCode.leftButton, x, y); app._clientInputQueue.push((InputCode.leftButton | InputCode.release) >>> 0, x, y);
                    } else {
                        assert.equal(frame, 70); assert.equal(action.argument, client.role === 'host' ? 'Host Local Battle' : 'Join Local Battle');
                        const point = app._mainMenu.controlPoint(action.argument); assert.ok(point); Object.assign(app._input.pointer, { x: point.x, y: point.y, inside: true, buttons: 0 });
                        app._mainMenu.pointerDown(point.x, point.y); app._mainMenu.pointerUp(point.x, point.y); // 표시기는 같은 raw 입력만 예약하고 Native 버튼이 실제 기한/명령을 만든다.
                        assert.equal(app._clientInputQueue.peek()?.code, InputCode.leftButton);
                    }
                }
                let ending; // 실패한 실제 입력/준비 위치의 표시 문맥만 읽고 시각/수신/성공 상태는 변경하지 않는다.
                try { ending = await replayCppRuntimeFortFrame(app, { lastDraw: current.lastDraw }); }
                catch (error) { throw new Error(client.role + ' frame' + frame + ' dialog=' + app._mainMenu.dialog?.content?.styleText, { cause: error }); }
                current.lastDraw = ending.lastDraw;
                tape.frameBoundary(1); assertBoundary(app, tape, rows[at + 2]);
                if (frame >= 42) {
                    const bytes = app._clientSubscriber.handle(), name = String.fromCharCode(...bytes.subarray(0, bytes.indexOf(0)));
                    assert.equal(name, source.actions[1].argument); assert.equal(app.platform.extensions.invoke('input.dialog', () => assert.fail('실제 이름 입력 창 미연결'), app), 0);
                }
                if (frame >= 63 && frame < 70) { assert.ok(app._mainMenu.controlPoint('Host Local Battle')); assert.equal(current.openedSessions(), 0); }
                if (frame === 70) { assert.equal(current.openedSessions(), 1); assert.ok(current.network.lanLobby().current(), client.role + ' 실제 소켓 열기 실패 안내: ' + app._mainMenu.dialog?.content?.styleText); /* 부하 때만 드물게 실패해 제품이 띄운 실제 이유를 남긴다. (2026-12-26 E3035) */ assert.equal(current.network.lanLobby().current().isHost(), client.role === 'host'); }
                if (frame === 71) { const lobby = current.network.lanLobby().current(); console.info('LAN 재생 수신 관측', JSON.stringify({ role: client.role, frame, failed: lobby?.failed(), error: lobby?.error(), participants: lobby?.participants() })); } // 경계 일치와 실제 명단/전송 상태를 구분해 후속 수신 대조에 남긴다.
                app._gameClock.captureFrame(); tape.frameBoundary(0); assertBoundary(app, tape, rows[at + 3]);
            }
            for (let frame = 6; frame <= 69; frame++) { // TCP 개시 전에는 세 역할의 이름/Connect 입력을 같은 독립 접두로 대조한다.
                // TCP 개시 전 프레임 6~69를 세 역할에서 차례로 재생한다.
                for (const current of order) await fortFrame(current, frame);
            }
            const plan = planCppLanFrameOrder(input, { firstFrame: 70, stopRole: 'peer', stopFrame: 71 }); // 실제 Peer72 수신 타이밍은 후속 별도 OS 입력 관측 범위다.
            assert.equal(plan.jobs.length, 787);
            for (const job of plan.jobs) { // Host70 뒤 원래 시각 순서로 Host854 수락/Peer71까지 실행한다.
                const current = clients.find(value => value.client.role === job.role); assertBoundary(current.app, current.tape, job.capture); await fortFrame(current, job.frame);
                await new Promise(resolve => job.role === 'peer' && job.frame === 70 ? setTimeout(resolve, 100) : setImmediate(resolve)); // 실제 OS/MessagePort 콜백 기회이며 시각/상태를 쓰지 않는다. Peer70의 실제 TCP 접속은 Linux에서 한 번의 양보보다 늦게 도착하므로 그 프레임 뒤만 더 기다린다.
            }
            assert.deepEqual(clients.map(value => value.openedSessions()), [1, 1, 0]);
        });
    } finally {
        // 기록 재생 범위를 끝낸 뒤 실제 부모부터 생성 역순으로 반납한다. 정리 시계는 다음 C++ 프레임으로 세지 않는다.
        for (const cleanup of cleanups.reverse()) await cleanup();
    }
});

test('같은 실제 Native42 대기 없이 제목 재생을 요청하면 부작용 전에 거부한다', () => {
    assert.throws(() => replayCppRuntimeTitle({}), /수명 누락/u);
});

test('실제 재생 장치는 새 보호 MessagePort를 명시 요청 때 한 번 인계하고 같은 채널을 재사용·반납한다', async t => {
    const scene = cppRuntimeLanScene(t, input.clients[0], { ports: input.result.ports }), app = scene.createApp();
    app._initializeClientRuntime(false); scene.prepareAssets(app); // 실제 OS 시계를 쓰는 장치 검사이며 C++ 기록 경계 일치로 세지 않는다.
    assert.equal(scene.openedSessions(), 0); assert.equal(scene.network().pendingInput(), null);
    const first = await scene.network().ensureChannel(), second = await scene.network().ensureChannel();
    assert.equal(first, second); assert.equal(scene.openedSessions(), 1); assert.equal(scene.network().pendingInput(), null);
});
