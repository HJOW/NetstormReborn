// 원문 Capture 명령(cpppj CaptureInput)을 Electron에서는 화면·게임 소리 WebM 녹화로 제공한다. 원본의 연속 BMP 저장을 대신하는 적응이다.
// 사용: const capture = createScreenCapture(); capture.command(app, event.y). (2026-12-18 WB04-E2803 추가: Capture 명령 미연결)
import { GameRecorder } from '../../../webpj/www/platform/game-recorder.js';
import { openCaptureFailure } from './capture-failure-dialog.js';

// 자동 종료까지의 녹화 시간 한도(초)다. 256MiB 크기 한도는 녹화기가 따로 지킨다.
const MAXIMUM_SECONDS = 1800;

// 녹화기는 첫 시작 때만 현재 화면 Canvas로 만든다. makeRecorder는 시험에서 실제 장치를 바꾼다.
export function createScreenCapture(makeRecorder = app => new GameRecorder({ canvas: app._canvas, audio: () => app._audio, view: app._view() })) {
    const owners = new WeakMap(); // 앱마다 한 녹화기와 자동 종료 뒤 아직 저장하지 않았는지를 보유한다.
    // 원문 Warning은 캠페인에서 억제되므로 상세 로그와 닫을 수 있는 녹화 오류 창도 제공한다.
    const report = (app, error) => { console.warn('Capture failed:', error); app._runScriptCommand({ name: 'Warning', argument: error.message }); openCaptureFailure(app); };
    // 완료한 녹화를 한 번만 내려받는다.
    const save = (app, state) => { if (!state.unsaved) return; state.unsaved = false; state.recorder.download(); };
    return {
        // 원문 순서: 녹화 중이면 끝내고, 인자 1이면 시작하며, 그 밖은 확인 창을 연다.
        command(app, argument) {
            const state = owners.get(app);
            if (state?.recorder.status().recording) return state.recorder.stop().then(() => save(app, state)).catch(error => report(app, error));
            try {
                if (state) save(app, state); // 시간/크기 한도로 스스로 끝난 녹화를 다음 명령에서 저장한다.
                if ((argument | 0) !== 1) return app._openTell('BeginCapture');
                const current = state ?? { recorder: makeRecorder(app), unsaved: false };
                current.recorder.start({ maximumSeconds: MAXIMUM_SECONDS }); current.unsaved = true; owners.set(app, current);
                return true;
            } catch (error) { report(app, error); return false; }
        },
        // Client 반납 때 인코더와 트랙을 돌려준다. 끝내지 않은 녹화는 저장하지 않는다.
        dispose(app) { const state = owners.get(app); if (!state) return undefined; owners.delete(app); return state.recorder.dispose(); },
    };
}
