// 첫 메뉴 프레임의 입력 뒤 실제 게임 본체와 별도 C++ 표시 대기 장치를 같은 Clock으로 대조한다.
import { runNetstormMenuBridgeDecay, runNetstormMenuKernelFrame } from '../../webpj/www/core/netstorm-menu-frame.js';
import { ORIGINAL_FRAME_RATE } from '../../webpj/www/core/frame-rate-option.js';

// 원본의 기본75 제한이다. 표시 대기는 캡처/난수/게임 프레임을 전진시키지 않는다.
const FRAME_INTERVAL = 1 / ORIGINAL_FRAME_RATE;

// 비어 있는 입력의 첫 메뉴 꼬리만 실행한다. lastDraw는 원래 Client의 최초0 또는 앞선 실제 표시 장치 반환값이다.
export function replayCppRuntimeMenuFrame(app, { lastDraw = 0 } = {}) {
    const clock = app._gameClock;
    if (!clock || app._campaignWorld || app.state !== 'mainMenu' || !app._clientInputQueue?.empty || !app._mainMenu || !app._surface || !Number.isFinite(lastDraw)) throw new Error('C++ 메뉴 프레임의 실제 앱/빈 입력/표시 수명 누락');
    if (app.options.fixedFrameMs || app._gameData.readInt('frameQuality', 0).value) throw new Error('C++ 메뉴 프레임의 기본 OS 시각/기본 표시 계약');
    app._runAmbientFrame(); runNetstormMenuBridgeDecay(app); app._sceneMusic.frame(); runNetstormMenuKernelFrame(app);
    let waitQueries = 0, sleepHints = 0; // 원래 WaitPresentation의 실제 조회와 Sleep 선택 수이며 게임 사건 수가 아니다.
    if (!clock.paused()) {
        for (;;) { // 기록된 OS 반환값으로만 같은 표시 기한을 검사한다. 캡처나 임의 밀리초를 더하지 않는다.
            waitQueries++; const remaining = FRAME_INTERVAL - (clock.wallSeconds() - lastDraw);
            if (!(remaining > 0)) break;
            if (remaining > 0.003) sleepHints++; // Sleep은 OS 대기 장치이며 기록 시각 재생에서는 실제 시간을 기다리지 않는다.
        }
    }
    const displayedAt = clock.wallSeconds(); // CPP 기본 Frame의 lastDraw 대입은 실제 그리기 앞이다.
    app._mainMenu.render(app._surface); // Canvas 대역 성공 대신 실제 원본 자산을 CPU 색 번호 표면에 합성한다.
    return { lastDraw: displayedAt, waitQueries, sleepHints, rendered: app._surface.pixels.some(value => value !== 0), random: { game: app._clientRandom.game.state, crt: app._clientRandom.crt.state }, frame: { ...clock.time() } };
}
