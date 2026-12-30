// elecpj(Electron 판) 메인 프로세스 진입점이다. 창 하나를 만들고 webpj 와 같은 게임 화면을 앱 전용 주소(netstorm-app://game/)로 띄운다.
// 사용: elecpj 폴더에서 `npm start`(= electron .). 렌더러 번들은 먼저 `npm run build` 로 app/dist 에 만들어 둔다.
// 보안 원칙(AGENTS elecpj): 렌더러와 모드 실행 환경에는 Node.js API 를 노출하지 않는다(contextIsolation·sandbox·nodeIntegration 꺼짐).
//   렌더러가 쓰는 호스트 기능은 preload 가 공개하는 window.netstormHost 의 작은 API 뿐이며, 그 처리는 이 파일의 IPC 처리기가 맡는다.
//   Electron 의 자동 업데이트·충돌 보고 업로드 모듈은 쓰지 않는다(외부 접속 금지).
// (2026-12-01 WB04-E1506: elecpj 구조 신설 때 추가)
'use strict';

// 경로 처리를 위한 Node 모듈이다.
const path = require('node:path');
// 기록 파일을 읽고 쓰는 Node 파일 시스템 모듈이다.
const fs = require('node:fs');
// 실행 환경을 오류 로그 머리말에 기록하는 OS 경계다.
const os = require('node:os');
const { pathToFileURL } = require('node:url');
const { app, BrowserWindow, Menu, ipcMain, net, protocol, session, shell, dialog, MessageChannelMain } = require('electron');
const { APP_SCHEME, APP_HOST, REPO_ROOT, contentRoots, resolveRequestFile, isAppUrl, userDataRoot, legacySourceRoot } = require('./app-paths.js');
// 설정/진행은 native cfg, 모드는 제한된 JSON으로 저장하는 호환 어댑터다.
const { OptionsFileStore } = require('./options-file-store.js');
// 렌더러의 파일 저장은 사용자 루트의 Captures 아래로만 받는다.
const { makeDownloadHandler } = require('./download-policy.js');
const { makeStorageRequestHandler } = require('./storage-ipc.js');
// 사용자 확인 뒤 고정 저장 항목만 초기화하는 동기 IPC 처리기다.
const { makeResetRequestHandler } = require('./reset-ipc.js');
// 자기 복구 lease·FILE 반납과 초기화 뒤 직접 쓰기 차단을 한 경계에서 소유한다.
const { createRecoveryResetBoundary } = require('./recovery-reset.js');
// 사용자 Cache의 단일 색표 파일만 제공하는 고정 바이너리 IPC다.
const { ColorCacheFile, makeColorCacheHandler } = require('./color-cache.js');
// 개발자 HTML은 고정 사용자 Cache 파일과 제한된 대여만 제공한다.
const { HelpListFile, makeHelpListHandler, makeHelpListOpenHandler } = require('./help-list-file.js');
// 최근 활동/상세 예외/메인 종료와 renderer 로그의 공통 경계다.
const { ErrorLog } = require('./error-log.js');
const { makeLogRequestHandler, makeConsoleLogHandler } = require('./log-ipc.js');
const { installCrashLogging } = require('./crash-logging.js');
// 창/OS 닫기와 정리 완료 IPC를 구분해 저장 전에 렌더러를 소멸시키지 않는다.
const { createQuitGate } = require('./quit-gate.js');
// 현재 해상도 조회와 즉시 적용/원자 저장만 공개한다.
const { makeDisplayHandler } = require('./display-ipc.js');
// 18차 향상된 에셋 묶음의 검증과 그 결과에 따른 주소 개방을 맡는다(E3015).
const { EnhancedPack, makeEnhancedHandlers } = require('./enhanced-ipc.js');
// 인트로 영상의 파일 목록과 봤음 표시만 다룬다. (2026-12-26 E3035)
const { automated, makeIntroHandler } = require('./intro-ipc.js');
// 비동기 전체화면 전환과 확인된 C++ 호환 저장을 소유한다.
const { createScreenModeController } = require('./screen-mode.js');
// 보호된 맵 목록만 제공하고 파일/Node 권한은 메인에 남긴다.
const { EditorCatalogDevice, editorCatalogRoots, makeEditorCatalogHandler } = require('./editor-catalog-ipc.js');
// 상태/단계 요청도 동일한 목록 owner와 최상위 문서만 사용한다.
const { makeEditorImportStatusHandler, makeEditorImportHandler } = require('./editor-import-ipc.js');
// 사용자 저장 상태 한 파일의 순차 읽기만 허용한다.
const { SavedStateFile, makeSavedStateFileHandler } = require('./saved-state-file.js');
// 파일 거래 구현은 Node 대상 CommonJS 번들에서만 읽고 renderer에는 제한된 값 IPC만 공개한다.
const { LanRecoveryHostService, makeLanRecoveryHandler, builtLanRecoveryValidation } = require('../app/dist/recovery-host.cjs');
// 실제 편집 파일 접근은 위 목록 장치의 같은 보호 namespace에서 처리한다.
const { makeEditorFilesHandler } = require('./editor-files-ipc.js');
// 앱 내부 서버는 같은 사용자 홈/실제 worker와 보호된 고정 연산만 사용한다.
const { LocalRootService } = require('./local-root-service.js');
const { makeLocalRootHandler } = require('./local-root-ipc.js');
const { findLocalRoot } = require('./local-root-presence-query.js'); // 내장 IPC와 원문 Windows 창 조회를 구별해 실제 존재를 확인한다.
const { rootPresenceRoot } = require('./root-presence-root.js'); // 게임 프로필이 달라도 같은 OS 사용자의 존재 IPC를 조회한다.
// Client 서버 목록 한 파일만 사용자 Saves에 읽고 쓰는 보호 장치다.
const { ClientRootServerListFile, makeClientRootServerListHandler } = require('./client-root-server-list.js');
// Client 세대별 패킷 기록은 사용자 Diagnostics의 실제 FILE만 보유한다.
const { ClientPacketRecordFiles, makeClientPacketRecordHandler } = require('./client-packet-record.js');
// 건설 기록은 사용자 Captures의 고정 번호 파일만 읽는다.
const { BuildReplayFile, makeBuildReplayHandler } = require('./build-replay-file.js');
// 최상위 게임 문서 하나의 실제 LAN MessagePort/소켓을 같은 앱 수명으로 보유한다.
const { LanPortController } = require('./lan-port-controller.js');
// 이름 해석은 현재 PC와 localhost만 동기로 조회하며 외부 DNS를 호출하지 않는다.
const { LanSyncNameResolver } = require('./lan-sync-name.js'); // Player 동기 이름 조회는 별도 링크 로컬 worker에 맡긴다.
const { makeLocalNameHandler } = require('./local-name-ipc.js');

