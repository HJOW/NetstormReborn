// 로그인 없이 실제 패킷 전송을 빌리는 선택 확장이다. 플랫폼 코드는 공장에 남기고 같은 Player/Registry/등록표와 Session 대여만 검증한다.
import { RawPacketDispatch } from './raw-packet-dispatch.js';
import { RawConnectionRegistry } from './raw-connection-registry.js';

// 정상 World/UI 뒤의 동기 등록에서만 같은 owner의 실제 분배기에 설치 전 수신 등록을 허용한다.
const INSTALLING_REGISTRATIONS = new WeakMap();

// 공개 loaded 관문을 바꾸지 않고 실제 선택 전송/World/UI에 한정한 동기 등록 범위를 빌린다.
export function withCampaignInstallingPacketRegistration(owner, dispatch, body) {
    if (!owner || owner.loaded || !owner.packetTransport?.active || owner.packetTransport.dispatch !== dispatch || !owner.installModules?.ready || !owner.runtime?.ready || owner.runtime.pool !== owner.core?.pool || !owner.cursor || !owner.gameplayPipeline || !owner.buildingMover || INSTALLING_REGISTRATIONS.has(owner) || typeof body !== 'function') throw new Error('설치 수신 등록의 같은 실제 전송/정상 World/UI 동기 범위 계약');
    INSTALLING_REGISTRATIONS.set(owner, dispatch);
    try {
        const result = body();
        if (result && typeof result.then === 'function') throw new Error('설치 수신 등록 범위는 동기 호출만 허용한다');
        return result;
    } finally { INSTALLING_REGISTRATIONS.delete(owner); }
}

// 현재 범위와 같은 실제 분배기만 허용한다. 다른 표나 범위 밖 공개 API의 loaded 관문은 유지한다.
export function campaignInstallingPacketRegistrationAllowed(owner, dispatch) { return INSTALLING_REGISTRATIONS.has(owner) && INSTALLING_REGISTRATIONS.get(owner) === dispatch; }

// 서로 다른 뷰도 같은 실제 Player9 물리 주소/폭이면 같은 저장소로 판정한다.
function samePlayers(first, second) {
    return first instanceof Uint8Array && second instanceof Uint8Array && first.length === 1620 && second.length === first.length && first.buffer === second.buffer && first.byteOffset === second.byteOffset;
}

// 실제 wire와 등록 대여를 Session 전체 수명에 묶는다. wire의 노드/큐/리스너 자체는 Client가 계속 소유한다.
class CampaignPacketTransport {
    // 현재 실제 외곽 owner·wire와 이 Session의 등록 대여/반납 표식이다.
    #owner;
    #wire;
    #lease;
    #detached = false;

    // 공장 호출/물리 검증 뒤 같은 실제 표에만 대여한다. 중복 활성 Session은 등록표가 거부한다.
    constructor(owner, session, wire) {
        this.#owner = owner;
        this.#wire = wire;
        this.#lease = wire.dispatch.registrations.bindSession(session);
    }

    // 이미 반납한 Session의 복사된 송신 closure는 같은 Client의 다음 세대를 사용하지 못한다.
    #live() { if (this.#detached) throw new Error('반납한 Session 패킷 전송'); }

    // 읽기 전용 송신을 원래 wire에 전달한다. 패킷/선언 길이/처리기를 바꾸거나 수신을 동기 실행하지 않는다.
    send(target, packet) { this.#live(); return this.#wire.send(target, packet); }

    // 같은 mutable observer this와 실제 큐를 원래 wire에 전달한다.
    sendMutable(target, packet) { this.#live(); return this.#wire.sendMutable(target, packet); }

    // 실제 설치가 끝난 뒤에만 wire를 Poll하며 Login State/Flush/timer를 합성하지 않는다.
    poll() {
        this.#live();
        if (!this.#owner.loaded) throw new Error('최종 Session 설치 전 명령 수신');
        return this.#wire.poll();
    }

    // 현재/반납 중 등록표의 실제 콜백 활동을 호스트 정리 관문에 제공한다.
    callbacksActive() { return this.#wire.dispatch.registrations.connectionCallbackActive(); }

    // 자기 등록 대여만 한 번 반납한다. Client 장기 wire의 Native close/free는 실행하지 않는다.
    detach() { if (this.#detached) return; this.#lease.detach(); this.#detached = true; }

    // Login 없는 Native Fort도 같은 선택 wire가 설치한 고정 건설 F만 이번 Session에 대여한다.
    bindConstructionPacketReceiver(type) {
        this.#live(); if (typeof this.#wire.bindConstructionPacketReceiver !== 'function') throw new Error('Native 건설/연구의 실제 Client 기본 수신기 미설치');
        return this.#wire.bindConstructionPacketReceiver(type);
    }

    // 로그인 없는 Native Fort도 같은 선택 wire의 Carrier 고정 F만 이번 Session에 대여한다.
    bindCarrierPacketReceiver(type) {
        this.#live(); if (typeof this.#wire.bindCarrierPacketReceiver !== 'function') throw new Error('Native Carrier의 실제 Client 기본 수신기 미설치');
        return this.#wire.bindCarrierPacketReceiver(type);
    }

    // 선택된 같은 분배기의 정체성을 설치 등록 장치에 제공한다.
    get dispatch() { return this.#wire.dispatch; }
    // 자기 등록 대여를 아직 반납하지 않았는지 확인한다.
    get active() { return !this.#detached; }
}

// Player 초기화 뒤 다른 생성 모듈이 송신 함수를 값 복사하기 전에 호출한다. 기본 웹 캠페인은 공장이 없어서 기존 경로를 유지한다.
export function bindCampaignPacketTransport(owner, session) {
    const services = owner.services;
    if (services.packetTransport === undefined) return null;
    if (typeof services.packetTransport !== 'function' || services.localLogin) throw new TypeError('Session 패킷 전송의 명시 공장/로그인 배제 계약');
    const wire = services.packetTransport({ players: owner.players, server: () => owner.core.processState.server, registry: services.connectionRegistry ?? null });
    if (!wire || !samePlayers(owner.players, wire.players) || !(wire.registry instanceof RawConnectionRegistry) || !(wire.dispatch instanceof RawPacketDispatch)) throw new TypeError('Session 패킷 전송의 같은 실제 Player/Registry/분배기 계약');
    // 선택한 실제 wire의 필수 입구만 확인한다. 접속/수락/초기 성공 값은 만들지 않는다.
    for (const name of ['send', 'sendMutable', 'poll']) if (typeof wire[name] !== 'function') throw new TypeError('Session 패킷 전송의 실제 입구 누락: ' + name);
    if (services.connectionRegistry && services.connectionRegistry !== wire.registry) throw new TypeError('Session 패킷 전송의 다른 Client 연결표');
    const channel = new CampaignPacketTransport(owner, session, wire);
    services.connectionRegistry = wire.registry;
    services.carrierRequest = (target, packet) => channel.send(target, packet);
    return channel;
}
