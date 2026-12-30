#!/usr/bin/env node
// cpppj R.exe(로컬 루트 서버)의 역할을 Electron 없이 Node.js만으로 단독 실행하는 진입 스크립트다.
// elecpj 내장 서버와 같은 본체(src/root → app/dist/root-host.cjs)와 worker·사용자 자료 규칙(LocalRootService)을 그대로 쓰고,
// Electron이 정하던 경로와 동기 경고 창만 이 스크립트가 콘솔로 대신한다.
// 배포 ZIP에서는 resources/app/server/에 있고 실행 파일 옆의 run-server.bat/run-server.sh가 사용자가 설치한 Node.js로 실행한다(D-EL-10).
// 사용: node elecpj/server/netstorm-server.cjs [--port 6800] [--broadcast-port 8998] [--allow-remote <0|1>] [--stop-with-stdin <0|1>] [--user-data <폴더>] [--setup <setup.cfg>] [--templates <폴더>]
//       실행 중 표준 입력에 stop(또는 quit) 한 줄을 넣거나 Ctrl+C로 끝낸다. 먼저 `npm --prefix elecpj run build:host`로 서버 번들을 만든다.
// (2026-12-23 E2987, AGENTS elecpj 19차 · EL-15-01~03에서 추가, 2026-12-25 E3014 EL-15-06에서 배포판 경로·Node 버전 확인을 더함)
'use strict';
// 기록 파일을 읽고 쓰는 Node 파일 시스템 모듈이다.
const fs = require('node:fs');
// 경로 처리를 위한 Node 모듈이다.
const path = require('node:path');
// 단독 실행 서버의 콘솔 명령을 줄 단위로 읽는 모듈이다.
const readline = require('node:readline');
const { LocalRootService } = require('../main/local-root-service.js'); // 내장 서버와 같은 임시 설정·worker·존재 IPC 소유자다.
const { REPO_ROOT, userDataRoot } = require('../main/app-paths.js'); // 저장소 위치와 AGENTS 5차 사용자 자료 루트 규칙이다.
const { rootPresenceRoot } = require('../main/root-presence-root.js'); // 같은 OS 사용자의 서버 존재 IPC 위치다.

// 원본 d/setup.cfg 기본값(docs/exe/network-ports.md): 루트 서버 TCP/UDP 6800, LAN 검색 UDP 8998이다.
const DEFAULT_PORT = 6800, DEFAULT_BROADCAST_PORT = 8998;
// 서버 번들의 고정 위치다. root-server-worker.js가 같은 파일을 require한다.
const HOST_BUNDLE = path.join(__dirname, '..', 'app', 'dist', 'root-host.cjs');

// 도움말 문구다. --help와 인자 오류에서 표준 출력/오류로 보낸다.
const USAGE = [
    'Netstorm 11.01 단독 로컬 서버 (cpppj R.exe 대체, Node.js)',
    '',
    '사용: node netstorm-server.cjs [옵션]  (또는 run-server.bat / run-server.sh [옵션])',
    `  --port <1~65535>            루트 서버 TCP/UDP 포트 (rootServerBasePort, 기본 ${DEFAULT_PORT})`,
    `  --broadcast-port <1~65535>  LAN 서버 검색 UDP 포트 (rootServerBroadcastPort, 기본 ${DEFAULT_BROADCAST_PORT})`,
    '  --allow-remote <0|1>        다른 네트워크(공인 IPv4) 참가자를 받을지 (rootAllowRemoteConnections, 기본: options.cfg 값, 없으면 1=받음)',
    '  --stop-with-stdin <0|1>     표준 입력이 닫히면 서버도 끝낼지 (기본 0. 서버를 직접 실행한 게임이 끝날 때 함께 끝내는 용도)',
    '  --user-data <폴더>          서버 작업 폴더·로그를 둘 사용자 루트 (기본: Saved Games\\Netstorm 또는 $HOME/.netstorm, 환경 변수 NETSTORM_USER_DATA)',
    '  --setup <파일>              원본 setup.cfg (기본: 배포판 resources/data, 저장소 webpj/www/data)',
    '  --templates <폴더>          서버 템플릿(server/*.server) 상위 폴더 (기본: 배포판 resources, 저장소 cpppj/assets)',
    '  --help                      이 도움말',
    '',
    '끝내기: 표준 입력에 stop 또는 quit, 또는 Ctrl+C.',
].join('\n');