// 최초 창의 내용 영역 크기다. 원본 10.78 의 기본 해상도 1024×768 과 같다. (2026-12-01 WB04-E1506)
const INITIAL_WIDTH = 1024;
const INITIAL_HEIGHT = 768;

// 게임 화면 문서의 주소다. (2026-12-01 WB04-E1506)
const START_URL = `${APP_SCHEME}://${APP_HOST}/index.html`;

// preload 와 주고받는 IPC 통로 이름이다. preload/preload.js 의 같은 상수와 반드시 같아야 하며 tests/structure.test.mjs 가 대조한다. (2026-12-01 WB04-E1506)
const IPC_HOST_INFO = 'netstorm:host-info';
const IPC_QUIT = 'netstorm:quit';
// 문자열 저장 연산만 받는 동기 통로다. 공유 Settings/Progress의 즉시 저장 계약을 유지한다.
const IPC_STORAGE = 'netstorm:storage';
// 초기화 완료 응답 뒤에만 기존 quit을 요청한다.
const IPC_RESET_ALL = 'netstorm:reset-all';
// 파일명 없이 단일 캐시의 읽기/쓰기만 받는다.
const IPC_COLOR_CACHE = 'netstorm:color-cache';
// 파일 경로나 일반 OS 실행 인수를 받지 않는 조각 목록 전용 통로다.
const IPC_HELP_LIST = 'netstorm:help-list';
// 제한된 구조화 로그만 받고 파일명/경로는 받지 않는다.
const IPC_LOG = 'netstorm:log';
// 등록된 최상위 렌더러에만 정상 종료 정리를 요청한다.
const IPC_CLOSE_READY = 'netstorm:close-ready';
const IPC_REQUEST_CLOSE = 'netstorm:request-close';
// 파일명이나 임의 창 설정을 받지 않는 화면 설정 통로다.
const IPC_DISPLAY = 'netstorm:display';
// 향상된 에셋 묶음의 존재 조회와 검증만 받는다. 경로는 주고받지 않는다.
const IPC_ENHANCED = 'netstorm:enhanced';
// 인트로 영상의 파일 목록과 봤음 표시만 받는다. 영상 바이트는 앱 전용 주소로 읽는다. (2026-12-26 E3035)
const IPC_INTRO = 'netstorm:intro';
// 읽기와 제한된 비동기 모드 변경/상태 알림만 제공한다.
const IPC_SCREEN_MODE = 'netstorm:screen-mode';
// 맵 목록의 갱신/표시 입력만 받는 고정 통로다.
const IPC_EDITOR_CATALOG = 'netstorm:editor-catalog';
// 최초 이관 상태는 동기 조회, 실제4파일 배치는 비동기 invoke로 전달한다.
const IPC_EDITOR_IMPORT = 'netstorm:editor-import';
// 경로 입력/쓰기 없이 고정 저장 상태 reader만 제공한다.
const IPC_SAVED_STATE = 'netstorm:saved-state';
// 복구 세대·관찰·고정 Native/기록 거래만 처리한다.
const IPC_LAN_RECOVERY = 'netstorm:lan-recovery';
// 맵/시나리오와 사용자 작업 폴더만 다루는 동기 파일 통로다.
const IPC_EDITOR_FILES = 'netstorm:editor-files';
// 임의 경로/외부 주소 없이 로컬 서버의 두 포트와 수명만 받는다.
const IPC_LOCAL_ROOT = 'netstorm:local-root';
// Client 목록의 고정 파일 load/save만 허용하며 경로 인수를 받지 않는다.
const IPC_ROOT_SERVERS = 'netstorm:root-servers';
// 기록 owner ID·파일 leaf·현재 프레임/패킷의 고정 schema만 받는다.
const IPC_PACKET_RECORD = 'netstorm:packet-record';
// 임의 경로·인수 없이 마지막 연속 건설 기록만 읽는다.
const IPC_BUILD_REPLAY = 'netstorm:build-replay';
// 보호 요청과 실제 transferable 포트 전달은 서로 다른 고정 통로다.
const IPC_LAN_OPEN = 'netstorm:lan-open';
const IPC_LAN_PORT = 'netstorm:lan-port';
// Player 메뉴의 제한된 로컬 이름 조회다.
const IPC_LOCAL_NAME = 'netstorm:local-name';

