// Electron의 호스트 기능 선언과 배포판 일본어 글꼴을 공유 게임에 주입한다. Node API는 사용하지 않는다.
import { createRegisteredGlyphRasterizer } from '../../../webpj/www/platform/glyph-rasterizer.js';
import { JAPANESE_FONT_FAMILY } from '../../../webpj/www/assets/japanese-asset-config.js';
import { electronHost } from './host-bridge.js';
import { createFileStorage } from './file-storage.js';
// 파일 초기화/종료와 같은 확인 창 문구를 호스트 확장으로 제공한다.
import { createResetExtensions } from './reset-all.js';
// 메모리 기본값 대신 사용자 Cache의 실제 색표 파일 제공자를 주입한다.
import { createColorMapFiles } from './color-map-files.js';
// 일반 종료와 원문 종료 확인 창은 별도 데스크톱 제공자가 맡는다.
import { createQuitExtensions } from './quit.js';
// CPP 목록과 즉시 해상도 변경/저장을 연결한다.
import { createDisplayExtensions } from './display-modes.js';
// 선택된 화면만 Electron 전용 WebGL2 출력으로 전달한다.
import { ElectronUpscaleController } from './upscale-controller.js';
// 18차 향상된 에셋의 선택·묶음 읽기·두 배 화면을 같은 표시 장치에 연결한다(E3015).
import { EnhancedOutput } from './enhanced-output.js';
// 같은 표시 장치의 선택을 양쪽 게임 Options에 제공한다.
import { createUpscaleMenuExtensions } from './upscale-menu.js';
import { reportGameError } from '../../../webpj/www/platform/error-reporting.js';
// 전체화면의 현재 상태/비동기 전환과 확인 창을 제공한다.
import { createScreenModeExtensions } from './screen-mode.js';
// 전체화면 비트64에 대응하는 원본 RGBA 소프트웨어 커서 표시 장치다.
import { createSoftwareCursorExtensions } from './software-cursor.js';
// 실제 목록 제공자가 연결된 배포판에만 Edit 메뉴를 주입한다.
import { createEditorExtensions } from './editor-runtime.js';
// 첫 실행과 Intro 단추의 인트로 영상 재생 장치다. (2026-12-26 E3035)
import { createIntroExtensions } from './intro-movie.js';
// 실제 Client의 연결 owner/현재 시계·CRT와 최종 비동기 정리만 제공한다. LAN 메뉴는 후속 UI가 맡는다.
import { createNetworkClientExtensions } from './network-client.js';
// Player 메뉴가 원문 주소 구문을 해석할 때 기존 로컬 전용 코덱을 사용한다.
import { RootAddressCodec } from '../root/address-codec.js';
import { openTechnicalHelp } from './technical-help.js';
// CPP 호스트 화면 노드를 등록부에 같은 순서로 두는 그림자 노드(EL-9-74)다.
import { hostDisplayShadow } from './host-display-shadow.js';
// 고정 사용자 기록의 Ctrl+F7 재생을 실제 Client 입력에 연결한다.
import { createBuildReplayExtensions } from './build-replay-runtime.js';
import { dumpDiagnosticKey } from './diagnostic-dump.js';
// 최초 UI 뒤 같은 Client의 장기 건설 기록기를 설치한다.
import { createBuildRecordRuntime } from './build-record-runtime.js';
// World 없는 메뉴의 실제 F6 큐 수신을 선택한다.
import { dispatchMenuBuildRecordFrame } from './menu-build-record-input.js';

// 글꼴 요청은 앱 주소의 fonts로만 간다. 메인 프로세스가 개발/배포판의 외장 fonts 폴더에 대응시킨다.
const JAPANESE_FONT_FILE = 'data/fonts/NotoSansJP-VariableFont_wght.ttf';

// 외장 가변 TTF를 실제 FontFace로 준비한 뒤 공용 Canvas 래스터라이저를 만든다. 반납/실패 시 자신이 등록한 face만 제거한다.
export async function createLocalJapaneseGlyphRasterizer({ document }) {
    const view = document.defaultView, FontFaceClass = view.FontFace;
    const url = new URL(JAPANESE_FONT_FILE, document.baseURI);
    const face = new FontFaceClass(JAPANESE_FONT_FAMILY, `url("${url.href}")`, { weight: '100 900', style: 'normal' });
    try {
        await face.load();
        document.fonts.add(face);
        return createRegisteredGlyphRasterizer({ document, family: JAPANESE_FONT_FAMILY, releaseFonts: () => document.fonts.delete(face) });
    } catch (error) { document.fonts.delete(face); throw error; }
}

