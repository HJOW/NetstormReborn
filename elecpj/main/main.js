// elecpj(Electron 판) 메인 프로세스 진입점이다. 창 하나를 만들고 webpj 와 같은 게임 화면을 앱 전용 주소(netstorm-app://game/)로 띄운다.
// 사용: elecpj 폴더에서 `npm start`(= electron .). 렌더러 번들은 먼저 `npm run build` 로 app/dist 에 만들어 둔다.
// 보안 원칙(AGENTS elecpj): 렌더러와 모드 실행 환경에는 Node.js API 를 노출하지 않는다(contextIsolation·sandbox·nodeIntegration 꺼짐).
//   렌더러가 쓰는 호스트 기능은 preload 가 공개하는 window.netstormHost 의 작은 API 뿐이며, 그 처리는 이 파일의 IPC 처리기가 맡는다.
//   Electron 의 자동 업데이트·충돌 보고 업로드 모듈은 쓰지 않는다(외부 접속 금지).
// 아직 연결하지 않은 것: 로그 파일(EL-4), 해상도·전체화면·종료 메뉴(EL-5), LAN 서버·TCP(EL-9) — LEFT_JOBS.webpj.md 의 elecpj 절을 따른다.
// (2026-12-01 WB04-E1506: elecpj 구조 신설 때 추가)
'use strict';

const path = require('node:path');
const fs = require('node:fs');
const { pathToFileURL } = require('node:url');
const { app, BrowserWindow, Menu, ipcMain, net, protocol, session, shell } = require('electron');
const { APP_SCHEME, APP_HOST, contentRoots, resolveRequestFile, isAppUrl, userDataRoot } = require('./app-paths.js');
// 설정/진행은 native cfg, 모드는 제한된 JSON으로 저장하는 호환 어댑터다.
const { OptionsFileStore } = require('./options-file-store.js');
// 렌더러의 파일 저장은 사용자 루트의 Captures 아래로만 받는다.
const { makeDownloadHandler } = require('./download-policy.js');
const { makeStorageRequestHandler } = require('./storage-ipc.js');
// 사용자 확인 뒤 고정 저장 항목만 초기화하는 동기 IPC 처리기다.
const { makeResetRequestHandler } = require('./reset-ipc.js');
// 사용자 Cache의 단일 색표 파일만 제공하는 고정 바이너리 IPC다.
const { ColorCacheFile, makeColorCacheHandler } = require('./color-cache.js');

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

// 외부 프로그램(기본 브라우저·메일)으로 넘겨도 되는 링크의 프로토콜이다. webpj 의 Tell/도움말 외부 링크 정책과 같다. (2026-12-01 WB04-E1506)
const EXTERNAL_PROTOCOLS = new Set(['http:', 'https:', 'mailto:']);

// 렌더러가 요청할 때 허용하는 권한 이름이다. 전체화면·포인터 잠금·채팅 복사/붙여넣기만 허용하고 나머지(카메라·위치 등)는 거부한다.
// 실제 필요 목록은 EL-1 실행 검증에서 확정한다. (2026-12-01 WB04-E1506)
const ALLOWED_PERMISSIONS = new Set(['fullscreen', 'pointerLock', 'clipboard-read', 'clipboard-sanitized-write']);

// 앱 전용 주소 체계를 표준·보안 출처로 등록한다. app 준비 전에 한 번만 불러야 한다(Electron 규칙). (2026-12-01 WB04-E1506)
protocol.registerSchemesAsPrivileged([{ scheme: APP_SCHEME, privileges: { standard: true, secure: true, supportFetchAPI: true, stream: true } }]);

// Electron 자체 프로필(Chromium 캐시·저장소·충돌 덤프 폴더)을 AGENTS 5차의 사용자 데이터 루트 아래로 옮긴다.
// 게임 구동 때 자동으로 생기는 모든 파일이 Saved Games\Netstorm(리눅스·맥은 $HOME/.netstorm) 아래에 있어야 하기 때문이다. app 준비 전에 불러야 한다. (2026-12-01 WB04-E1506)
function applyUserDataPaths() {
    // OS 알려진 폴더와 명시 재정의를 cpppj와 같은 우선순위로 해석한다. 상대 재정의도 절대 경로로 정규화한다.
    const profile = path.join(userDataRoot(), 'ElectronProfile');
    fs.mkdirSync(profile, { recursive: true });
    app.setPath('userData', profile);
    app.setPath('sessionData', profile);
    app.setPath('crashDumps', path.join(profile, 'Crashpad'));
}