// 사용자 루트를 한 번만 확정해 프로필/저장/로그가 같은 위치를 사용한다.
const USER_DATA_ROOT = userDataRoot();
// 기본 경로는 기존 사용자 루트를 재사용하고, 독립 프로필/검사 재정의가 있을 때만 OS 공통 위치를 따로 해석한다.
const ROOT_PRESENCE_DATA_ROOT = process.env.NETSTORM_USER_DATA || process.env.NETSTORM_ROOT_PRESENCE_DATA ? rootPresenceRoot() : USER_DATA_ROOT;
// 정상 시작은 메모리에만 남기고 경고 이상에서 파일을 만드는 공통 로그다.
const errorLog = new ErrorLog({ root: USER_DATA_ROOT, metadata: { platform: process.platform, arch: process.arch, os: os.release(), host: os.hostname(), versions: process.versions, executable: process.execPath, cwd: process.cwd() } });
installCrashLogging({ log: errorLog, exit: (code) => app.exit(code) });
errorLog.note('startup', 'Electron 시작', { userDataRoot: USER_DATA_ROOT, rootPresenceDataRoot: ROOT_PRESENCE_DATA_ROOT, argv: process.argv });
// 정상 종료 중의 의도된 자식 종료와 실행 중 충돌을 구별한다.
let quitting = false;
// 단일 게임 창과 렌더러 정리/Chromium flush/정상 app.quit의 확정 순서를 소유한다.
let mainWindow = null;
// 현재 선택한 표시 크기다. 창 크기와 고정 논리 크기를 같은 IPC 응답으로 바꾼다.
let currentDisplay = { width: INITIAL_WIDTH, height: INITIAL_HEIGHT };
// 현재 게임 문서의 고해상도 판정을 보유하는 IPC 수명이다.
let displayHandler = null;
// 단일 창이 소유하는 전체화면 전환 장치다. 창 반납 때 타이머도 반납한다.
let screenMode = null;
// 첫 유효한 Edit 목록 요청에서만 만들고 앱 수명에 이관 장부/lease를 공유한다.
let editorCatalog = null;
// 첫 유효한 요청에서만 만들고 worker의 실제 종료를 앱 종료보다 먼저 기다린다.
let localRootService = null, rootClosing = null, rootCloseApproved = false;
// 파일명 조회만으로 열지 않으며 창/앱 반납에서 현재 fd를 정리한다.
const savedStateFile = new SavedStateFile(USER_DATA_ROOT);
// 생성만으로 I/O하지 않으며 실제 Client 등록 때 복구 owner를 만든다.
const lanRecoveryService = new LanRecoveryHostService(savedStateFile, { ...builtLanRecoveryValidation(), onFailure: (scope, message) => errorLog.record('error', scope, message) });
// 생성은 파일/폴더를 만들지 않고 최초 명시 open까지 기다린다.
const packetRecordFiles = new ClientPacketRecordFiles(USER_DATA_ROOT);
// 동기 이름 worker도 실제 앱 종료 전에 반납한다.
const lanNames = new LanSyncNameResolver();
// 기록 경로는 Client 사용자 루트와 같고 생성 시 파일에 접근하지 않는다.
const buildReplayFile = new BuildReplayFile(USER_DATA_ROOT, { onWriteError: (error) => errorLog.record('error', 'build-record.write', '건설 기록 쓰기 실패', { error }) });
// 첫 명시 출력까지 파일에 접근하지 않으며 문서 수명의 한 FILE만 소유한다.
const helpListFile = new HelpListFile(USER_DATA_ROOT);
// 생성은 채널/OS를 열지 않는다. 유효한 현재 최상위 문서 요청에서만 실제 포트를 만든다.
const lanPorts = new LanPortController({
    createChannel: () => new MessageChannelMain(),
    deliver: (event, token, port) => event.senderFrame.postMessage(IPC_LAN_PORT, { token }, [port]),
    isTrustedSender: (event) => isTrustedSender(event) && event.sender === mainWindow?.webContents && !quitting && !rootClosing && !rootCloseApproved,
    onError: (error) => errorLog.record('error', 'lan-port.request', 'LAN 문서 포트 요청 실패', { error }),
});
// 클라이언트 실제 TCP를 먼저 반납해 서버의 대기 수신도 깨운 뒤 내부 서버 종료를 기다린다.
async function prepareNetworkQuit() { await lanPorts.dispose(); await lanNames.dispose(); packetRecordFiles.dispose(); await localRootService?.stop(); }
// 문서 교체/창 소멸은 이전 문서의 실제 OS만 반납하며 새 문서의 재연결은 허용한다.
function releaseLanDocument() { packetRecordFiles.dispose(); disposeBuildReplayFile(); disposeHelpListFile(); void Promise.all([lanPorts.release(), lanNames.drain()]).catch((error) => errorLog.record('error', 'lan-port.release', 'LAN 문서 소켓 반납 실패', { error })); }
// 렌더러의 정상 종료 요청을 받아 저장을 마친 뒤 앱을 끝내는 관문이다.
const quitGate = createQuitGate({ isTrustedSender, flush: async () => { await prepareNetworkQuit(); rootCloseApproved = true; await screenMode?.prepareQuit(); session.defaultSession.flushStorageData(); }, quit: () => app.quit(), sendRequest: (contents) => contents.send(IPC_REQUEST_CLOSE), onError: (error) => errorLog.record('error', 'quit', '정상 종료 요청 실패', { error }) });

