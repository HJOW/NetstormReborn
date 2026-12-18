// Capture 명령의 cpppj CaptureInput 순서(녹화 중 종료→인자1 시작→그 밖 확인 창)를 WebM 녹화에서 고정한다(2026-12-18 E2803).
import assert from 'node:assert/strict';
import test from 'node:test';
import { createScreenCapture } from '../src/platform/screen-capture.js';

// 호출을 기록하는 가짜 녹화기와 앱이다.
function fixture({ fail = false } = {}) {
    const calls = []; let recording = false;
    const recorder = { status: () => ({ recording }), start: () => { if (fail) throw new Error('소리 장치 없음'); recording = true; calls.push('start'); },
        stop: async () => { recording = false; calls.push('stop'); }, download: () => calls.push('download'), dispose: async () => calls.push('dispose'), end: () => { recording = false; } };
    const app = { _openTell: name => { calls.push('tell:' + name); return true; }, _runScriptCommand: command => calls.push('warning:' + command.argument) };
    return { calls, recorder, app, capture: createScreenCapture(() => recorder) };
}

test('인자 1은 시작하고 녹화 중의 다음 명령은 끝내서 저장한다', async () => {
    const { calls, app, capture } = fixture();
    capture.command(app, 1);
    await capture.command(app, 1);
    assert.deepEqual(calls, ['start', 'stop', 'download']);
});

test('녹화 중이 아니고 인자가 1이 아니면 BeginCapture 확인 창을 연다', () => {
    const { calls, app, capture } = fixture();
    capture.command(app, 0);
    assert.deepEqual(calls, ['tell:BeginCapture']);
});

test('한도로 스스로 끝난 녹화는 다음 명령에서 한 번 저장한다', async () => {
    const { calls, app, recorder, capture } = fixture();
    capture.command(app, 1); recorder.end();
    capture.command(app, 0); capture.command(app, 0);
    assert.deepEqual(calls, ['start', 'download', 'tell:BeginCapture', 'tell:BeginCapture']);
    await capture.dispose(app);
    assert.equal(calls.at(-1), 'dispose');
});

test('시작 실패는 Warning으로 알리고 게임을 멈추지 않는다', () => {
    const { calls, app, capture } = fixture({ fail: true });
    assert.equal(capture.command(app, 1), false);
    assert.deepEqual(calls, ['warning:소리 장치 없음']);
});
