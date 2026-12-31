/* global window */
// elecpj 렌더러에 호스트 기능을 공개하는 preload 스크립트다. sandbox 안에서 실행되므로 electron 의 contextBridge·ipcRenderer 만 쓴다.
// 사용: 렌더러 코드는 이 파일을 직접 부르지 않고 src/platform/host-bridge.js 의 electronHost() 로 window.netstormHost 를 얻는다.
// 공개 범위는 아래 객체의 함수뿐이며 Node.js API·ipcRenderer 자체는 렌더러에 넘기지 않는다. 모드 iframe 에는 preload 가 실행되지 않는다.
// (2026-12-01 WB04-E1506: elecpj 구조 신설 때 추가)
'use strict';

// 렌더러에 안전한 API를 공개하고 메인과 통신하는 Electron 객체이다.
const { contextBridge, ipcRenderer } = require('electron');

// main/main.js 의 같은 이름 상수와 짝을 이루는 IPC 통로 이름이다. sandbox preload 는 다른 로컬 파일을 require 할 수 없어 값을 따로 적고 검사로 대조한다. (2026-12-01 WB04-E1506)
const IPC_HOST_INFO = 'netstorm:host-info';
// 현재 PC와 localhost 이름만 조회하는 동기 통로다.
const IPC_LOCAL_NAME = 'netstorm:local-name';
const IPC_QUIT = 'netstorm:quit';
// 메인 프로세스가 허용한 세 게임 키에 대한 동기 문자열 저장 통로다.
const IPC_STORAGE = 'netstorm:storage';
// 경로/인수를 받지 않는 확인된 전체 초기화 통로다.
const IPC_RESET_ALL = 'netstorm:reset-all';
// 단일 !color.dat만 다루므로 임의 경로나 파일명 인수는 없다.
const IPC_COLOR_CACHE = 'netstorm:color-cache';
// 개발자 목록의 고정 파일 대여/열기만 처리한다.
const IPC_HELP_LIST = 'netstorm:help-list';
// 로그 레코드만 주고받으며 메인의 로그 파일 위치는 공개하지 않는다.
const IPC_LOG = 'netstorm:log';
// 정리 요청은 메인에서만 오며 준비 등록도 고정 불리언 하나만 전송한다.
const IPC_CLOSE_READY = 'netstorm:close-ready';
const IPC_REQUEST_CLOSE = 'netstorm:request-close';
// 현재 크기 조회와 즉시 해상도 적용만 허용한다.
const IPC_DISPLAY = 'netstorm:display';
// 향상된 에셋 묶음의 존재 조회와 검증 통로다. 경로는 주고받지 않는다.
const IPC_ENHANCED = 'netstorm:enhanced';
// 인트로 영상의 파일 목록과 봤음 표시만 받는다. (2026-12-26 E3035)
const IPC_INTRO = 'netstorm:intro';
// 전체화면만 제어하는 고정 통로다. 창이나 임의 IPC는 노출하지 않는다.
const IPC_SCREEN_MODE = 'netstorm:screen-mode';
// 파일 경로 없이 맵 목록 표시 값만 전송한다.
const IPC_EDITOR_CATALOG = 'netstorm:editor-catalog';
// 파일 경로를 받지 않는 이관 상태/고정 배치 통로다.
const IPC_EDITOR_IMPORT = 'netstorm:editor-import';
// 사용자 고정 저장 상태 파일의 순차 reader/writer만 제어한다.
const IPC_SAVED_STATE = 'netstorm:saved-state';
// 경로/Node 권한 대신 복구 대여 ID와 제한된 값만 주고받는 통로다.
const IPC_LAN_RECOVERY = 'netstorm:lan-recovery';
// 사용자 CustomMaps의 제한된 파일 연산 통로다.
const IPC_EDITOR_FILES = 'netstorm:editor-files';
// 네 고정 수명 연산·인수 없는 존재 조회·두 포트만 주고받으며 임의 IPC 채널을 노출하지 않는다.
const IPC_LOCAL_ROOT = 'netstorm:local-root';
// 단일 Client 서버 목록의 인수 없는 읽기/행 배열 저장 통로다.
const IPC_ROOT_SERVERS = 'netstorm:root-servers';
// 사용자 Diagnostics 기록의 세대/고정 연산만 전달한다.
const IPC_PACKET_RECORD = 'netstorm:packet-record';
// 경로를 받지 않고 고정 건설 기록만 읽는 통로다.
const IPC_BUILD_REPLAY = 'netstorm:build-replay';
// Node 객체 대신 현재 문서의 실제 transferable MessagePort만 전달한다.
const IPC_LAN_OPEN = 'netstorm:lan-open';
const IPC_LAN_PORT = 'netstorm:lan-port';
// 한 구독의 늦은 반납이 다른 정상 종료 구독의 준비 상태를 지우지 않게 한다.
let closeSubscriptions = 0;

