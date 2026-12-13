// 같은 C++ 실행의 실제 앱 자산·제목42·메뉴3을 시각/난수 성공값 대입 없이 대조한다. 창/소켓은 열지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { fileURLToPath } from 'node:url';
import { netstormNativeTitle } from '../src/editor/netstorm-native-title.js';
import { attachCppRuntimeNativeScene } from './cpp-runtime-native-support.mjs';
import { readCppLanReplayInput } from '../tools/cpp-lan-replay-input.mjs';
import { withCppRuntimeClockSources, startupDoubleBits } from '../tools/cpp-runtime-startup-replay.mjs';
import { replayCppRuntimeTitle } from '../tools/cpp-runtime-title-replay.mjs';
import { replayCppRuntimeMenuFrame } from '../tools/cpp-runtime-menu-frame.mjs';

// 새 임시 사용자 디렉터리의 고정 reader만 사용한다. C++에서 전투 뒤 저장한 checkpoint를 부팅 입력으로 바꾸지 않는다.
const input = readCppLanReplayInput(fileURLToPath(new URL('./fixtures/cpp-lan-frame-input-e2199/', import.meta.url)));

// 실제 공유 프레임·난수·Native 상태를 해당 C++ 경계와 비교한다. 기록 위치를 맞추려고 시각을 읽지 않는다.
function assertBoundary(app, tape, row) {
    const frame = app._gameClock.time(), state = app._clientLocal.state();
    assert.equal(frame.number, row.frame); assert.deepEqual([frame.game, frame.wall, frame.delta].map(startupDoubleBits), [row.gameBits, row.wallBits, row.deltaBits]);
    assert.deepEqual([app._clientRandom.game.state, app._clientRandom.crt.state], [row.gameRandom, row.crtRandom]);
    assert.deepEqual([state.current[0], state.phase[0]], [row.current, row.statePhase]); assert.equal(tape.position().consumed, row.offset);
}

test('실제 세 앱을 교대로 실행해 메뉴 첫0/2/1부터 State4·후속 메뉴와 Fort 앞0까지 C++와 대조한다', async () => {
    const cleanups = [], lifetime = { after: callback => cleanups.push(callback) };
    try {
        await withCppRuntimeClockSources(async scope => {
            const clients = []; // 실제 세 앱과 각자의 공급원/Native 부모를 함께 살려 역할이 바뀌어도 시계를 재결속하지 않는다.
            for (const client of input.clients) {
                let state;
                const result = await scope.start(client, {
                    prepareAssets(app) { state = attachCppRuntimeNativeScene(lifetime, app, client); },
                    afterCapture(app, tape) { assertBoundary(app, tape, client.frameTable.rows[0]); return { app, tape, state }; },
                });
                clients.push({ ...result.body, client, lastDraw: 0 });
            }
            // 생성 순서 host/peer/remote와 다른 순서로 제목과 프레임을 진행해 마지막 생성자의 테이프가 섞이지 않게 검사한다.
            const order = [clients[2], clients[0], clients[1]];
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
                for (const current of order) {
                    const { app, tape, state, client } = current, rows = client.frameTable.rows;
                    if (at) state.poll(); // 다음4는 원래 공통 확정이며 이후 next0의 Poll은 실제 아무 작업 없이 반환한다.
                    app._clientSoundPlayer.recount(); app._clientGuide.run();
                    assert.equal(tape.position().consumed, rows[at + 1].offset - 1); tape.frameBoundary(2); assertBoundary(app, tape, rows[at + 1]);
                    const ending = replayCppRuntimeMenuFrame(app, { lastDraw: current.lastDraw });
                    current.lastDraw = ending.lastDraw; assert.equal(ending.rendered, true);
                    if (!at) { assert.equal(ending.waitQueries, 1); assert.equal(ending.sleepHints, 0); }
                    else assert.ok(ending.waitQueries > 1); // 실제 기본75 표시 대기의 반복 조회를 생략하거나 한 프레임으로 합치지 않는다.
                    tape.frameBoundary(1); assertBoundary(app, tape, rows[at + 2]);
                    app._gameClock.captureFrame(); tape.frameBoundary(0); assertBoundary(app, tape, rows[at + 3]);
                }
            }
        });
    } finally {
        // 기록 재생 범위를 끝낸 뒤 실제 부모부터 생성 역순으로 반납한다. 정리 시계는 다음 C++ 프레임으로 세지 않는다.
        for (const cleanup of cleanups.reverse()) await cleanup();
    }
});

test('같은 실제 Native42 대기 없이 제목 재생을 요청하면 부작용 전에 거부한다', () => {
    assert.throws(() => replayCppRuntimeTitle({}), /수명 누락/u);
});