// 외부 프로그램(기본 브라우저·메일)으로 넘겨도 되는 링크의 프로토콜이다. webpj 의 Tell/도움말 외부 링크 정책과 같다. (2026-12-01 WB04-E1506)
const EXTERNAL_PROTOCOLS = new Set(['http:', 'https:', 'mailto:']);

// 앱 전용 주소 체계를 표준·보안 출처로 등록한다. app 준비 전에 한 번만 불러야 한다(Electron 규칙). (2026-12-01 WB04-E1506)
protocol.registerSchemesAsPrivileged([{ scheme: APP_SCHEME, privileges: { standard: true, secure: true, supportFetchAPI: true, stream: true } }]);

// Electron 자체 프로필(Chromium 캐시·저장소·충돌 덤프 폴더)을 AGENTS 5차의 사용자 데이터 루트 아래로 옮긴다.
// 게임 구동 때 자동으로 생기는 모든 파일이 Saved Games\Netstorm(리눅스·맥은 $HOME/.netstorm) 아래에 있어야 하기 때문이다. app 준비 전에 불러야 한다. (2026-12-01 WB04-E1506)
function applyUserDataPaths() {
    // OS 알려진 폴더와 명시 재정의를 cpppj와 같은 우선순위로 해석한다. 상대 재정의도 절대 경로로 정규화한다.
    const profile = path.join(USER_DATA_ROOT, 'ElectronProfile');
    fs.mkdirSync(profile, { recursive: true });
    app.setPath('userData', profile);
    app.setPath('sessionData', profile);
    app.setPath('crashDumps', path.join(profile, 'Crashpad'));
}

// 앱 전용 주소 요청을 실제 파일로 응답한다. 폴더 밖 경로나 없는 파일은 404 로 끝낸다. (2026-12-01 WB04-E1506)
function registerAppProtocol(roots, enhancedPack) {
    protocol.handle(APP_SCHEME, async (request) => {
        const file = resolveRequestFile(request.url, { ...roots, enhanced: enhancedPack.directory });
        if (file === null) return new Response('Not Found', { status: 404 });
        try { return await net.fetch(pathToFileURL(file).toString()); }
        catch (error) { errorLog.record('error', 'protocol.file', '로컬 자산 응답 실패', { error, context: { url: request.url, file } }); return new Response('Not Found', { status: 404 }); }
    });
}

// 렌더러의 권한 요청을 허용 목록으로 판정한다. (2026-12-01 WB04-E1506)
function registerPermissionPolicy() {
    const policy = require('./permission-policy.js').makePermissionPolicy(() => mainWindow); // 현재 창과 실제 요청 프레임을 매번 확인한다.
    session.defaultSession.setPermissionCheckHandler(policy.check);
    session.defaultSession.setPermissionRequestHandler(policy.request);
    session.defaultSession.on('will-download', makeDownloadHandler({ root: USER_DATA_ROOT, isTrusted: (contents) => Boolean(contents && isAppUrl(contents.getURL())), onError: (error) => errorLog.record('error', 'capture', '캡처 파일 저장 실패', { error }) }));
}

// 허용한 프로토콜의 링크만 OS 기본 프로그램으로 열고 나머지는 기록만 한다. 앱 창 안에서 외부 페이지를 열지 않는다. (2026-12-01 WB04-E1506)
function openExternalIfAllowed(target) {
    let url;
    try { url = new URL(target); } catch { console.warn('[elecpj] 해석할 수 없는 링크를 열지 않습니다:', target); return; }
    if (EXTERNAL_PROTOCOLS.has(url.protocol)) shell.openExternal(url.toString());
    else console.warn('[elecpj] 허용하지 않는 링크 프로토콜이라 열지 않습니다:', url.protocol);
}

// IPC 요청이 앱 전용 주소의 최상위 문서에서 왔는지 확인한다. 모드 iframe 등 다른 프레임의 호출은 거부한다. (2026-12-01 WB04-E1506)
function isTrustedSender(event) {
    const frame = event.senderFrame;
    return Boolean(frame && frame.parent === null && isAppUrl(frame.url));
}

