// Electron의 고정 기록 파일 장치와 현재 Client·Kernel을 공유 재생 프로세스에 연결한다.
import { startClientBuildReplay } from '../../../webpj/www/core/client-build-replay.js';
import { RawSquidSelection } from '../../../webpj/www/core/raw-squid-selection.js';
import { InputCode } from '../../../webpj/www/core/input-queue.js';

// C 런타임의 영문 대소문자 비교처럼 ASCII 대문자만 내린다.
function folded(text) { return String(text).split('\0', 1)[0].replace(/[A-Z]/gu, char => char.toLowerCase()); }

// 같은 앱의 살아 있는 Client만 지연 조회하는 재생 장치를 만든다.
function replayDevices(app) {
    const gameplay = app._clientGameplay, storage = app._surfaceStorage, kernel = app._clientKernel;
    // Client 또는 장기 표면이 교체되면 이전 프로세스에서 새 세대를 사용하지 않는다.
    const live = () => { if (!gameplay || !storage || !kernel || app._clientGameplay !== gameplay || app._surfaceStorage !== storage || app._clientKernel !== kernel) throw new Error('건설 재생 Client 수명 종료'); return gameplay; };
    // 각 가상 호출은 그 시점의 같은 실제 Session을 빌린다.
    const session = () => live().requireSession();
    const hooks = {
        now: () => { live(); return app._gameClock.time().game; },
        validPoint: (x, y) => { const edge = Math.fround(live().worldCells().value); return x > 0 && x < edge && y > 0 && y < edge; },
        // 같은 현재 TYPE 표에서 대소문자 구분 없이 첫 일치를 찾는다.
        findType: name => { live(); const wanted = folded(name); return storage.types.findIndex(type => folded(type.name) === wanted); },
        // 건설 요청 생성자의 실제 헤더와 이중 시각 0만 쓰고 품질 바이트는 보존한다.
        constructPacket: packet => {
            if (!(packet instanceof Uint8Array) || packet.length < 25) throw new RangeError('재생 건설 요청의 25BYTE 부족');
            const aux = live().gameAux(), header = aux.constructionRequestHeader, length = aux.constructionRequestLength;
            packet[1] = 0; packet[0] = 0; packet[2] = 0; packet[3] = 0; packet.fill(0, 17, 25);
            packet[1] = header[0]; packet[2] = length; packet[3] = length >>> 8; packet[0] = header[1] & 0x7f;
        },
        send: (target, packet) => { session().sendLocalPacket(target | 0, packet); },
        assertion: (expression, file, line) => { live(); storage.assertDisplay(expression, file, line); },
        // C++ 4958d0과 같이 선택 비트·표시 갱신 후 현재 World의 직접 선택을 실행한다.
        label: (_label, sid) => {
            const current = session(); if (sid > 65535) throw new RangeError('건설 재생 선택 SID WORD 범위');
            const core = current.core(), refresh = target => core.display.update(core.pool.slot(target));
            new RawSquidSelection(core.pool, refresh).mark(sid, 1); refresh(sid);
            if (!app._campaignWorld || app._campaignWorld.session() !== current) throw new Error('건설 재생의 현재 선택 World 누락');
            app._campaignWorld.select(sid);
        },
    };
    const devices = {
        kernel, records: () => { live(); return app._clientPlayers.records(); }, battleOwner: () => live().player.battleOwner,
        processType: () => live().gameAux().buildReplayProcessType, host: () => { live(); return storage.processes.host; },
    };
    return { gameplay, hooks, devices };
}

// 원문 Ctrl+F7 관문을 지난 경우 실제 기록만 읽고 Ctrl+Shift는 같은 NextStage 입력을 예약한다.
export function dispatchElectronBuildReplayKey(app, event, host) {
    const code = event.code >>> 0;
    if ((code & 0x03ffffff) !== 0x760000 || (code & InputCode.release) || !(code & InputCode.control)) return false;
    const gameplay = app._clientGameplay, storage = app._surfaceStorage;
    if (app._gameClock.paused() || !gameplay?.specialAuxiliary || storage?.ownerMode.challenge) return false;
    if (code & InputCode.shift) { app._clientInputQueue.pushCommand(0x020000d3, 0, 0); return true; }
    const leased = typeof host.buildReplay.openLatest === 'function' && typeof host.buildReplay.release === 'function';
    const lease = leased ? host.buildReplay.openLatest() : null;
    try {
        const bytes = leased ? lease?.bytes ?? null : host.buildReplay.loadLatest(); if (bytes === null) return true;
        if (!(bytes instanceof Uint8Array)) throw new TypeError('건설 기록의 실제 파일 바이트 필요');
        const { hooks, devices } = replayDevices(app);
        startClientBuildReplay(app._clientTrace.buildReplay, bytes, hooks, devices); return true;
    } finally {
        if (lease !== null) host.buildReplay.release(lease.token);
    }
}

// 실제 보호 파일 API가 있는 Electron에서만 기존 입력 분기 앞에 장치를 제공한다.
export function createBuildReplayExtensions(host) {
    if (typeof host?.buildReplay?.loadLatest !== 'function') return {};
    return { 'input.buildReplayKey': (app, event) => dispatchElectronBuildReplayKey(app, event, host) };
}