// 실제 디스크 게시 결과를 확인한 뒤 반환한다. 임의 채널/파일 경로를 렌더러에 제공하지 않는다.
function storageRequest(op, key, value) {
    const request = op === 'setItem' ? { op, key, value } : { op, key };
    const result = ipcRenderer.sendSync(IPC_STORAGE, request);
    if (!result || result.ok !== true) throw new Error(result?.error || '파일 저장 응답을 받지 못했습니다.');
    return result.value;
}

// 바이트 복사본과 연산 이름만 전송한다. 오류의 이름/메시지를 이용해 가짜 캐시 miss를 만들지 않는다.
function colorCacheRequest(op, bytes) {
    const result = ipcRenderer.sendSync(IPC_COLOR_CACHE, op === 'append' ? { op, bytes } : { op });
    if (!result || result.ok !== true) throw new Error(result?.error || '색표 캐시 응답을 받지 못했습니다.');
    return result.value;
}

// 임의 경로/IPC 채널 없이 FILE 대여와 실제 바이트만 전송한다.
function helpListRequest(request) {
    const result = ipcRenderer.sendSync(IPC_HELP_LIST, request);
    if (!result?.ok) throw new Error(result?.error || '조각 목록 파일 응답 실패');
    return result.value;
}

// 표시 설정은 정해진 해상도 쌍과 확대 불리언만 전송하며 Node/창 객체/임의 IPC를 전달하지 않는다.
function displayRequest(request) {
    const result = ipcRenderer.sendSync(IPC_DISPLAY, request);
    if (!result || result.ok !== true) throw new Error(result?.error || '화면 설정 응답을 받지 못했습니다.');
    return result.value;
}

// 인트로 요청은 고정 연산 이름만 전송한다. 영상 바이트는 앱 전용 주소로 읽는다. (2026-12-26 E3035)
function introRequest(op) { const result = ipcRenderer.sendSync(IPC_INTRO, { op }); if (!result?.ok) throw new Error(result?.error || '인트로 정보 응답 실패'); return result.value; }

// Node/경로 인수 없이 고정 파일과 현재 대여 토큰만 전송한다.
function savedStateRequest(request) { const result = ipcRenderer.sendSync(IPC_SAVED_STATE, request); if (!result?.ok) throw new Error(result?.error || '저장 상태 파일 응답 실패'); return result.value; }
// OS 오류 코드는 진단용 문자열만 보존하며 Node/IPC 객체는 넘기지 않는다.
function editorFileRequest(request) { const result = ipcRenderer.sendSync(IPC_EDITOR_FILES, request); if (!result?.ok) { const error = new Error(result?.error || '편집 파일 응답 실패'); if (typeof result?.code === 'string') error.code = result.code; throw error; } return result.value; }
// 제한된 응답에서 값만 꺼내고 이관 실패를 빈 목록으로 바꾸지 않는다.
function importValue(result) { if (!result?.ok) throw new Error(result?.error || '편집 이관 응답 실패'); return result.value; }