// 문서/앱 반납의 파일 오류도 기존 사용자 로그에 남긴다.
function disposeHelpListFile() {
    try { helpListFile.dispose(); } catch (error) { errorLog.record('error', 'help-list.dispose', '조각 목록 파일 반납 실패', { error }); }
}
// 재생 부착 전 렌더러가 소멸해도 열린 기록 파일을 반납하고 OS 오류는 기존 로그에 남긴다.
function disposeBuildReplayFile() {
    try { buildReplayFile.dispose(); } catch (error) { errorLog.record('error', 'build-replay.dispose', '건설 기록 파일 반납 실패', { error }); }
}
// 자기 목록 owner만 한 번 반납하고 실패 원인도 기존 공통 로그에 남긴다.
function disposeEditorCatalog() {
    const current = editorCatalog; editorCatalog = null;
    try { current?.dispose(); } catch (error) { errorLog.record('error', 'editor-catalog.dispose', '편집 목록 파일 장치 반납 실패', { error }); }
}

// 강제 창 반납도 같은 사용자 파일의 현재 읽기 lease를 남기지 않는다.
function disposeSavedStateFile() {
    try { lanRecoveryService.dispose(); } catch (error) { errorLog.record('error', 'lan-recovery.dispose', '복구 저장 거래 반납 실패', { error }); }
    try { savedStateFile.dispose(); } catch (error) { errorLog.record('error', 'saved-state.dispose', '저장 상태 파일 반납 실패', { error }); }
}

// main만 사용자 홈/불변 템플릿 경로를 정한다. 최초 상태 조회도 파일/worker를 열지 않는다.
function getLocalRootService() {
    return localRootService ??= new LocalRootService({
        userRoot: USER_DATA_ROOT, presenceRoot: ROOT_PRESENCE_DATA_ROOT, moduleDirectory: path.dirname(process.execPath),
        // 존재 IPC의 비동기 OS 실패도 사용자 오류 로그에 남긴다.
        presenceError: (error) => errorLog.record('error', 'local-root.presence', '내장 Root 존재 IPC 실패', { error }),
        setupFile: path.join(contentRoots({ isPackaged: app.isPackaged, resourcesPath: process.resourcesPath, execPath: process.execPath, platform: process.platform, appPath: app.getAppPath() }).data, 'd', 'setup.cfg'),
        serverTemplateDirectory: app.isPackaged ? process.resourcesPath : path.join(REPO_ROOT, 'cpppj', 'assets'),
        // 실제 동기 경고가 복귀한 뒤에만 worker의 같은 진단을 이어 간다.
        warning: (message) => { const options = { type: 'warning', title: message.title, message: message.message, buttons: ['OK'] }; if (mainWindow && !mainWindow.isDestroyed()) dialog.showMessageBoxSync(mainWindow, options); else dialog.showMessageBoxSync(options); },
        // 상태 복사본만 최상위 문서에 알리고 실패의 실제 상세 로그는 사용자 logs에도 남는다.
        notify: (state) => { if (state.phase === 'failed') errorLog.record('error', 'local-root', '로컬 서버 실패', { context: state }); else errorLog.note('local-root.state', '로컬 서버 상태', state); if (mainWindow && !mainWindow.isDestroyed()) mainWindow.webContents.send(IPC_LOCAL_ROOT, state); },
    });
}