// 명령줄 인자를 읽어 옵션 객체로 만든다. 잘못된 인자는 RangeError/TypeError로 알린다.
// 사용: parseArguments(process.argv.slice(2)) → { help, port, broadcastPort, userData, setup, templates[, allowRemote, stopWithStdin] }. 뒤의 둘은 그 인자를 준 경우에만 있다.
function parseArguments(argv) {
    const options = { help: false, port: DEFAULT_PORT, broadcastPort: DEFAULT_BROADCAST_PORT, userData: null, setup: null, templates: null };
    // 이름 있는 값 인자를 하나씩 소비한다. 모르는 인자는 거부한다.
    for (let index = 0; index < argv.length; index += 1) {
        const name = argv[index], value = () => { const next = argv[index + 1]; if (next === undefined || next.startsWith('--')) throw new TypeError(name + ' 값이 필요합니다.'); index += 1; return next; };
        if (name === '--help' || name === '-h') options.help = true;
        else if (name === '--port') options.port = portNumber(value(), name);
        else if (name === '--broadcast-port') options.broadcastPort = portNumber(value(), name);
        else if (name === '--allow-remote') { const flag = value(); if (flag !== '0' && flag !== '1') throw new RangeError('--allow-remote는 0 또는 1이어야 합니다: ' + flag); options.allowRemote = flag === '1'; } // 이 실행에만 적용하고 options.cfg는 바꾸지 않는다(2026-12-26 EL-RMT-03).
        else if (name === '--stop-with-stdin') { const flag = value(); if (flag !== '0' && flag !== '1') throw new RangeError('--stop-with-stdin은 0 또는 1이어야 합니다: ' + flag); options.stopWithStdin = flag === '1'; } // 2026-12-28 DN R10-11
        else if (name === '--user-data') options.userData = path.resolve(value());
        else if (name === '--setup') options.setup = path.resolve(value());
        else if (name === '--templates') options.templates = path.resolve(value());
        else throw new TypeError('알 수 없는 인자: ' + name);
    }
    if (options.port === options.broadcastPort) throw new RangeError('--port와 --broadcast-port는 달라야 합니다.');
    return options;
}

// 1~65535 정수 포트만 받는다. 0/소수/범위 밖은 거부한다.
function portNumber(text, name) { const value = Number(text); if (!Number.isInteger(value) || value < 1 || value > 65535) throw new RangeError(name + '는 1~65535 정수여야 합니다: ' + text); return value; }

// 실행할 수 있는 Node.js 버전인지 본다. 기준은 elecpj package.json의 engines(22.13 이상)와 같다.
// 사용: supportedNode('v22.12.0') → false. 읽을 수 없는 이름은 거짓이다. (2026-12-25 E3014)
function supportedNode(version) {
    const [major, minor] = String(version).replace(/^v/u, '').split('.').map(Number);
    return major > 22 || (major === 22 && minor >= 13);
}

// 기본 setup.cfg와 템플릿 폴더를 고른다. 저장소(개발·소스 배포본)와 배포판 resources/ 배치를 차례로 찾는다.
// 사용: resolveContent(options) → { setupFile, templateDirectory }. 찾지 못하면 Error.
function resolveContent(options) {
    const setupCandidates = options.setup ? [options.setup] : [path.join(REPO_ROOT, 'webpj', 'www', 'data', 'd', 'setup.cfg'), path.join(__dirname, '..', '..', 'data', 'd', 'setup.cfg')];
    const templateCandidates = options.templates ? [options.templates] : [path.join(REPO_ROOT, 'cpppj', 'assets'), path.join(__dirname, '..', '..')];
    const setupFile = setupCandidates.find((file) => fs.existsSync(file)), templateDirectory = templateCandidates.find((directory) => fs.existsSync(path.join(directory, 'server')));
    if (!setupFile) throw new Error('원본 setup.cfg를 찾지 못했습니다(--setup으로 지정): ' + setupCandidates.join(', '));
    if (!templateDirectory) throw new Error('서버 템플릿 폴더(server/*.server)를 찾지 못했습니다(--templates로 지정): ' + templateCandidates.join(', '));
    return { setupFile, templateDirectory };
}

// 현재 시각 머리를 붙여 한 줄을 출력한다. 서버 상세 기록은 사용자 logs/yyyyMMddHHmmss.log에 따로 남는다.
function say(stream, text) { stream.write(`[${new Date().toISOString()}] ${text}\n`); }

