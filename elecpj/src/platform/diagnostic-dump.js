// cpppj Client::DumpDiagnostics(Ctrl+Shift+F7)의 객체 덤프(squids.txt)와 프로세스 요약(procSumm.txt)을 만든다. 개발자용 진단이다.
// 사용: dumpClientDiagnostics(app, save). save(name, text)는 완성한 본문을 파일로 저장한다. (2026-12-18 WB04-E2804 추가: 덤프 키 미연결)
import { writeClientDiagnosticLog, traceClientObject, writeClientProcessSummary } from '../../../webpj/www/core/client-diagnostics.js';
import { downloadBytes } from '../../../webpj/www/platform/external-opener.js';
import { InputCode } from '../../../webpj/www/core/input-queue.js';

// 원문 덤프 동안의 로그 레벨과 객체 줄의 레벨이다.
const DUMP_LEVEL = 30, LINE_LEVEL = 29;

// _ftol의 64비트 절삭 뒤 하위 DWORD다. 비유한/범위 밖은 원문처럼 0이다.
function ftol(value) {
    const number = Math.trunc(value);
    if (!Number.isFinite(number) || number < -9223372036854775808 || number >= 9223372036854775808) return 0;
    return Number(BigInt.asIntN(32, BigInt(number)));
}

// 원문 후처리: ~와 다음 한 글자를 건너뛰고 첫 NUL 앞까지만 남긴다.
function strip(text) {
    let output = '';
    // 제어 쌍을 한 번씩만 버리며 남는 글자는 순서를 바꾸지 않는다.
    for (let index = 0; index < text.length; index += 1) { if (text[index] === '~') { index += 1; continue; } output += text[index]; }
    return output.split('\0', 1)[0];
}

// 현재 Pool의 SID 2부터 최초 개수까지 원문 순서로 기록한다. 끝나면 억제와 로그 레벨을 되돌린다.
export function collectObjectDump(app) {
    const surface = app._surfaceStorage, game = app._clientGameplay, trace = app._clientTrace, pool = surface.pool, types = surface.types;
    const client = { surfaceStorage: () => surface, gameplayGlobals: () => game }; // trace가 읽는 두 장기 소유자만 빌린다.
    const land = game.gameAux().terrainType, fringe = game.terrainBitmaps().fringeType, simple = game.gameAux().edgeFarmType;
    const prior = trace.log.level, suppressed = trace.suppress;
    let text = '';
    // 덤프 중의 로그 출력만 모은다. console 복제 대신 파일 본문이 된다.
    const devices = { info: line => { text += line; }, error: line => { text += line; } };
    trace.log.level = DUMP_LEVEL; trace.suppress = 1;
    try {
        const count = pool.capacity, free = sid => (pool.slot(sid)[11] & 1) !== 0;
        let sid = 2; // 원문은 cursor1의 다음부터 방문한다.
        // 처음의 빈 슬롯을 건너뛰어 첫 사용 객체를 찾는다.
        while (sid < count && free(sid)) sid += 1;
        // 빈 슬롯은 건너뛰고 TYPE 없는 객체와 0x800 비트 객체는 기록하지 않는다.
        while (sid < count) {
            const raw = pool.slot(sid), type = raw[10];
            if (type && !(raw[11] & 8)) {
                if (type === land || type === fringe || type === simple) {
                    const view = new DataView(raw.buffer, raw.byteOffset, raw.byteLength), name = String(types[type].name).split('\0', 1)[0];
                    writeClientDiagnosticLog(trace, LINE_LEVEL, `${String(sid).padStart(4, '0')} ${name} (${ftol(view.getFloat32(14, true))},${ftol(view.getFloat32(18, true))})\r\n`, 0, devices);
                } else {
                    traceClientObject(client, trace, sid, devices);
                    writeClientDiagnosticLog(trace, LINE_LEVEL, '\r\n', 0, devices);
                }
            }
            sid += 1;
            // 다음 사용 중인 객체 슬롯까지 빈 칸을 건너뛴다.
            while (sid < count && free(sid)) sid += 1;
        }
    } finally { trace.log.level = prior; trace.suppress = suppressed; }
    return strip(text);
}

// 원문처럼 객체 덤프 뒤 프로세스 요약을 저장한다.
export function dumpClientDiagnostics(app, save) {
    save('squids.txt', collectObjectDump(app));
    let summary = '';
    writeClientProcessSummary(app._clientKernel, app._surfaceStorage, line => { summary += line; });
    save('procSumm.txt', summary);
}

// Ctrl+Shift+F7 누름이면 덤프를 내려받는다. 원문처럼 사건은 소비하지 않으며 실패는 게임을 멈추지 않는다.
export function dumpDiagnosticKey(app, event) {
    const code = event.code >>> 0;
    if ((code & 0x03ffffff) !== 0x760000 || (code & InputCode.release) || !(code & InputCode.control) || !(code & InputCode.shift)) return false;
    if (!app._surfaceStorage || !app._clientKernel || !app._clientGameplay || !app._clientTrace) return false;
    try {
        dumpClientDiagnostics(app, (name, text) => downloadBytes(app._root?.ownerDocument, name, Uint8Array.from(text, character => character.charCodeAt(0) & 0xff), 'text/plain'));
    } catch (error) { console.error('객체/프로세스 덤프 실패:', error); return false; }
    return true;
}