// 실제 main 응답만 꺼내고 실패를 준비 완료로 바꾸지 않는다.
async function localRootRequest(request) { const result = await ipcRenderer.invoke(IPC_LOCAL_ROOT, request); if (!result?.ok) throw new Error(result?.error || '로컬 서버 응답 실패'); return result.value; }
// 실제 동기 파일 완료값만 반환하고 임의 파일명/Node 객체는 공개하지 않는다.
function rootServerListRequest(request) { const result=ipcRenderer.sendSync(IPC_ROOT_SERVERS,request);if(!result?.ok)throw new Error(result?.error||'Client 서버 목록 응답 실패');return result.value; }
// 실제 파일 완료/실패만 복귀하며 descriptor/경로를 공개하지 않는다.
function packetRecordRequest(request) { const result=ipcRenderer.sendSync(IPC_PACKET_RECORD,request);if(!result?.ok)throw new Error(result?.error||'Client 패킷 기록 응답 실패');return result.value; }
// 고정 기록 요청의 실제 결과를 동기로 반환하고 오류를 전달한다.
function buildReplayRequest(request) { const result = request === undefined ? ipcRenderer.sendSync(IPC_BUILD_REPLAY) : ipcRenderer.sendSync(IPC_BUILD_REPLAY, request); if (!result?.ok) throw new Error(result?.error || '건설 기록 파일 응답 실패'); return result.value; }

// 요청한 UUID의 실제 포트만 같은 최상위 window로 넘기며 Electron 사건/IPC 권한은 공개하지 않는다.
const lanPortPending = new Map(); let lanPortListener = false;
// 포트 복제/전달과 main 승인 둘 다 끝난 경우에만 요청 준비 완료를 반환한다.
async function openLanPort(token) {
    if (typeof token !== 'string' || !/^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/iu.test(token) || lanPortPending.has(token) || lanPortPending.size >= 64) throw new TypeError('LAN 포트는 고유 UUID/진행64 요청 범위만 허용합니다.');
    if (!lanPortListener) {
        lanPortListener = true;
        ipcRenderer.on(IPC_LAN_PORT, (event, message) => {
            const slot = lanPortPending.get(message?.token), ports = event.ports ?? [];
            if (!slot || ports.length !== 1) { for (const port of ports) port.close(); if (slot) { lanPortPending.delete(message.token); slot.reject(new Error('LAN 실제 포트 전달 형식 오류')); } return; } // 잘못된/과거 포트는 그대로 반납한다.
            lanPortPending.delete(message.token);
            try { window.postMessage({ type: IPC_LAN_PORT, token: message.token }, window.location.origin, ports); slot.resolve(); }
            catch (error) { for (const port of ports) port.close(); slot.reject(error); } // 전달 실패를 승인 성공으로 바꾸지 않는다.
        });
    }
    let slot;
    const delivered = new Promise((resolve, reject) => { slot = { resolve, reject }; lanPortPending.set(token, slot); });
    try {
        const approved = ipcRenderer.invoke(IPC_LAN_OPEN, { token }).then((value) => { if (!value?.ok) throw new Error(value?.error || 'LAN 포트 승인 응답 실패'); });
        await Promise.all([delivered, approved]); return true;
    } catch (error) { lanPortPending.delete(token); slot.reject(error); throw error; }
}