// 서버를 시작하고 끝날 때까지 기다린다. 반환값은 프로세스 종료 코드다.
// 사용: main(process.argv.slice(2)).then((code) => { process.exitCode = code; }).
async function main(argv, { stdout = process.stdout, stderr = process.stderr, stdin = process.stdin } = {}) {
    let options;
    try { options = parseArguments(argv); } catch (error) { say(stderr, error.message); stderr.write(USAGE + '\n'); return 2; }
    if (options.help) { stdout.write(USAGE + '\n'); return 0; }
    if (!supportedNode(process.version)) { say(stderr, 'Node.js 22.13 이상이 필요합니다. 현재 버전: ' + process.version); return 1; }
    if (!fs.existsSync(HOST_BUNDLE)) { say(stderr, '서버 번들이 없습니다: ' + HOST_BUNDLE + ' — 먼저 `npm --prefix elecpj run build:host`를 실행하세요.'); return 1; }
    const { setupFile, templateDirectory } = resolveContent(options);
    const env = options.userData ? { ...process.env, NETSTORM_USER_DATA: options.userData } : process.env;
    const userRoot = userDataRoot({ env }), presenceRoot = env.NETSTORM_USER_DATA || env.NETSTORM_ROOT_PRESENCE_DATA ? rootPresenceRoot({ env }) : userRoot;
    let finished, stopping = false;
    const done = new Promise((resolve) => { finished = resolve; });
    const service = new LocalRootService({
        userRoot, presenceRoot, setupFile, moduleDirectory: path.dirname(process.execPath), serverTemplateDirectory: templateDirectory,
        // worker의 동기 경고(원본 MessageBox)는 콘솔에 남기고 바로 복귀시킨다.
        warning: (message) => { say(stderr, '경고: ' + [message?.title, message?.message].filter(Boolean).join(' — ')); },
        presenceError: (error) => { say(stderr, '서버 존재 IPC 오류: ' + (error?.message ?? error)); },
        // 상태 변화를 한 줄씩 알리고, 스스로 끝나거나 실패하면 종료를 진행한다.
        notify: (state) => {
            say(stdout, `상태 ${state.phase}${state.port ? ' 포트 ' + state.port : ''}${state.error ? ' 오류: ' + state.error : ''}`);
            if (!stopping && (state.phase === 'stopped' || state.phase === 'failed')) void shutdown(state.phase === 'failed' ? 1 : 0);
        },
    });
    // 한 번만 서버를 멈추고 작업 폴더를 반납한 뒤 종료 코드를 정한다.
    async function shutdown(code) {
        if (stopping) return; stopping = true; say(stdout, '서버 종료 중...');
        let result = code;
        try { const status = await service.stop(); if (status.phase === 'failed') result = 1; } catch (error) { say(stderr, '종료 오류: ' + (error?.stack ?? error)); result = 1; }
        say(stdout, '서버를 종료했습니다.'); finished(result);
    }
    const onSignal = (name) => { say(stdout, name + ' 받음'); void shutdown(0); };
    const signals = process.platform === 'win32' ? ['SIGINT', 'SIGTERM', 'SIGBREAK'] : ['SIGINT', 'SIGTERM', 'SIGHUP'];
    // 콘솔 종료 신호는 모두 같은 정상 종료로 보낸다.
    for (const name of signals) process.on(name, onSignal);
    // 표준 입력 명령(stop/quit)으로도 끝낸다. 표준 입력이 닫혀도 --stop-with-stdin 1이 아니면 서버는 계속 돈다.
    const lines = readline.createInterface({ input: stdin, terminal: false });
    lines.on('line', (line) => { const command = line.trim().toLowerCase(); if (command === 'stop' || command === 'quit' || command === 'exit') void shutdown(0); else if (command) say(stdout, '알 수 없는 명령: ' + command + ' (stop/quit)'); });
    // 서버를 연 게임이 끝나면 표준 출력도 함께 닫힌다. 그 쓰기 오류로 죽지 않고 작업 폴더까지 치우고 끝낸다.
    if (options.stopWithStdin) { const ignore = () => {}; stdout.on('error', ignore); stderr.on('error', ignore); lines.on('close', () => { void shutdown(0); }); }
    say(stdout, `사용자 루트 ${userRoot}`);
    say(stdout, `setup.cfg ${setupFile} / 템플릿 ${templateDirectory}`);
    try {
        const status = await service.start({ port: options.port, broadcastPort: options.broadcastPort, allowRemote: options.allowRemote });
        say(stdout, `준비 완료: 루트 서버 포트 ${status.port}, 검색 포트 ${options.broadcastPort}, 세대 ${status.generation}`);
    } catch (error) {
        say(stderr, '서버 시작 실패: ' + (error?.stack ?? error));
        await shutdown(1);
    }
    const code = await done;
    lines.close();
    // 종료 신호에 걸었던 처리기를 모두 해제한다.
    for (const name of signals) process.off(name, onSignal);
    return code;
}

module.exports = { parseArguments, resolveContent, supportedNode, main, DEFAULT_PORT, DEFAULT_BROADCAST_PORT, USAGE };

// 직접 실행했을 때만 서버를 띄운다(시험에서 require할 때는 띄우지 않는다).
if (require.main === module) main(process.argv.slice(2)).then((code) => { process.exit(code); }, (error) => { say(process.stderr, '치명 오류: ' + (error?.stack ?? error)); process.exitCode = 1; });