// 앱 전용 주소 요청을 실제 파일로 응답한다. 폴더 밖 경로나 없는 파일은 404 로 끝낸다. (2026-12-01 WB04-E1506)
function registerAppProtocol(roots) {
    protocol.handle(APP_SCHEME, async (request) => {
        const file = resolveRequestFile(request.url, roots);
        if (file === null) return new Response('Not Found', { status: 404 });
        try { return await net.fetch(pathToFileURL(file).toString()); }
        catch { return new Response('Not Found', { status: 404 }); }
    });
}

// 렌더러의 권한 요청을 허용 목록으로 판정한다. (2026-12-01 WB04-E1506)
function registerPermissionPolicy() {
    session.defaultSession.setPermissionRequestHandler((contents, permission, callback) => callback(ALLOWED_PERMISSIONS.has(permission)));
    session.defaultSession.on('will-download', makeDownloadHandler({ root: path.dirname(app.getPath('userData')), isTrusted: (contents) => Boolean(contents && isAppUrl(contents.getURL())), onError: (error) => console.error('[elecpj] 캡처 파일 저장 실패:', error) }));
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

// 실행 환경 조회·제한된 문자열 저장·확인된 전체 초기화·게임 종료의 고정 IPC 기능을 등록한다.
function registerIpcHandlers() {
    const store = new OptionsFileStore(path.dirname(app.getPath('userData')));
    ipcMain.on(IPC_STORAGE, makeStorageRequestHandler({ store, isTrustedSender }));
    ipcMain.on(IPC_RESET_ALL, makeResetRequestHandler({ store, isTrustedSender }));
    ipcMain.on(IPC_COLOR_CACHE, makeColorCacheHandler({ cache: new ColorCacheFile(path.dirname(app.getPath('userData'))), isTrustedSender }));
    ipcMain.handle(IPC_HOST_INFO, (event) => {
        if (!isTrustedSender(event)) throw new Error('허용하지 않은 호출자입니다.');
        return { kind: 'electron', platform: process.platform, arch: process.arch, electron: process.versions.electron, chrome: process.versions.chrome, userDataRoot: path.dirname(app.getPath('userData')) };
    });
    ipcMain.handle(IPC_QUIT, (event) => {
        if (!isTrustedSender(event)) throw new Error('허용하지 않은 호출자입니다.');
        // 호출 응답을 먼저 보낸 뒤 종료해 성공한 초기화가 IPC 응답 유실 오류로 보이지 않게 한다.
        setImmediate(() => app.quit());
    });
}

// 게임 창을 만든다. 렌더러에는 Node.js 를 주지 않고 preload 의 작은 API 만 공개한다. (2026-12-01 WB04-E1506)
function createMainWindow() {
    const window = new BrowserWindow({
        width: INITIAL_WIDTH,
        height: INITIAL_HEIGHT,
        useContentSize: true,
        backgroundColor: '#000000',
        title: 'NetStorm',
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
    window.once('ready-to-show', () => window.show());
    window.webContents.setWindowOpenHandler(({ url }) => { openExternalIfAllowed(url); return { action: 'deny' }; });
    window.webContents.on('will-navigate', (event, url) => {
        if (isAppUrl(url)) return;
        event.preventDefault();
        openExternalIfAllowed(url);
    });
    window.loadURL(START_URL);
    return window;
}

applyUserDataPaths();
Menu.setApplicationMenu(null);

app.whenReady().then(() => {
    registerAppProtocol(contentRoots({ isPackaged: app.isPackaged, resourcesPath: process.resourcesPath, execPath: process.execPath, platform: process.platform, appPath: app.getAppPath() }));
    registerPermissionPolicy();
    registerIpcHandlers();
    createMainWindow();
});

// 게임은 창 하나로 동작하므로 창이 모두 닫히면 맥을 포함한 모든 OS 에서 종료한다. (2026-12-01 WB04-E1506)
app.on('window-all-closed', () => app.quit());
