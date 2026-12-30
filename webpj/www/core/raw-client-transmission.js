// Native Client 장기 3장치(방송·대상 판정·대상 mutable 송신)를 실제 Player 기록·연결표·Source 수명에 연결한다.
// cpppj `client/ClientMain.cpp` Patch1078 분기 `BindTransmissionDevices` 세 함수(487~497행)를 옮긴 것으로, 제품에서는 product-native-client-devices.js 가 만들어 첫 Factory/Host/World 앞에서 설치한다.
// 최초 1..8 Player의 현재 활성 비트(`records[owner*180+0x50]&1`)·현재 연결 token·로컬 제외(battleOwner)·실제 Source 수명을 같은 버퍼로 확인한 뒤
// 같은 버퍼를 SendDirect(방송)·SendMutableNative(대상)로 보낸다. 임의 성공/flag 보정·지연 검사 우회·임의 payload 성공으로 대체하지 않는다.
// 이 모듈은 DOM 을 쓰지 않는다. (2026-12-09 WB04-E1836: EL-9e1c3b3b2b1c1~c3 Client 장기3장치 이식으로 추가)

// 사용: const devices = makeClientTransmissionDevices({ records, battleOwner, registry, packetSources, assertDisplay });
//   storage.bindTransmissionDevices(devices). records 는 현재 9기록 바이트(Uint8Array), battleOwner 는 현재 값을 읽는 함수,
//   registry 는 cleanup()/node(token)/sendDirect(token, packet)/sendMutableNative(id, packet, players, assertion)를 가진 연결표,
//   packetSources 는 resolve(node) → Source|null, assertDisplay 는 (expression, file, line) 진단이다.
// 원문 Player 물리 범위·Source 수명 예외 문구는 글자 그대로 보존한다.

// 같은 버퍼로 대상별 가상+4를 부르는 실제 방송이다. (2026-12-09 WB04-E1836)
function makeBroadcast({ records, battleOwner, registry, packetSources }) {
    return (packet) => {
        // 로그인한 플레이어 1~8 의 연결(transceiver)에 패킷을 차례로 방송한다.
        for (let owner = 1; owner < 9; owner += 1) {
            const offset = owner * 180 + 0x50;
            if (offset >= records.length) throw new RangeError('Squid방송의현재Player물리범위');
            if (!(records[offset] & 1)) continue;
            const token = registry.cleanup().transceivers[owner];
            if (!token || owner === battleOwner()) continue;
            const source = packetSources.resolve(registry.node(token));
            if (!source) throw new Error('Squid방송의선택된실제Source수명미공개');
            registry.sendDirect(token, packet);
        }
    };
}

// 대상 1..8의 현재 Player 활성 비트와 물리 범위 예외다. 범위를 벗어나면 거짓이다. (2026-12-09 WB04-E1836)
function makeConnected({ records }) {
    return (target) => {
        if (target <= 0 || target >= 9) return false;
        const offset = target * 180 + 0x50;
        if (offset >= records.length) throw new RangeError('Squid대상의현재Player물리범위');
        return (records[offset] & 1) !== 0;
    };
}

// 현재 token이 있으면 Source 수명을 확인하고 선택된 backend의 observer·큐를 한 번 실행한다. NULL 연결은 자연 반환한다. (2026-12-09 WB04-E1836)
function makeSend({ records, registry, packetSources, assertDisplay }) {
    return (target, packet) => {
        const token = registry.cleanup().transceivers[target];
        // 직전 48f4b0이 통과한 1..8의 현재 노드만 보유하고 새 Source를 만들지 않는다.
        if (token) {
            const source = packetSources.resolve(registry.node(token));
            if (!source) throw new Error('Squid대상송신의실제Source수명미공개');
        }
        // 선택된 실제 backend의 observer와 큐만 한 번 실행하며 수신/성공값을 합성하지 않는다.
        registry.sendMutableNative(target, packet, records, (expression, file, line) => assertDisplay(expression, file, line));
    };
}

// 세 장치를 한 묶음으로 만든다. 값 복사가 아니라 호출 시점의 현재 기록/owner/연결표를 읽는다. (2026-12-09 WB04-E1836)
export function makeClientTransmissionDevices({ records, battleOwner, registry, packetSources, assertDisplay }) {
    if (!(records instanceof Uint8Array) || typeof battleOwner !== 'function' || !registry || typeof packetSources?.resolve !== 'function' || typeof assertDisplay !== 'function') {
        throw new TypeError('Client 장기 전송 장치의 실제 기록/연결표/Source 계약 누락');
    }
    const hooks = { records, battleOwner, registry, packetSources, assertDisplay };
    return {
        broadcast: makeBroadcast(hooks),
        connected: makeConnected(hooks),
        send: makeSend(hooks),
    };
}