// 실행 환경 조회·제한된 문자열 저장·확인된 전체 초기화·게임 종료의 고정 IPC 기능을 등록한다.
function registerIpcHandlers(roots) {
    const store = new OptionsFileStore(path.dirname(app.getPath('userData')));
    const autoPlay = () => !automated({ hasSwitch: name => app.commandLine.hasSwitch(name), argv: process.argv, env: process.env }); // 자동화 실행은 첫 인트로를 틀지 않는다.
    ipcMain.on(IPC_INTRO, makeIntroHandler({ directory: roots.movie, store, autoPlay, isTrustedSender: (event) => isTrustedSender(event) && event.sender === mainWindow?.webContents }));
    const recoveryReset = createRecoveryResetBoundary({ store, service: lanRecoveryService, file: savedStateFile }); // 같은 사용자 저장소와 복구 장치만 연결한다.
    // 개발은 원본을 읽기만 하고 배포는 외장 data/d의 같은 원본 BYTE를 읽는다. 쓰기는 항상 사용자 Saves다.
    const rootListData = app.isPackaged ? path.join(contentRoots({ isPackaged: true, resourcesPath: process.resourcesPath, execPath: process.execPath, platform: process.platform, appPath: app.getAppPath() }).data, 'd') : path.join(legacySourceRoot(REPO_ROOT), 'd');
    let clientRootList = null; // 첫 유효 요청 전에는 사용자/설치 파일을 열지 않는 같은 앱 owner다.
    ipcMain.on(IPC_ROOT_SERVERS, makeClientRootServerListHandler({ getFile: () => clientRootList ??= new ClientRootServerListFile(USER_DATA_ROOT, rootListData), isTrustedSender: (event) => isTrustedSender(event) && event.sender === mainWindow?.webContents && !quitting && !rootClosing && !rootCloseApproved && !store.isReset(), onError: (error) => errorLog.record('error', 'root-servers.request', 'Client 서버 목록 파일 요청 실패', { error }) }));
    ipcMain.on(IPC_PACKET_RECORD, makeClientPacketRecordHandler({ getFiles: () => packetRecordFiles, isTrustedSender: (event) => isTrustedSender(event) && event.sender === mainWindow?.webContents && !quitting && !rootClosing && !rootCloseApproved && !store.isReset(), onError: (error) => errorLog.record('error', 'packet-record.request', 'Client 패킷 기록 요청 실패', { error }) }));
    ipcMain.on(IPC_BUILD_REPLAY, makeBuildReplayHandler({ getFile: () => buildReplayFile, isTrustedSender: (event) => isTrustedSender(event) && event.sender === mainWindow?.webContents && !quitting && !rootClosing && !rootCloseApproved && !store.isReset(), onError: (error) => errorLog.record('error', 'build-replay.request', '건설 기록 파일 요청 실패', { error }) }));
    // 출력/쓰기에는 종료·Reset 뒤 새 권한을 주지 않고 기존 대여의 close만 허용한다.
    const helpTrusted = event => isTrustedSender(event) && event.sender === mainWindow?.webContents;
    const helpError = error => errorLog.record('error', 'help-list.request', '조각 목록 파일 요청 실패', { error });
    ipcMain.on(IPC_HELP_LIST, makeHelpListHandler({ file: helpListFile, isTrustedSender: helpTrusted, canRequest: op => op === 'close' || (!quitting && !rootClosing && !rootCloseApproved && !store.isReset()), onError: helpError }));
    ipcMain.handle(IPC_HELP_LIST, makeHelpListOpenHandler({ file: helpListFile, isTrustedSender: event => helpTrusted(event) && !quitting && !store.isReset(), openPath: file => shell.openPath(file), onError: helpError }));
    ipcMain.handle(IPC_LAN_OPEN, (event, ...values) => lanPorts.open(event, ...values));
    ipcMain.handle(IPC_LOCAL_ROOT, makeLocalRootHandler({ getService: getLocalRootService, findServer: () => findLocalRoot(ROOT_PRESENCE_DATA_ROOT), isTrustedSender: (event) => isTrustedSender(event) && event.sender === mainWindow?.webContents && !quitting && !rootClosing && !rootCloseApproved, onError: (error) => errorLog.record('error', 'local-root.request', '로컬 서버 요청 실패', { error }) }));
    currentDisplay = store.getDisplay(true); // 큰 저장 크기는 렌더러가 장치 준비 뒤 다시 확인하고 미지원이면 복구한다.
    // 두 IPC가 같은 lazy owner를 빌려 별도 장부/lease를 열지 않는다.
    const getEditorCatalog = () => editorCatalog ??= new EditorCatalogDevice(editorCatalogRoots({ isPackaged: app.isPackaged, resourcesPath: process.resourcesPath, repositoryRoot: REPO_ROOT, userRoot: USER_DATA_ROOT }));
    ipcMain.on(IPC_EDITOR_FILES, makeEditorFilesHandler({ getCatalog: getEditorCatalog, isTrustedSender: (event) => isTrustedSender(event) && event.sender === mainWindow?.webContents, onError: (error) => errorLog.record('error', 'editor-files.request', '편집 파일 요청 실패', { error }) }));
    ipcMain.on(IPC_SAVED_STATE, makeSavedStateFileHandler({ file: savedStateFile, isTrustedSender: (event) => isTrustedSender(event) && event.sender === mainWindow?.webContents, canRequest: op => recoveryReset.allowsNative(op), onError: (error) => errorLog.record('error', 'saved-state.request', '저장 상태 파일 요청 실패', { error }) }));
    ipcMain.on(IPC_LAN_RECOVERY, makeLanRecoveryHandler({ service: lanRecoveryService, isTrustedSender: event => isTrustedSender(event) && event.sender === mainWindow?.webContents, canRequest: op => op === 'dispose' || (!quitting && !rootClosing && !rootCloseApproved && recoveryReset.allowsRecovery(op)), onError: error => errorLog.record('error', 'lan-recovery.request', '복구 파일 요청 실패', { error }) }));
    screenMode = createScreenModeController({ store, getWindow: () => mainWindow, changed: (state) => { if (mainWindow && !mainWindow.isDestroyed()) mainWindow.webContents.send(IPC_SCREEN_MODE, state); }, onError: (error) => errorLog.record('error', 'screen-mode.rollback', '화면 모드 자동 복구 실패', { error }) });
    ipcMain.on(IPC_EDITOR_CATALOG, makeEditorCatalogHandler({ getCatalog: getEditorCatalog, isTrustedSender: (event) => isTrustedSender(event) && event.sender === mainWindow?.webContents, onError: (error) => errorLog.record('error', 'editor-catalog.request', '편집 맵 목록 요청 실패', { error }) }));
    // 두 통로의 출처/오류 정책을 같게 유지하며 상태 요청에 임의 인수를 받지 않는다.
    const importHooks = { getCatalog: getEditorCatalog, isTrustedSender: (event) => isTrustedSender(event) && event.sender === mainWindow?.webContents, onError: (error) => errorLog.record('error', 'editor-import.request', '편집 이관 요청 실패', { error }) };
    ipcMain.on(IPC_EDITOR_IMPORT, makeEditorImportStatusHandler(importHooks));
    ipcMain.handle(IPC_EDITOR_IMPORT, makeEditorImportHandler(importHooks));
    ipcMain.on(IPC_SCREEN_MODE, (event, ...args) => { event.returnValue = isTrustedSender(event) && args.length === 0 ? { ok: true, value: screenMode.read() } : { ok: false, error: '허용하지 않은 화면 모드 조회입니다.' }; });
    ipcMain.handle(IPC_SCREEN_MODE, async (event, ...args) => {
        try { if (!isTrustedSender(event) || args.length !== 1) throw new Error('허용하지 않은 화면 모드 호출입니다.'); return { ok: true, value: await screenMode.request(args[0]) }; }
        catch (error) { errorLog.record('error', 'screen-mode', '화면 모드 변경 실패', { error }); return { ok: false, error: error.message }; }
    });
    displayHandler = makeDisplayHandler({ store, current: currentDisplay, getWindow: () => mainWindow, isTrustedSender: (event) => isTrustedSender(event) && event.sender === mainWindow?.webContents, onError: (error) => errorLog.record('error', 'display', '해상도 설정 실패', { error }) });
    ipcMain.on(IPC_DISPLAY, displayHandler);
    ipcMain.on(IPC_STORAGE, makeStorageRequestHandler({ store, isTrustedSender, onError: (error) => errorLog.record('error', 'storage', '파일 저장 요청 실패', { error }) }));
    ipcMain.on(IPC_LOCAL_NAME, makeLocalNameHandler({ resolve: name => lanNames.resolve(name), isTrustedSender: event => isTrustedSender(event) && event.sender === mainWindow?.webContents && !quitting && !rootClosing && !rootCloseApproved }));
    ipcMain.on(IPC_RESET_ALL, makeResetRequestHandler({ store: recoveryReset, isTrustedSender, onError: (error) => errorLog.record('error', 'reset', '전체 초기화 실패', { error }) }));
    ipcMain.on(IPC_COLOR_CACHE, makeColorCacheHandler({ cache: new ColorCacheFile(path.dirname(app.getPath('userData'))), isTrustedSender, onError: (error) => errorLog.record('error', 'color-cache', '색표 파일 요청 실패', { error }) }));
    ipcMain.handle(IPC_LOG, makeLogRequestHandler({ log: errorLog, isTrustedSender }));
    ipcMain.handle(IPC_HOST_INFO, (event) => {
        if (!isTrustedSender(event)) throw new Error('허용하지 않은 호출자입니다.');
        return { kind: 'electron', platform: process.platform, arch: process.arch, electron: process.versions.electron, chrome: process.versions.chrome, userDataRoot: path.dirname(app.getPath('userData')), mcpEnabled: process.argv.includes('--netstorm-mcp') };
    });
    ipcMain.handle(IPC_CLOSE_READY, (event, ...args) => quitGate.ready(event, ...args));
    ipcMain.handle(IPC_QUIT, (event, ...args) => quitGate.commit(event, ...args));
}

