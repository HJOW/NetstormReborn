// 첫 메뉴 프레임의 입력 뒤 실제 게임 본체와 별도 C++ 표시 대기 장치를 같은 Clock으로 대조한다.
import { pollNetstormMenuConnectionHealth, runNetstormMenuBridgeDecay, runNetstormMenuKernelFrame } from '../../webpj/www/core/netstorm-menu-frame.js';
import { ORIGINAL_FRAME_RATE } from '../../webpj/www/core/frame-rate-option.js';

// 원본의 기본75 제한이다. 표시 대기는 캡처/난수/게임 프레임을 전진시키지 않는다.
const FRAME_INTERVAL = 1 / ORIGINAL_FRAME_RATE;

// 비어 있는 입력의 첫 메뉴 꼬리만 실행한다. lastDraw는 원래 Client의 최초0 또는 앞선 실제 표시 장치 반환값이다.
export function replayCppRuntimeMenuFrame(app, { lastDraw = 0 } = {}) {
    const clock = app._gameClock;
    if (!clock || app._campaignWorld || app.state !== 'mainMenu' || !app._clientInputQueue?.empty || !app._mainMenu || !app._surface || !Number.isFinite(lastDraw)) throw new Error('C++ 메뉴 프레임의 실제 앱/빈 입력/표시 수명 누락');
    if (app.options.fixedFrameMs || app._gameData.readInt('frameQuality', 0).value) throw new Error('C++ 메뉴 프레임의 기본 OS 시각/기본 표시 계약');
    pollNetstormMenuConnectionHealth(app); app._runAmbientFrame(); runNetstormMenuBridgeDecay(app); app._sceneMusic.frame(); runNetstormMenuKernelFrame(app);
    return present(app, lastDraw, () => app._mainMenu.render(app._surface));
}

// 실제 입력 뒤 일반 Fort의 같은 생산/Gump/Kernel/자원/진단을 진행하고 원본 표시 장치에 넘긴다.
export async function replayCppRuntimeFortFrame(app, { lastDraw } = {}) {
    const world = app._campaignWorld;
    if (!world || !app._campaignDisplayActive() || !world.session().loaded || !app._surfaceStorage.ownerMode.fort || app._surfaceStorage.ownerMode.battle || !Number.isFinite(lastDraw)) throw new Error('C++ Fort 프레임의 실제 설치/표시 수명 누락');
    if (app.options.fixedFrameMs || app._gameData.readInt('frameQuality', 0).value) throw new Error('C++ Fort 프레임의 기본 OS 시각/기본 표시 계약');
    app._updateLongPress();
    if (!app.platform.extensions.invoke('input.frame', () => { throw new Error('C++ Fort의 실제 Editor 입력 제공자 누락'); }, app)) app._runCampaignInputFrame();
    const inputWorld = app._campaignWorld, input = app.platform.extensions.invoke('input.pending', () => null, app);
    if (input?.then) { await input; if (app._campaignWorld !== inputWorld) throw new Error('C++ Fort 입력 준비 중 실제 World 교체'); } // 같은 실제 OS 준비가 끝나기 전 감시/주변음/표시를 실행하지 않는다.
    pollNetstormMenuConnectionHealth(app);
    const pending = app.platform.extensions.invoke('battle.pollConnectionHealth', () => false, app);
    if (pending?.then) throw new Error('C++ 일반 Fort 프레임에서 비동기 전투 서버 인수 선택');
    app._runAmbientFrame(); world.runBridgeDecay(); app._sceneMusic.frame();
    app._runCampaignProductionFrame(); app._campaignProduction.hud.refresh(); app._clientGump.lifetime().cleanup(); app._clientGump.idle(); app._runCampaignKernelFrame();
    app._syncDialogToMapView();
    const result = present(app, lastDraw, () => app._drawCampaignRendererFrame());
    app._campaignCameraDevice().applyCameraFrame(); app._mods?.afterFrame(); return result;
}

// 기본75의 OS 표시 대기와 실제 CPU 합성을 공유한다. draw는 메뉴/현재 Fort의 실제 출력 본체다.
function present(app, lastDraw, draw) {
    const clock = app._gameClock;
    let waitQueries = 0, sleepHints = 0; // 원래 WaitPresentation의 실제 조회와 Sleep 선택 수이며 게임 사건 수가 아니다.
    if (!clock.paused()) {
        for (;;) { // 기록된 OS 반환값으로만 같은 표시 기한을 검사한다. 캡처나 임의 밀리초를 더하지 않는다.
            waitQueries++; const remaining = FRAME_INTERVAL - (clock.wallSeconds() - lastDraw);
            if (!(remaining > 0)) break;
            if (remaining > 0.003) sleepHints++; // Sleep은 OS 대기 장치이며 기록 시각 재생에서는 실제 시간을 기다리지 않는다.
        }
    }
    const displayedAt = clock.wallSeconds(); // CPP 기본 Frame의 lastDraw 대입은 실제 그리기 앞이다.
    draw(); // Canvas 대역 성공 대신 실제 원본 자산을 CPU 색 번호 표면에 합성한다.
    return { lastDraw: displayedAt, waitQueries, sleepHints, rendered: app._surface.pixels.some(value => value !== 0), random: { game: app._clientRandom.game.state, crt: app._clientRandom.crt.state }, frame: { ...clock.time() } };
}

// 실제 일반 LAN의 입력 뒤 제품 본문을 실행한다. 마지막 C++ 표시 장치와 다음 rAF 예약만 감싼다.
export async function replayCppRuntimeLanFrame(app,{lastDraw}={}) {
    const world=app._campaignWorld,clock=app._gameClock;
    if(!world||(!world.connecting&&!app._campaignDisplayActive())||!world.session().loaded||!app._surfaceStorage.ownerMode.battle||!Number.isFinite(lastDraw))throw new Error('C++ 일반 대기 프레임의 실제 World/표시 수명 누락');
    if(app.options.fixedFrameMs||app._gameData.readInt('frameQuality',0).value)throw new Error('C++ 일반 대기 프레임의 기본 OS 시각/표시 계약');
    app._mods?.beforeInput();app._updateLongPress();
    if(!app.platform.extensions.invoke('input.frame',()=>false,app)&&app._campaignDisplayActive())app._runCampaignInputFrame();
    const pending=app.platform.extensions.invoke('input.pending',()=>null,app);if(pending?.then)await pending;
    const render=app._render,loop=app._startFrameLoop,frame=clock.time().number;let result; // 실제 같은 캡처의 표시 반환과 원래 장치만 보관한다.
    app._render=()=>{result=present(app,lastDraw,()=>{if(app._campaignDisplayActive())app._drawCampaignRendererFrame();else app._mainMenu.render(app._surface);});if(app._campaignDisplayActive())app._campaignCameraDevice().applyCameraFrame();};app._startFrameLoop=()=>{}; // 마지막 CPU 합성은 실행하며 다음 브라우저 프레임만 예약하지 않는다.
    try {
        const value=app._onFrameAfterInput(0);if(value?.then)await value;
        if(app._stateFrame||app._campaignWorld!==world||app._gameClock!==clock||clock.time().number!==frame||!result)throw new Error('C++ 일반 대기 본문의 비동기/캡처/World 교체 또는 표시 누락');
        return result;
    } finally {app._render=render;app._startFrameLoop=loop;}
}

// 이전 대기 접두도 동일한 실제 일반 프레임 본문을 사용한다.
export {replayCppRuntimeLanFrame as replayCppRuntimeLanWaitingFrame};