// 렌더러에 공개하는 제한된 환경/저장/초기화/종료 API다. 임의 파일·채널·Node 객체를 넘기지 않는다.
const netstormHost = Object.freeze({
    kind: 'electron',
    // 원문 BYTE 행만 주고받으며 읽기 순서와 사용자 파일 위치는 main이 결정한다.
    rootServers: Object.freeze({load:()=>rootServerListRequest({op:'load'}),save:(rows)=>rootServerListRequest({op:'save',rows})}),
    // ID는 Client 세대이며 Node 권한/임의 IPC를 뜻하지 않는다.
    packetRecord: Object.freeze({open:(id,name)=>packetRecordRequest({op:'open',id,name}),write:(id,record)=>packetRecordRequest({op:'write',id,record}),close:(id)=>packetRecordRequest({op:'close',id})}),
    // 임의 경로 없이 마지막 기록 읽기와 번호별 쓰기 대여만 제공한다.
    buildReplay: Object.freeze({ loadLatest: () => buildReplayRequest(), openLatest: () => buildReplayRequest({ op: 'openLatest' }), release: token => buildReplayRequest({ op: 'release', token }), startRecord: () => buildReplayRequest({ op: 'startRecord' }), appendRecord: (token, bytes) => buildReplayRequest({ op: 'appendRecord', token, bytes }), stopRecord: token => buildReplayRequest({ op: 'stopRecord', token }) }),
    // 실제 포트는 같은 window의 netstorm:lan-port 메시지로 받는다. 임의 IPC/소켓/코드를 전달하지 않는다.
    lan: Object.freeze({ open: (token) => openLanPort(token) }),
    // 서버 설정 경로/worker/Node API 대신 현재 상태·실제 존재 불리언·두 유효 포트만 전달한다.
    localRoot: Object.freeze({ exists: () => localRootRequest({ op: 'exists' }), status: () => localRootRequest({ op: 'status' }), start: (port, broadcastPort) => localRootRequest({ op: 'start', port, broadcastPort }), reset: () => localRootRequest({ op: 'reset' }), stop: () => localRootRequest({ op: 'stop' }), onChanged: (callback) => { if (typeof callback !== 'function') throw new TypeError('로컬 서버 상태 콜백이 필요합니다.'); const listener = (event, state) => callback(state); ipcRenderer.on(IPC_LOCAL_ROOT, listener); return () => ipcRenderer.removeListener(IPC_LOCAL_ROOT, listener); } }),
    // 고정 통로/연산만 공개한다. 메인이 확장자·범위·크기와 동일 workspace의 보호 경계를 재검사한다.
    editorFiles: Object.freeze({ root: () => editorFileRequest({ op: 'root' }), resolve: (path) => editorFileRequest({ op: 'resolve', path }), prepare: (path) => editorFileRequest({ op: 'prepare', path }), read: (path) => editorFileRequest({ op: 'read', path }), tryRead: (path) => editorFileRequest({ op: 'tryRead', path }), catalogRead: (path) => editorFileRequest({ op: 'catalogRead', path }), peek: (path) => editorFileRequest({ op: 'peek', path }), exists: (path) => editorFileRequest({ op: 'exists', path }), existsReadable: (path) => editorFileRequest({ op: 'existsReadable', path }), readOnly: (path) => editorFileRequest({ op: 'readOnly', path }), ensureDirectory: (path) => editorFileRequest({ op: 'ensureDirectory', path }), permissions: (path, mode) => editorFileRequest({ op: 'permissions', path, mode }), writeTemplate: (path, bytes) => editorFileRequest({ op: 'writeTemplate', path, bytes }), writeAtomic: (path, bytes) => editorFileRequest({ op: 'writeAtomic', path, bytes }), prepareBytes: (path, bytes) => editorFileRequest({ op: 'prepareBytes', path, bytes }), remove: (path) => editorFileRequest({ op: 'remove', path }), deleted: (path) => editorFileRequest({ op: 'deleted', path }) }),
    // 한 파일의 순차 부분 읽기/삭제만 가능하며 임의 경로·쓰기·OS fd는 노출하지 않는다.
    savedState: Object.freeze({
        // 경로는 메인이 정한 고정 파일만 반환하며 입력 경로를 받지 않는다.
        path: () => savedStateRequest({ op: 'path' }),
        // 조회 자체는 사용자 파일/폴더를 만들지 않는다.
        exists: () => savedStateRequest({ op: 'exists' }),
        // 같은 고정 파일만 삭제하고 Native0/-1을 돌려준다.
        remove: () => savedStateRequest({ op: 'remove' }),
        // 원문 reader의 현재 토큰만 요청한다.
        open: () => savedStateRequest({ op: 'open' }),
        // 원문 writer의 w+b를 선택하며 파일명·모드·Node 핸들을 받지 않는다.
        openWrite: () => savedStateRequest({ op: 'openWrite' }),
        // 현재 읽기 토큰에서 요청한 작은 폭만 복사한다.
        read: (token, length) => savedStateRequest({ op: 'read', token, length }),
        // 현재 쓰기 토큰과 작은 BYTE 뷰만 전달하며 임의 offset/seek를 제공하지 않는다.
        write: (token, bytes) => savedStateRequest({ op: 'write', token, bytes }),
        // 현재 writer의 누적 실제 OS 쓰기 오류만 조회한다.
        error: (token) => savedStateRequest({ op: 'error', token }),
        // 같은 토큰을 반납하고 writer의 실제 close0/EOF도 반환한다.
        close: (token) => savedStateRequest({ op: 'close', token }),
    }),
    // 임의 IPC 채널·Node 객체·경로 인수는 공개하지 않는다. 메인이 정확한 연산/필드/출처를 검사한다.
    lanRecovery: Object.freeze({ request: request => { const result = ipcRenderer.sendSync(IPC_LAN_RECOVERY, request); if (!result?.ok) throw new Error(result?.error || '복구 파일 응답 실패'); return result.value; } }),
    info: () => ipcRenderer.invoke(IPC_HOST_INFO),
    // Node·DNS 객체 없이 로컬 이름 한 건의 IPv4 바이트 또는 null만 돌려준다.
    localName: name => { const result = ipcRenderer.sendSync(IPC_LOCAL_NAME, name); if (!result?.ok) throw new Error(result?.error || '로컬 이름 조회 실패'); return result.value; },
    // API는 목록 하나뿐이다. 메인에서 caller·필드·크기와 보호 파일 namespace를 검증한다.
    editorCatalog: Object.freeze({
        list: (input = {}) => { const result = ipcRenderer.sendSync(IPC_EDITOR_CATALOG, input); if (!result?.ok) throw new Error(result?.error || '편집 맵 목록 응답 실패'); return result.value; },
        // 언어만 보내고 선택 파일의 사본만 받는다. 경로나 IPC 채널은 입력받지 않는다.
        userCampaigns: (language) => { const result = ipcRenderer.sendSync(IPC_EDITOR_CATALOG, { op: 'campaigns', language }); if (!result?.ok) throw new Error(result?.error || '사용자 캠페인 목록 응답 실패'); return result.value; },
        needsImport: () => importValue(ipcRenderer.sendSync(IPC_EDITOR_IMPORT)),
        startImport: async (request) => importValue(await ipcRenderer.invoke(IPC_EDITOR_IMPORT, { op: 'start', request })),
        stepImport: async () => importValue(await ipcRenderer.invoke(IPC_EDITOR_IMPORT, { op: 'next' })),
        cancelImport: async () => importValue(await ipcRenderer.invoke(IPC_EDITOR_IMPORT, { op: 'cancel' })),
    }),
    // 창 크기와 파일 게시가 모두 성공한 뒤 변경된 두 축을 돌려준다.
    display: Object.freeze({ read: () => displayRequest({ op: 'read' }), apply: (width, height) => displayRequest({ op: 'apply', width, height }), applyUpscale: (width, height) => displayRequest({ op: 'applyUpscale', width, height }), setUpscaleModes: (modes) => displayRequest({ op: 'setUpscaleModes', modes }), readUpscale: () => displayRequest({ op: 'readUpscale' }), writeUpscale: (enabled) => displayRequest({ op: 'writeUpscale', enabled }), readAntiAlias: () => displayRequest({ op: 'readAntiAlias' }), writeAntiAlias: (enabled) => displayRequest({ op: 'writeAntiAlias', enabled }) }),
    // 18차 향상된 에셋이다. 사용 여부는 options.cfg 에 동기로 저장하고, 묶음 검증은 메인에서 끝낸 뒤 결과만 받는다. (2026-12-25 E3015)
    enhanced: Object.freeze({
        read: () => displayRequest({ op: 'readEnhanced' }), write: (enabled) => displayRequest({ op: 'writeEnhanced', enabled }),
        available: () => { const result = ipcRenderer.sendSync(IPC_ENHANCED); if (!result?.ok) throw new Error(result?.error || '향상 묶음 조회 실패'); return result.value; },
        load: async () => { const result = await ipcRenderer.invoke(IPC_ENHANCED); if (!result?.ok) throw new Error(result?.error || '향상 묶음 검증 실패'); return result.value; },
    }),
    // 인트로 영상의 { seen, autoPlay, files } 조회와 봤음 저장이다. (2026-12-26 E3035)
    intro: Object.freeze({ read: () => introRequest('read'), markSeen: () => introRequest('markSeen') }),
    // 현재 모드는 동기로 읽고 실제 전환은 OS 사건을 기다리는 비동기 요청으로 처리한다.
    screenMode: Object.freeze({
        read: () => { const result = ipcRenderer.sendSync(IPC_SCREEN_MODE); if (!result?.ok) throw new Error(result?.error || '화면 모드 조회 실패'); return result.value; },
        request: async (input) => { const result = await ipcRenderer.invoke(IPC_SCREEN_MODE, input); if (!result?.ok) throw new Error(result?.error || '화면 모드 변경 실패'); return result.value; },
        // 사건 객체를 버리고 상태 복사본만 전달한다. 반납 함수는 자기 구독만 제거한다.
        onChanged: (callback) => { if (typeof callback !== 'function') throw new TypeError('화면 모드 콜백이 필요합니다.'); const listener = (event, state) => callback(state); ipcRenderer.on(IPC_SCREEN_MODE, listener); return () => ipcRenderer.removeListener(IPC_SCREEN_MODE, listener); },
    }),
    // 비동기 진단 전송 실패는 호출자가 원래 오류와 구분해 처리한다.
    log: async (record) => { const result = await ipcRenderer.invoke(IPC_LOG, record); if (!result || result.ok !== true) throw new Error(result?.error || '로그 응답을 받지 못했습니다.'); },
    quit: () => ipcRenderer.invoke(IPC_QUIT),
    // Electron 사건 객체는 넘기지 않는다. 등록 직후부터 창/OS 닫기가 앱의 비동기 정리를 기다린다.
    onCloseRequested: (callback) => {
        if (typeof callback !== 'function') throw new TypeError('종료 정리 콜백이 필요합니다.');
        const listener = () => callback(); // 신뢰한 메인 통로의 인수 없는 알림만 전달한다.
        ipcRenderer.on(IPC_REQUEST_CLOSE, listener);
        if (++closeSubscriptions === 1) ipcRenderer.invoke(IPC_CLOSE_READY, true).catch((error) => console.error('종료 정리 등록 실패', error));
        let active = true; // 같은 구독은 한 번만 반납하며 새 등록을 제거하지 않는다.
        return () => { if (!active) return; active = false; ipcRenderer.removeListener(IPC_REQUEST_CLOSE, listener); if (--closeSubscriptions === 0) ipcRenderer.invoke(IPC_CLOSE_READY, false).catch(() => {}); };
    },
    // 성공 여부만 돌려받는다. 파일 처리가 실패하면 quit을 호출하는 플랫폼 제공자에게 오류를 전달한다.
    resetAll: () => { const result = ipcRenderer.sendSync(IPC_RESET_ALL); if (!result || result.ok !== true) throw new Error(result?.error || '전체 초기화 응답을 받지 못했습니다.'); },
    // 웹 저장소와 같은 문자열 API만 공개한다. 파일명·디렉터리 열거·Node 객체는 넘기지 않는다.
    storage: Object.freeze({ getItem: (key) => storageRequest('getItem', key), setItem: (key, value) => { storageRequest('setItem', key, value); }, removeItem: (key) => { storageRequest('removeItem', key); } }),
    // 실제 파일 위치/Node 객체를 공개하지 않는 고정 색표 바이트 API다.
    colorCache: Object.freeze({ read: () => colorCacheRequest('read'), create: () => { colorCacheRequest('create'); }, append: (bytes) => { colorCacheRequest('append', bytes); } }),
    // 완료 파일 열기도 인수가 없어 다른 OS 경로나 실행 파일을 선택할 수 없다.
    pieceList: Object.freeze({
        open: () => helpListRequest({ op: 'open' }),
        write: (token, bytes) => helpListRequest({ op: 'write', token, bytes }),
        close: token => helpListRequest({ op: 'close', token }),
        openGenerated: async () => { const result = await ipcRenderer.invoke(IPC_HELP_LIST); if (!result?.ok) throw new Error(result?.error || '조각 목록 열기 응답 실패'); },
    }),
});

contextBridge.exposeInMainWorld('netstormHost', netstormHost);