// 게임 창을 만든다. 렌더러에는 Node.js 를 주지 않고 preload 의 작은 API 만 공개한다. (2026-12-01 WB04-E1506)
async function createMainWindow() {
    const window = new BrowserWindow({
        width: currentDisplay.width,
        height: currentDisplay.height,
        useContentSize: true,
        backgroundColor: '#000000',
        title: 'NetStorm',
        // Windows는 원본16/32픽셀 ICO를 그대로 쓰고 다른 플랫폼은 같은32픽셀 원본을 추출한 PNG를 쓴다.
        icon: path.join(__dirname, '..', 'app', process.platform === 'win32' ? 'favicon.ico' : 'icon.png'),
        show: false,
        autoHideMenuBar: true,
        webPreferences: {
            preload: path.join(__dirname, '..', 'preload', 'preload.js'),
            contextIsolation: true,
            nodeIntegration: false,
            nodeIntegrationInWorker: false,
            nodeIntegrationInSubFrames: false,
            sandbox: true,
            webviewTag: false,
            spellcheck: false,
        },
    });
    mainWindow = window;
    // cpppj WM_CLOSE처럼 별도 게임 확인 없이 정리한다. 부팅 전에는 일반 창 닫기 경로를 허용한다.
    window.on('close', (event) => { if (quitGate.request(window.webContents)) event.preventDefault(); });
    window.on('closed', () => { displayHandler?.clearUpscaleModes(); releaseLanDocument(); screenMode.dispose(); disposeEditorCatalog(); disposeSavedStateFile(); if (mainWindow === window) mainWindow = null; });
    // 부팅 전 콘솔·렌더러 프로세스 종료도 JS 전역 핸들러에 의존하지 않고 기록한다.
    window.webContents.on('console-message', makeConsoleLogHandler(errorLog));
    window.webContents.on('render-process-gone', (event, details) => {
        const fatal = details.reason !== 'clean-exit' && !(quitting && details.reason === 'killed');
        errorLog.record(fatal ? 'fatal' : 'info', 'renderer.gone', 'renderer 프로세스 종료', { context: details });
        if (fatal) { quitting = true; void prepareNetworkQuit().catch((error) => errorLog.record('error', 'lan-port.crash', '충돌 뒤 실제 네트워크 반납 실패', { error })).finally(() => app.exit(1)); } // 실제 네트워크를 반납하고 복구할 수 없는 빈 창을 종료한다.
    });
    window.webContents.on('did-start-navigation', (event, url, isInPlace, isMainFrame) => { if (isMainFrame && !isInPlace) { displayHandler?.clearUpscaleModes(); releaseLanDocument(); } });
    window.webContents.on('did-finish-load', () => errorLog.note('navigation', '앱 문서 준비', { url: window.webContents.getURL() }));
    // 첫 표시와 콘텐츠 크기 복원을 결합하며 Linux Wayland의 숨겨진 첫 그리기 대기를 풀어 준다.
    require('./startup-display.js').installStartupDisplay(window, currentDisplay, error => errorLog.record('error', 'display.startup', '시작 콘텐츠 크기 복원 실패', { error }));
    window.webContents.setWindowOpenHandler(({ url }) => { openExternalIfAllowed(url); return { action: 'deny' }; });
    window.webContents.on('will-navigate', (event, url) => {
        if (isAppUrl(url)) return;
        event.preventDefault();
        openExternalIfAllowed(url);
    });
    // 저장된 전체화면을 실제 장치에서 복원한 뒤 문서를 적재한다. 실패하면 창 모드로 기동하고 원인을 기록한다.
    try { await screenMode.restore(); }
    catch (error) { errorLog.record('error', 'screen-mode.startup', '시작 화면 모드 복원 실패', { error }); await screenMode.request({ op: 'apply', flags: 10 }); }
    window.loadURL(START_URL);
    return window;
}

