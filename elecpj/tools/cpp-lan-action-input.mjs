// 같은 C++ 실행의 MCP 입력/응답에서 원래 동작 프레임을 읽는다. 게임·시각·소켓은 진행하지 않는다.
import fs from 'node:fs';
import path from 'node:path';
import { createHash } from 'node:crypto';

// MCP AfterFrame은 마지막 동작 프레임+wait_frames에서 응답한다. 문자/좌표/역할을 정규화해 덮지 않는다.
export function parseCppLanActions(text, role) {
    const entries = JSON.parse(text); if (!Array.isArray(entries) || !entries.length || !['host', 'peer', 'remote', 'remote2'].includes(role)) throw new Error('C++ 동작 기록의 배열/역할 오류');
    let previousFrame = 0, previousId = 0, previousSeconds = 0; // 앞선 실제 동작/요청/관측 시각으로 역행과 중복을 거부한다.
    return entries.map(entry => { // 선택한 입력 호출의 순서·단일 동작·정상 응답과 실제 프레임을 함께 검증한다.
        const request = entry?.request, args = request?.params?.arguments, response = entry?.result;
        if (request?.jsonrpc !== '2.0' || request.method !== 'tools/call' || request.params?.name !== 'netstorm_input' || !Number.isSafeInteger(request.id) || request.id <= previousId
            || !Array.isArray(args?.actions) || args.actions.length !== 1 || !Number.isSafeInteger(args.wait_frames) || args.wait_frames < 0 || args.screenshot !== false || response?.isError !== false
            || !Array.isArray(response.content) || response.content.length !== 1 || response.content[0]?.type !== 'text' || !Number.isFinite(entry.seconds) || entry.seconds < previousSeconds) throw new Error('C++ 동작 호출/응답 수명 오류');
        const action = args.actions[0], status = JSON.parse(response.content[0].text);
        const validArgument = typeof action.arg === 'string' && (action.op === 'esc' ? action.arg === '' : action.arg.length > 0); // Escape만 인수 없는 원래 입력을 보존한다.
        if (!['click', 'text', 'right', 'pointer', 'esc'].includes(action.op) || !validArgument || !Number.isSafeInteger(status.frame) || status.frame <= args.wait_frames || status.screen?.width !== 1024 || status.screen?.height !== 768) throw new Error('C++ 동작/화면 프레임 오류');
        const frame = status.frame - args.wait_frames;
        if (frame <= previousFrame) throw new Error('C++ 동작 프레임 순서 오류');
        previousFrame = frame; previousId = request.id; previousSeconds = entry.seconds;
        return { role, id: request.id, frame, responseFrame: status.frame, waitFrames: args.wait_frames, operation: action.op, argument: action.arg };
    });
}

// 원래 전체 시각/패킷 입력과 실행본·역할이 같은 선택 기록만 연다. 다른 실행의 입력 시점을 합치지 않는다.
export function readCppLanActionInput(folder, replay) {
    const manifest = JSON.parse(fs.readFileSync(path.join(folder, 'manifest.json'), 'utf8'));
    if (manifest.format !== 1 || manifest.capture !== 'E2211' || manifest.sourceCapture !== replay?.manifest?.capture || manifest.exeSha256 !== replay.manifest.exeSha256
        || JSON.stringify(manifest.roles) !== JSON.stringify(replay.clients.map(client => client.role))) throw new Error('C++ 동작과 전체 재생 입력의 같은 실행 연결 오류');
    const bytes = fs.readFileSync(path.join(folder, 'actions.json')), expected = manifest.files?.['actions.json'];
    if (!expected || bytes.length !== expected.bytes || createHash('sha256').update(bytes).digest('hex') !== expected.sha256) throw new Error('C++ 동작 기록 해시 오류');
    const selected = JSON.parse(bytes.toString('utf8')), clients = [];
    for (const role of manifest.roles) { // 보관본과 원래 MCP 전체 파일의 출처를 역할별로 확인한다.
        if (!/^[0-9a-f]{64}$/u.test(manifest.origins?.[role]?.sha256 ?? '') || !Number.isSafeInteger(manifest.origins[role].bytes) || manifest.origins[role].bytes < 1) throw new Error('C++ 동작 원래 파일 출처 오류');
        clients.push({ role, actions: parseCppLanActions(JSON.stringify(selected[role]), role) });
    }
    return { manifest, clients };
}
