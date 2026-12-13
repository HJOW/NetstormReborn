// 같은 C++ 실행의 실제 앱 자산·제목42·메뉴3을 시각/난수 성공값 대입 없이 대조한다. 창/소켓은 열지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { fileURLToPath } from 'node:url';
import { netstormNativeTitle } from '../src/editor/netstorm-native-title.js';
import { attachCppRuntimeNativeScene } from './cpp-runtime-native-support.mjs';
import { readCppLanReplayInput } from '../tools/cpp-lan-replay-input.mjs';
import { replayCppRuntimeStartup, startupDoubleBits } from '../tools/cpp-runtime-startup-replay.mjs';
import { replayCppRuntimeTitle } from '../tools/cpp-runtime-title-replay.mjs';
import { replayCppRuntimeMenuFrame } from '../tools/cpp-runtime-menu-frame.mjs';

// 새 임시 사용자 디렉터리의 고정 reader만 사용한다. C++에서 전투 뒤 저장한 checkpoint를 부팅 입력으로 바꾸지 않는다.
const input = readCppLanReplayInput(fileURLToPath(new URL('./fixtures/cpp-lan-frame-input-e2199/', import.meta.url)));

test('실제 앱 세 시작의 제목·첫 메뉴0/2/1과 다음0은 C++ 시각 비트·두 난수·기록 위치와 같다', async () => {
    // 관측 파일의 거대한 반복도 제품 제목 루프가 한 번씩 실행한다. 메시지 펌프를 프레임/종료 성공으로 치환하지 않는다.
    for (const [index, client] of input.clients.entries()) {
        const cleanups = [], scope = { after: callback => cleanups.push(callback) }; let state;
        try {
            const result = await replayCppRuntimeStartup(client, {
                prepareAssets(app) { state = attachCppRuntimeNativeScene(scope, app, client); },
                afterCapture(app, tape) {
                    assert.equal(state.poll(), true); assert.equal(netstormNativeTitle(app).waiting(), true);
                    assert.equal(tape.position().consumed, client.frameTable.rows[0].offset);
                    const title = replayCppRuntimeTitle(app), titleEnd = tape.position().consumed;
                    assert.equal(state.poll(), true);
                    app._clientSoundPlayer.recount(); // 같은 CPP slot3의 실제 비활성 효과음 집계다.
                    app._clientGuide.run(); // CPP MissionFrame과 같은 입력 직전 위치에서 실제 비활성 Guide를 실행한다.
                    assert.equal(tape.position().consumed, client.frameTable.rows[1].offset - 1);
                    tape.frameBoundary(2); // 실제 입력 앞단의 관측 표지만 소비한다. 시각 호출을 보충하지 않는다.
                    const blocks = app._clientLocal.state(), frame = app._gameClock.time();
                    const beforeInput = { titleEnd, pumps: title.pumps, walls: title.walls, presentations: title.presentations, bits: [frame.game, frame.wall, frame.delta].map(startupDoubleBits),
                        random: [app._clientRandom.game.state, app._clientRandom.crt.state], state: [blocks.current[0], blocks.phase[0], blocks.next[0]], position: tape.position() };
                    const ending = replayCppRuntimeMenuFrame(app); tape.frameBoundary(1); const endPosition = tape.position();
                    const next = { ...app._gameClock.captureFrame() }; tape.frameBoundary(0);
                    return { ...beforeInput, ending, endPosition, next, nextPosition: tape.position() };
                },
            });
            const expected = client.frameTable.rows[1], body = result.body;
            assert.deepEqual(result.bits, [client.frameTable.rows[0].gameBits, client.frameTable.rows[0].wallBits, client.frameTable.rows[0].deltaBits]);
            assert.deepEqual(body.bits, [expected.gameBits, expected.wallBits, expected.deltaBits]);
            assert.deepEqual(body.random, [expected.gameRandom, expected.crtRandom]); assert.deepEqual(body.state, [0, 3, 4]);
            assert.equal(body.titleEnd, [795395714, 791962202, 793135506][index]);
            assert.equal(body.pumps, [397697826, 395981073, 396567724][index]); assert.equal(body.walls, body.pumps + 5);
            assert.equal(body.presentations.length, 4); assert.ok(body.presentations.slice(0, 3).every(pixels => pixels.some(value => value !== 0)));
            assert.ok(body.presentations[3].every(value => value === 0));
            // 실제 메인 부모의 활동 기한 생성까지 연결한 뒤 C++ 첫 입력 경계의 정확한 소비 위치를 확인한다.
            assert.equal(body.position.consumed, expected.offset); assert.equal(body.position.nextKind, 1);
            const end = client.frameTable.rows[2], next = client.frameTable.rows[3];
            assert.equal(body.ending.frame.number, end.frame); assert.deepEqual([body.ending.frame.game, body.ending.frame.wall, body.ending.frame.delta].map(startupDoubleBits), [end.gameBits, end.wallBits, end.deltaBits]);
            assert.deepEqual(body.ending.random, { game: end.gameRandom, crt: end.crtRandom }); assert.equal(body.endPosition.consumed, end.offset);
            assert.equal(body.ending.waitQueries, 1); assert.equal(body.ending.sleepHints, 0); assert.equal(body.ending.rendered, true);
            assert.equal(body.next.number, next.frame); assert.deepEqual([body.next.game, body.next.wall, body.next.delta].map(startupDoubleBits), [next.gameBits, next.wallBits, next.deltaBits]); assert.equal(body.nextPosition.consumed, next.offset);
        } finally {
            // 실제 부모부터 반납하고 앱 저장소·보호 파일의 생성 역순으로 수명을 끝낸다.
            for (const cleanup of cleanups.reverse()) await cleanup();
        }
    }
});

test('같은 실제 Native42 대기 없이 제목 재생을 요청하면 부작용 전에 거부한다', () => {
    assert.throws(() => replayCppRuntimeTitle({}), /수명 누락/u);
});