// 연결된 해상도·종료·파일 저장·확인된 초기화를 제공한다. 전체화면·Edit·LAN은 각 후속 단계에서 켠다.
export function createElectronPlatform(host = electronHost(), { createUpscaler = null, report = reportGameError, readCrtClock = () => Math.trunc(performance.now()) } = {}) {
    if (!host) throw new Error('Electron 호스트 연결이 없습니다.');
    if (typeof readCrtClock !== 'function') throw new TypeError('Electron CRT clock의 실제 동기 장치 필요');
    const intro=createIntroExtensions(host),editor=createEditorExtensions(host),network=createNetworkClientExtensions(host),recording=createBuildRecordRuntime(host),playerAddresses=new RootAddressCodec({ resolveLocalName: name => typeof host.localName === 'function' ? host.localName(name) : null }); // 이름 실패도 원문처럼 주소 없음이며 외부 DNS를 부르지 않는다.
    // 현재 앱 수명의 출력 장치와 실제 표시 설정을 서로 빌린다. 웹 플랫폼에는 설치되지 않는다.
    let activeOutput = null, activeApp = null, activeDocument = null;
    const displayError = error => report('upscale-display', error, {}, '업스케일 화면 설정을 복구하지 못했습니다.');
    const display = createDisplayExtensions(host, { getOutput: () => activeOutput, getPixelRatio: () => activeDocument?.defaultView?.devicePixelRatio ?? 1, getMaxCanvasPixels: () => activeApp?.options?.maxCanvasPixels ?? 16_777_216, allowStoredUpscale: true, onError: displayError });
    // GPU 손실은 현재 그리기가 끝난 뒤 같은 앱 수명의 일반 화면으로 복구한다.
    const createOutput = (app, document) => {
        let output;
        // 업스케일 실패를 알리고 큰 해상도면 기본 표시로 되돌리는 함수이다.
        const reportOutput = error => {
            report('upscale', error, { state: app.state }, '업스케일을 사용할 수 없어 기본 표시로 전환합니다.');
            if (display['display.currentSize']().width <= 1280) return;
            queueMicrotask(() => {
                if (activeOutput !== output || app._presenter?.output !== output) return;
                try { if (display['display.recoverUpscale']()) app._applyLayout(); } catch (failure) { displayError(failure); }
            });
        };
        // 켜고 끌 때와 그림이 준비됐을 때 메뉴와 월드를 처음부터 다시 그린다. 묶음 장치가 없는 호스트에는 만들지 않는다(E3015).
        const redraw = () => { app._displayDirty = true; if (app._mainMenu) app._mainMenu.dirty = true; if (app._terrainPreview) app._terrainPreview.dirty = true; app._clientRenderer?.invalidateAll(); };
        const enhanced = host.enhanced ? new EnhancedOutput(document, { host: host.enhanced, redraw, report: error => report('enhanced-assets', error, { state: app.state }, '향상된 에셋을 쓸 수 없어 원본 그림을 표시합니다.') }) : null;
        output = new ElectronUpscaleController(document, { enhanced, read: () => host.display.readUpscale?.() ?? false, write: value => { if (typeof host.display.writeUpscale !== 'function') throw new Error('업스케일 설정 저장 장치가 없습니다.'); host.display.writeUpscale(value); }, readAntiAliasing: () => host.display.readAntiAlias?.() ?? false, writeAntiAliasing: value => { if (typeof host.display.writeAntiAlias !== 'function') throw new Error('안티앨리어싱 설정 저장 장치가 없습니다.'); host.display.writeAntiAlias(value); }, changed: () => { app._displayDirty = true; app._clientRenderer?.invalidateAll(); }, report: reportOutput, ...(createUpscaler ? { create: createUpscaler } : {}) });
        activeOutput = output; activeApp = app; activeDocument = document;
        try { display['display.prepareUpscale'](); } catch (error) { displayError(error); }
        void enhanced?.start(); // 게임 자료를 읽기 전에 그림의 출처를 기억하기 시작한다.
        return output;
    };
    // 양쪽 callback 예비 검사를 모두 통과해야 Native 연결표/메뉴의 실제 정리를 시작한다.
    const assertCanDispose=(app)=>{network['client.assertCanDispose']?.(app);editor['client.assertCanDispose']?.(app);};
    // CPP Client 소멸자의 DisposeMods→ShutdownDevices→menu.reset 순서다. 같은 Player/시계가 살아 있을 때 Editor도 반납하고 OS 완료는 기다린다.
    const dispose=(app)=>{
        assertCanDispose(app);intro.dispose(app);app._mods?.end('destroy');app._campaignWorld?.session().retireRecovery();network['client.shutdownDevices']?.(app);let failure; // MOD 종료 뒤 저장 세대를 닫고 Native 장치를 종료한다. 파일/장부 조회는 World 반납까지 유지한다.
        try{editor['client.dispose']?.(app);}catch(error){failure=error;}
        try{recording.dispose(app);}catch(error){failure??=error;} // Client 진단 FILE도 같은 수명에서 반납한다.
        const pending=network['client.dispose']?.(app);
        if(failure){pending?.catch?.(error=>console.error('World 반납 실패 뒤 네트워크 최종 종료:',error));throw failure;} // 첫 동기 실패를 보존하면서 이미 시작한 OS 종료도 마친다.
        return pending;
    };
    // 실제 편집 모달과 예약 입력을 먼저 처리하고 남은 메뉴 기록 키만 소비한다.
    const inputFrame=(app)=>{const handled=editor['input.frame']?.(app)??false;return handled||dispatchMenuBuildRecordFrame(app,recording);};
    // 네트워크가 맡지 않은 실제 편집 Poll만 같은 위치에서 실행한다. Promise의 진릿값으로 소비 여부를 추정하지 않는다.
    const pollNative=(app)=>{
        hostDisplayShadow(app).followScreen(); // 전투 결과 배경을 현재 화면 크기에 맞춘다(E3044).
        const destination=network['network.stateDestination']?.(app)??0; // 실제 현재 메타가 예약한 같은 next만 다른 Native 부모에 넘긴다.
        if(destination===3){if(typeof editor['state.pollMainMenu']!=='function')throw new Error('메타 복귀의 실제 메뉴 부모 미연결');return editor['state.pollMainMenu'](app);}
        if(destination===6){if(typeof editor['state.pollMultiplayerFort']!=='function')throw new Error('메타 복귀의 실제 일반 Fort 부모 미연결');return editor['state.pollMultiplayerFort'](app);}
        if(destination===7){
            const pending=editor['state.poll']?.(app);if(pending)return pending; // 실제 일반 시작의 비동기 완료/실패를 공유 프레임까지 보존한다.
            if(!app._campaignWorld&&app._clientGuide?.pending().pending())return false; // World 없는 실제 Guide 요청은 공유 앱의 기존 State7 부모가 소비한다.
            throw new Error('메타 인계의 실제 Guide/World State7 부모 미연결');
        }
        if(destination)throw new Error('메타 인계의 실제 Native 부모 미연결:'+destination);
        const selected=network['state.poll']?.(app)??false;return selected?.then?selected.then((handled)=>handled||editor['state.poll']?.(app)||false):selected||editor['state.poll']?.(app)||false;
    };
    // 공통 호스트 큐의 복구 명령은 같은 Native Poll 뒤 실제 State7/8 부모에 인계한다.
    const poll=app=>network['battle.pollReconnectRequest']?network['battle.pollReconnectRequest'](app,()=>pollNative(app),request=>{
        if(typeof editor['battle.startLan']!=='function')throw new Error('LAN 복구의 실제 State7 설치 부모 미연결');
        return editor['battle.startLan'](app,request);
    },(reason)=>{
        if(typeof editor['battle.showRecoveryFailure']!=='function')throw new Error('복구 거절의 실제 메뉴/Tell 부모 미연결');
        return editor['battle.showRecoveryFailure'](app,reason); // reason은 MOD 입장 거절 원인이며 복구 읽기 실패는 없음(undefined)이다. (2026-12-23 E2976)
    }):pollNative(app);
    // 일반 LAN World의 OS 연결 상태만 비동기로 처리한다. 내부 미션과 편집 상태는 기존 동기 경로를 유지한다.
    const pollLocalConnection=(app,world)=>{
        if(app._campaignWorld!==world)throw new Error('로컬 Poll의 현재 World 교체');
        const session=world.session(),role=session.sharedConnectionTransport()?.role;
        return role==='LanHost'||role==='LanClient'?session.pollLocalConnectionStateAsync():session.pollLocalConnectionState();
    };
    // 두 실제 소비자의 미완료 callback/서버 인수를 모두 반납 전에 기다린다.
    const awaitCallbacks=app=>{const tasks=[network['client.awaitCallbacks']?.(app),editor['client.awaitCallbacks']?.(app)].filter(value=>value?.then);return tasks.length?Promise.all(tasks):undefined;};
    // 비동기 Native 배송 중 종료는 실제 callback 복귀를 기다린 뒤 동일 세대의 정리를 시작한다.
    const prepareQuit=(app)=>{const connections=app._clientConnections,local=app._clientLocal,pending=awaitCallbacks(app);if(!pending)return dispose(app);return pending.then(()=>{if(app._clientConnections!==connections||app._clientLocal!==local)throw new Error('종료 대기 중 자연 Client 교체');return dispose(app);});};
    // CPP DisposeMods→RetireRecovery→DisposeLanRecovery 뒤에만 사용자 파일을 초기화한다. 비동기 MOD 종료 중 새 앱으로 바뀌면 삭제하지 않는다.
    const beforeReset=app=>{
        if(!app)return;const local=app._clientLocal,connections=app._clientConnections,root=app._root,generation=app._loadGeneration,mods=app._mods,world=app._campaignWorld;
        const current=()=>{if(app._clientLocal!==local||app._clientConnections!==connections||app._root!==root||app._loadGeneration!==generation||app._mods!==mods||app._campaignWorld!==world)throw new Error('초기화 대기 중 앱/Client/World 교체');}; // 원래 확인을 받은 앱/전투 세대만 삭제·종료한다.
        const close=()=>{current();world?.session().retireRecovery();network['battle.retireContext']?.(app,world);network['client.retireRecovery']?.(app);const pending=mods?.dispose();return pending?.then?pending.then(current):current();}; // End 오류 보존→lease/전투/Client 반납→실행기 최종 취소 순서다.
        const end=()=>{current();assertCanDispose(app);const pending=mods?.end?.('destroy');return pending?.then?pending.then(close):close();}; // Native OS 완료를 기다린 뒤에만 MOD와 저장 수명을 종료한다.
        const pending=awaitCallbacks(app);return pending?.then?pending.then(end):end();
    };
    // Renderer 단조 시각은 게임 정지/보정 시계와 독립이며 Node API를 노출하지 않는다.
    // cpppj처럼 Ctrl+Shift+F7은 객체/프로세스 덤프를 남긴 뒤 같은 사건을 건설 기록 입력에도 넘긴다(2026-12-18 E2804).
    const buildReplay = createBuildReplayExtensions(host)['input.buildReplayKey'];
    // 기록 파일 장치가 없는 호스트에는 원래처럼 입력 확장을 만들지 않는다.
    const buildReplayKey = buildReplay && ((app, event) => { dumpDiagnosticKey(app, event); return buildReplay(app, event); });
    return { kind: 'electron', capabilities: { canQuit: true, hasEditor: typeof host.editorCatalog?.list === 'function', hasLan: typeof editor['multiplayer.connect']==='function'&&typeof network['multiplayer.startLobby']==='function', hasDisplayModes: true, storageKind: 'files' }, storage: createFileStorage(host), createJapaneseGlyphRasterizer: createLocalJapaneseGlyphRasterizer, extensions: { ...createResetExtensions(host,beforeReset), ...createQuitExtensions(host), ...display, ...createUpscaleMenuExtensions({ report, isForced: () => display['display.currentSize']().width > 1280 }), ...createScreenModeExtensions(host), ...createSoftwareCursorExtensions({ enhancedCursor: (cursor) => activeOutput?.enhanced?.cursorFor(cursor) ?? null }), ...createBuildReplayExtensions(host), ...(buildReplayKey ? { 'input.buildReplayKey': buildReplayKey } : {}), ...editor, ...network, ...intro.extensions, 'input.frame': inputFrame, 'input.menuBuildRecordEnabled': () => true, 'input.buildRecordKey': (app, event) => recording.key(app, event), 'cursor.recordDeveloperBuildPlacement': (app, ...args) => recording.record(app, ...args), 'developer.recordLabel': (app, name) => recording.label(app, name), 'client.ready': (app) => { const owner=network['client.ready']?.(app); recording.ready(app); intro.ready(app); hostDisplayShadow(app).composeMainMenu(); return owner; }, 'production.deferGridAttach': () => true, // CPP는 LAN 시작 도킹에서 생산 격자를 다시 붙이지 않고 프레임 Idle에 맡긴다(EL-9-76).
 'client.crtClock': () => readCrtClock(), 'presentation.technicalHelpAvailable': () => true, 'presentation.technicalHelp': openTechnicalHelp, 'presentation.createOutput':createOutput, 'state.poll':poll, 'state.pollLocalConnection':pollLocalConnection, 'network.parsePlayerAddress': (_app, address, port) => playerAddresses.parse(address, port), 'client.assertCanDispose':assertCanDispose, 'client.dispose':dispose, 'client.prepareQuit':prepareQuit, 'client.awaitCallbacks':awaitCallbacks }, createColorMapFiles: () => createColorMapFiles(host) };
}