applyUserDataPaths();
Menu.setApplicationMenu(null);

app.whenReady().then(async () => {
    const roots = contentRoots({ isPackaged: app.isPackaged, resourcesPath: process.resourcesPath, execPath: process.execPath, platform: process.platform, appPath: app.getAppPath() });
    const enhancedPack = new EnhancedPack({ directory: roots.enhanced, data: roots.data, record: (reason) => errorLog.record('warning', 'enhanced-assets', '향상된 에셋을 쓸 수 없어 원본 그림을 사용', { context: { reason } }) });
    registerAppProtocol(roots, enhancedPack);
    const enhancedHandlers = makeEnhancedHandlers({ pack: enhancedPack, isTrustedSender: (event) => isTrustedSender(event) && event.sender === mainWindow?.webContents });
    ipcMain.on(IPC_ENHANCED, enhancedHandlers.available); ipcMain.handle(IPC_ENHANCED, enhancedHandlers.load);
    // 게임은 맞춤법 검사를 쓰지 않는다. 창의 spellcheck:false나 검사 끄기만으로는 Chromium이 첫 실행에 사전을 외부 서버에서 내려받으므로 언어 목록을 비워 요청 자체를 없앤다. (2026-12-28 WB E3044)
    session.defaultSession.setSpellCheckerLanguages([]); session.defaultSession.setSpellCheckerEnabled(false);
    registerPermissionPolicy();
    registerIpcHandlers(roots);
    await createMainWindow();
});

// 게임은 창 하나로 동작하므로 창이 모두 닫히면 맥을 포함한 모든 OS 에서 종료한다. (2026-12-01 WB04-E1506)
app.on('window-all-closed', () => app.quit());
app.on('will-quit', disposeEditorCatalog);
app.on('will-quit', disposeSavedStateFile);
app.on('will-quit', disposeBuildReplayFile);
app.on('will-quit', disposeHelpListFile);
// 렌더러 소멸/비정상 종료 경로도 현재 기록 descriptor를 남기지 않는다.
app.on('will-quit', () => packetRecordFiles.dispose());
// GPU/유틸리티 자식 종료와 정상 종료 직전 활동도 같은 프로세스 로그에 남긴다.
app.on('child-process-gone', (event, details) => errorLog.record(details.reason === 'clean-exit' || (quitting && details.reason === 'killed') ? 'info' : 'error', 'child.gone', 'Electron 자식 프로세스 종료', { context: details }));
app.on('before-quit', (event) => {
    // macOS Cmd-Q 등 app.quit의 최초 요청도 같은 렌더러 정리를 기다린다. 확정된 두 번째 요청은 바로 진행한다.
    if (quitGate.request(mainWindow?.webContents)) { event.preventDefault(); return; }
    // 렌더러 준비 전/소멸 후 닫힘도 실제 서버 OS 반납을 기다린다. 경로/설정 정리 실패는 기록하고 닫기를 마친다.
    if (!rootCloseApproved) {
        event.preventDefault();
        rootClosing ??= prepareNetworkQuit().catch((error) => errorLog.record('error', 'network.quit', '실제 네트워크 종료 정리 실패', { error })).then(() => { rootCloseApproved = true; app.quit(); }).finally(() => { rootClosing = null; });
        return;
    }
    quitting = true; errorLog.note('shutdown', '게임 종료 요청');
});
