// 게임의 GIF/PNG/WebM 다운로드를 설치/OS 기본 Downloads 대신 사용자 Captures에 저장한다.
// 사용: session.defaultSession.on('will-download', makeDownloadHandler(...)). 렌더러는 실제 저장 경로를 지정할 수 없다.
'use strict';
// 기록 파일을 읽고 쓰는 Node 파일 시스템 모듈이다.
const fs = require('node:fs');
// 경로 처리를 위한 Node 모듈이다.
const path = require('node:path');
// 겹치지 않는 임시 이름을 만들 때 쓰는 UUID 함수이다.
const { randomUUID } = require('node:crypto');

// 다운로드 파일명은 표시용 끝부분으로만 사용하고 UUID를 앞에 붙여 기존 파일을 덮지 않는다.
function captureFileName(name) {
    const base = path.posix.basename(String(name).replaceAll('\\', '/')).replace(/[<>:"/\\|?*]/gu, '_').replace(/\p{Cc}/gu, '_').slice(0, 150).replace(/[ .]+$/u, '');
    return randomUUID() + '-' + (base || 'capture.bin');
}

// 앱 문서 소유 다운로드만 허용한다. 실패는 취소/보고하고 게임 메인 프로세스에 예외를 전파하지 않는다.
function makeDownloadHandler({ root, isTrusted, io = fs, onError = console.error }) {
    const directory = path.resolve(root, 'Captures');
    return (event, item, contents) => {
        if (!isTrusted(contents)) { event.preventDefault(); return; }
        try { io.mkdirSync(directory, { recursive: true }); item.setSavePath(path.join(directory, captureFileName(item.getFilename()))); }
        catch (error) { event.preventDefault(); onError(error); }
    };
}

module.exports = { makeDownloadHandler, captureFileName };
