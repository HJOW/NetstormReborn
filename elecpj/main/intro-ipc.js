// 인트로 영상의 파일 목록과 봤음 표시(options.cfg의 intro)만 다루는 IPC 경계다(elecpj 전용). 경로나 영상 바이트는 주고받지 않는다.
// 사용: const handler = makeIntroHandler({ directory, store, autoPlay, isTrustedSender }); ipcMain.on(통로, handler);
//       요청은 { op:'read' } → { seen, autoPlay, files:[소문자 파일 이름] } 또는 { op:'markSeen' } → true 두 가지다.
//       영상 바이트는 렌더러가 앱 전용 주소 movie/파일이름으로 직접 읽는다(app-paths.js).
// (2026-12-26 E3035: elecpj 인트로 영상 재생과 함께 추가)
'use strict';
// 기록 파일을 읽고 쓰는 Node 파일 시스템 모듈이다.
const fs = require('node:fs');

// 영상 폴더에서 SMK 파일 이름만 소문자로 돌려준다. 폴더가 없으면 빈 목록이라 인트로 없이 실행된다.
function listMovies(directory, io = fs) {
    let entries;
    try { entries = io.readdirSync(directory, { withFileTypes: true }); } catch (error) { if (error.code === 'ENOENT') return []; throw error; }
    return entries.filter(entry => entry.isFile() && /\.smk$/iu.test(entry.name)).map(entry => entry.name.toLowerCase()).sort();
}

// 자동화 도구가 붙은 실행인지 판정한다. 그런 실행은 첫 실행 인트로를 자동으로 틀지 않고 메뉴 단추로만 재생한다(원본 메뉴까지 가는 시간이 달라지지 않는다).
// 사용: automated({ hasSwitch: name => app.commandLine.hasSwitch(name), argv: process.argv, env: process.env }). NETSTORM_PLAY_INTRO=1이면 자동화 중에도 재생한다.
function automated({ hasSwitch, argv, env }) {
    if (env.NETSTORM_PLAY_INTRO === '1') return false;
    return hasSwitch('remote-debugging-port') || argv.includes('--netstorm-mcp');
}

// 최상위 문서의 두 연산만 받는다. 다른 필드가 있으면 거부한다.
function makeIntroHandler({ directory, store, autoPlay, isTrustedSender, io = fs }) {
    return (event, ...args) => {
        try {
            const request = args[0];
            if (!isTrustedSender(event) || args.length !== 1 || !request || typeof request !== 'object' || Object.keys(request).join() !== 'op') throw new Error('허용하지 않은 인트로 호출입니다.');
            if (request.op === 'read') event.returnValue = { ok: true, value: { seen: store.getIntroSeen(), autoPlay: autoPlay(), files: listMovies(directory, io) } };
            else if (request.op === 'markSeen') { store.setIntroSeen(); event.returnValue = { ok: true, value: true }; }
            else throw new Error('허용하지 않은 인트로 호출입니다.');
        } catch (error) { event.returnValue = { ok: false, error: error.message }; }
    };
}

module.exports = { listMovies, automated, makeIntroHandler };
