// cpppj client/EditorLocalTransport의 실제 zlocal 양끝을 옮긴다. 로그인 없이 같은 Registry/등록표와 비동기 바이트 큐를 사용한다.
import { LocalMissionTransport } from '../../../webpj/www/core/local-mission-transport.js';
import { PacketConnection, packetPlayerActive } from '../../../webpj/www/core/raw-packet-dispatch.js';
import { RawConnectionRegistry, registerConnectPacketReceiver } from '../../../webpj/www/core/raw-connection-registry.js';
import { PENDING_CONNECTION_SLOTS, TRANSCEIVER_SLOTS } from '../../../webpj/www/core/raw-connection-cleanup.js';
import { currentTransportToken, transportPollResult } from '../../../webpj/www/core/raw-transport-polling.js';

// 원본 연결 초기/연결 중/닫힘/집합 송신 비트와 WORD 프레임의 실제 누적 상한이다.
const INITIAL = 0x24, CONNECTING = 0x20, CLOSED = 0x40, BUFFERED = 2, OUTPUT_LIMIT = 65531;

// 선택된 다섯 실제 장치를 검사한다. 선택하지 않은 송신 기록/현재 Player 조회는 요구하지 않는다.
function checkHooks(hooks) {
    // 분배가 사용하는 실제 외부 효과만 확인한다.
    for (const key of ['now', 'record', 'terminate', 'close', 'release']) if (typeof hooks?.[key] !== 'function') throw new TypeError('Editor 로컬 전송의 실제 장치 누락');
}

// 같은 현재 서버 전역을 조회한다. 명시 상자/함수는 이후 변경도 읽고 독립 검사에는 boolean을 허용한다.
function serverQuery(source) {
    if (typeof source === 'function') return source;
    if (source && typeof source === 'object' && 'value' in source) return () => Boolean(source.value);
    if (typeof source === 'boolean') return () => source;
    throw new TypeError('Editor 현재 서버 모드 누락');
}

// 편집 명령을 원래 두 끝의 실제 수신 순서로 전달한다. constructor 뒤 open/poll을 명시하며 게임 성공 값은 쓰지 않는다.
export class EditorLocalTransport {
    // 같은 현재 Player9·서버 조회와 현재 장치 사본, Client 장기 Registry/분배기이다.
    #players;
    #server;
    #hooks;
    #registry;
    #dispatcher;
    // listener와 두 전송 끝은 재실행해도 같은 객체 주소를 유지한다.
    #listener = new PacketConnection();
    #client = new PacketConnection();
    #pending = new PacketConnection();
    // 0은 client9, 1은 accepted 끝이다. 실제 마지막 수신 버퍼/송신 누적/반대쪽 큐를 각각 보유한다.
    #receiveBuffers = [new Uint8Array(4), new Uint8Array(4)];
    #outputs = [new Uint8Array(0), new Uint8Array(0)];
    #queues = [[], []];
    // 두 끝의 실제 존재/상대 socket 상실과 현재 세대 토큰이며 Player 상태와 구별한다.
    #alive = [false, false];
    #peerLost = [false, false];
    #tokens = [0, 0];
    // listener 존재·첫 수락·폴링 대여·실제 설정 포트이다.
    #listenerAlive = false;
    #accepted = false;
    #polling = false;
    #port = 0;

    // 같은 실제 자료와 등록표를 빌린다. LocalMissionTransport는 기존 분배/0x87 등록만 사용하고 Open/Login/자체 큐는 사용하지 않는다.
    constructor(players, server, hooks, registry = null, registrations = null) {
        checkHooks(hooks);
        this.#players = players;
        this.#server = serverQuery(server);
        this.#hooks = { ...hooks };
        this.#registry = registry ?? new RawConnectionRegistry();
        this.#dispatcher = new LocalMissionTransport(players, server, this.#wrappedHooks(), this.#registry, registrations);
        registerConnectPacketReceiver(this.dispatch, this.#registry);
    }

    // 소멸자 대응으로 자기 별칭/등록만 반납한다. Native close 성공을 합성하지 않는다.
    dispose() {
        this.#registry.forget(this.#tokens[0]);
        this.#registry.forget(this.#tokens[1]);
    }

    // 실제 두 고정 주소를 내부 저장소 번호로 바꾸며 다른 backend 노드는 거부한다.
    #side(node) {
        if (node === this.#client) return 0;
        if (node === this.#pending) return 1;
        throw new Error('Editor 로컬 전송의 다른 연결 조회');
    }

    // 매 효과에서 현재 hooks를 읽고 close/free는 같은 살아 있는 세대의 Registry 장치를 호출한다.
    #wrappedHooks() {
        return {
            now: () => this.#hooks.now(),
            record: (node, bytes, length) => this.#hooks.record(node, bytes, length),
            terminate: (node) => this.#hooks.terminate(node),
            close: (node) => this.#releaseDevice(node, false),
            release: (node) => this.#releaseDevice(node, true),
        };
    }

    // observer가 이미 실제 반납한 같은 끝만 중복 호출을 생략한다. 다른 주소/살아 있는 토큰 누락은 오류이다.
    #releaseDevice(node, releasing) {
        const side = this.#side(node), token = this.#tokens[side];
        if (!this.#registry.owns(token)) {
            if (this.#alive[side]) throw new Error('살아 있는 Editor close/free의 현재 토큰 누락');
            return;
        }
        if (!this.#alive[side] || this.#registry.node(token) !== node) throw new Error('Editor close/free의 다른 세대/주소');
        if (releasing) this.#registry.release(token);
        else this.#registry.destroy(token);
    }

    // 같은 실제 노드에 외부 수명 효과와 내부 socket/큐/가상 송신·flush·수신을 묶는다.
    #track(node) {
        const side = this.#side(node);
        return this.#registry.track(node,
            () => { this.#hooks.close(node); this.#socketClosed(node); },
            () => { this.#hooks.release(node); this.#alive[side] = false; this.#queues[side] = []; },
            (packet) => { this.#sendPacket(node.sender | 0, packet, packet, node); },
            () => (this.#alive[side] && !this.#peerLost[side] ? 1 : 0),
            () => { node.flags |= BUFFERED; this.#outputs[side] = new Uint8Array(0); },
            () => this.#flushNode(node),
            () => this.#receiveNode(node));
    }

    // 004df2c0의 제자리 초기화와 서로 다른 두 시각 조회를 수행한다. 주소 배열의 물리도 보존한다.
    #initialize(node, sender) {
        Object.assign(node, { flags: 0, sender: 0, received: 0, heartbeat: 0, depth: 0, delayed: false });
        node.address.fill(0);
        node.received = this.#hooks.now();
        node.heartbeat = this.#hooks.now();
        node.sender = sender;
        node.flags = INITIAL;
        node.address[0] = 20;
        node.address[2] = this.#port >>> 8;
        node.address[3] = this.#port;
        node.address[16] = 0x0d;
        node.address[17] = 1;
    }

    // listener를 client9보다 먼저 초기화한다. 포트/현재 수명 관문 실패는 앞선 효과를 되돌리지 않는다.
    open(port) {
        if (!Number.isInteger(port) || port < 1 || port > 65535 || this.#listenerAlive || this.#alive.some(Boolean) || this.#polling || this.dispatch.registrations.connectionCallbackActive()) throw new Error('Editor 로컬 포트/새 listener·client 수명 계약 오류');
        this.#port = port;
        this.#accepted = false;
        this.#peerLost.fill(false);
        this.#queues = [[], []];
        this.#receiveBuffers = [new Uint8Array(4).fill(0xff), new Uint8Array(4).fill(0xff)];
        this.#listenerAlive = true;
        this.#initialize(this.#listener, 0);
        if (this.#registry.cleanup().transceivers[9]) throw new Error('Editor 실제 client9 중복 생성');
        this.#alive[0] = true;
        this.#initialize(this.#client, 9);
        this.#tokens[0] = this.#track(this.#client);
        this.#registry.register(9, this.#tokens[0]);
    }

    // 실제 close 뒤 상대 socket 상실과 읽을 수 없는 두 방향 잔여를 기록한다.
    #socketClosed(node) {
        const side = this.#side(node);
        if (side === 0) {
            if (this.#accepted && this.#alive[1]) this.#peerLost[1] = true;
        } else if (this.#alive[0]) this.#peerLost[0] = true;
        this.#outputs = [new Uint8Array(0), new Uint8Array(0)];
        this.#queues = [[], []];
    }

    // 읽기 전용 송신은 packetObserver가 선택되면 mutable this 부재를 거부한다.
    send(destination, packet) { return this.#sendPacket(destination, packet, null); }

    // 원시 작성기의 같은 mutable packet을 observer에 전달한 뒤 실제 선언 길이만 복제한다.
    sendMutable(destination, packet) { return this.#sendPacket(destination, packet, packet); }

    // 번호/Player→현재 끝→observer→생존/상대 소멸→현재 길이 복제→기록의 원문 순서이다.
    #sendPacket(destination, packet, writable, direct = null) {
        if (!direct && (!Number.isInteger(destination) || destination < -32 || destination > 21)) throw new RangeError('Editor 현재 transceiver 번호 범위');
        if (!direct && destination >= 1 && destination <= 8 && !packetPlayerActive(this.#players, this.#hooks.players, destination)) return false;
        const client = direct ? direct === this.#client : destination === 9;
        const pending = this.#alive[1] && (direct ? direct === this.#pending : destination === (this.#pending.sender | 0));
        if (!client && !pending) return false;
        const side = client ? 0 : 1, node = client ? this.#client : this.#pending;
        if (!this.#alive[side] || (node.flags & CLOSED)) return false;
        if (!(packet instanceof Uint8Array) || packet.length < 4) throw new RangeError('Editor 송신 실제 헤더4BYTE 부족');
        const registration = this.dispatch.registration(packet[1]).clone(), pin = registration.pin();
        try {
            if (registration.packetObserver && !writable?.length) throw new Error('Editor 송신의 실제 mutable observer this 없음');
            registration.notifyObserver(writable ?? new Uint8Array(0), 1);
            if ((!direct && this.connection(destination) !== node) || !this.#alive[side] || (node.flags & CLOSED)) return false;
            if (this.#peerLost[side]) { this.#terminated(node); return false; }
            const length = packet[2] | (packet[3] << 8);
            if (length < 4 || length > packet.length) throw new RangeError('Editor 송신 선언 길이의 실제 버퍼 부족');
            if (node.flags & BUFFERED) {
                const old = this.#outputs[side];
                if (old.length + length > OUTPUT_LIMIT) throw new RangeError('기존 Editor buffered 송신65535BYTE 물리 범위');
                const output = new Uint8Array(old.length + length);
                output.set(old); output.set(packet.subarray(0, length), old.length);
                this.#outputs[side] = output;
            } else this.#queues[1 - side].push(Uint8Array.from(packet.subarray(0, length)));
            if (this.#hooks.sent) this.#hooks.sent(node, packet, packet[2] | (packet[3] << 8));
            return true;
        } finally { pin.release(); }
    }

    // listener와 client가 살아 있고 signed pending 개수가31 미만일 때 실제 첫 빈칸만 수락한다.
    #accept() {
        if (!this.#listenerAlive || !this.#alive[0] || this.#accepted || !this.#registry.canAccept()) return;
        this.#accepted = true;
        this.#alive[1] = true;
        this.#initialize(this.#pending, 0);
        this.#tokens[1] = this.#track(this.#pending);
        this.#registry.accept(this.#tokens[1]);
    }

    // 현재 수신 버퍼의 protocol BYTE를 보존하고 type/length만 바꾼 합성 통지를 직접 분배한다.
    #notification(node, type) {
        const packet = this.#receiveBuffers[this.#side(node)];
        packet[1] = type; packet[2] = 4; packet[3] = 0;
        this.#dispatcher.dispatchFrame(node, packet.subarray(0, 4));
    }

    // 연결 중 비트를 먼저 비우고 type1 수신기가 있을 때만 통지한다. socket observer는 실행하지 않는다.
    #connected(node) {
        if (!(node.flags & CONNECTING) || this.#peerLost[this.#side(node)]) return;
        node.flags &= ~CONNECTING;
        if (this.dispatch.registration(1).receive) this.#notification(node, 1);
    }

    // 상대 소멸 통지는 기존 type2와 비트0x10으로 한 번만 분배한다. 상위의 자연 반환을 그대로 허용한다.
    #terminated(node) {
        if ((node.flags & 0x10) || !this.dispatch.registration(2).receive) return;
        node.flags |= 0x10;
        this.#notification(node, 2);
    }

    // 한 실제 큐에서만 프레임을 꺼낸다. invalid/분배 실패는 소비와 반복 중단을 구분한다.
    #receive(side) {
        const node = side === 0 ? this.#client : this.#pending;
        if (!this.#alive[side]) return transportPollResult();
        if (node.flags & CLOSED) {
            if (!node.depth) this.#retire(node);
            return transportPollResult();
        }
        this.#connected(node);
        if (!this.#alive[side] || (node.flags & CLOSED)) return transportPollResult();
        if (this.#peerLost[side]) { this.#terminated(node); return transportPollResult(); }
        if (!this.#queues[side].length) return transportPollResult();
        const packet = this.#queues[side].shift();
        this.#receiveBuffers[side] = packet;
        if (!this.dispatch.validate(packet)) return transportPollResult(true, false);
        const registration = this.dispatch.registration(packet[1]).clone(), pin = registration.pin();
        try {
            if (packet[1] !== 4) registration.notifyObserver(packet, 0);
            return transportPollResult(true, this.#dispatcher.dispatchFrame(node, packet));
        } finally { pin.release(); }
    }

    // 폴링 callback에서 중첩 외곽 Poll을 거부한다.
    beginPoll() { if (this.#polling) throw new Error('Editor 수신callback 안의 중첩 폴링 금지'); this.#polling = true; }

    // 전역 coordinator가 잡은 대여 안에서만 listener 수락을 실행한다.
    acceptPending() { if (!this.#polling) throw new Error('Editor accept의 Poll 대여 누락'); this.#accept(); }

    // 현재 자기 끝만 처리하고 다른 backend의 노드를 대신 분배하지 않는다.
    receiveOne(id) {
        if (!this.#polling) throw new Error('Editor per-ID 수신의 Poll 대여 누락');
        const node = this.connection(id);
        return node ? this.#receiveNode(node) : transportPollResult();
    }

    // 다른 Source의 직접 수신도 같은 재진입 guard를 빌리며 예외 뒤 이번 대여만 돌려준다.
    #receiveNode(node) {
        const side = this.#side(node), entered = !this.#polling;
        this.#polling = true;
        try { return this.#receive(side); } finally { if (entered) this.#polling = false; }
    }

    // 정상/예외에서 외곽 폴링 대여만 반납한다.
    endPoll() { this.#polling = false; }

    // pending은 각각 한 번, 정상 ID는 sentinel까지 반복하고 콜백 뒤 현재 표를 다시 읽는다.
    poll() {
        this.beginPoll();
        let count = 0;
        try {
            this.acceptPending();
            // 원문의 음수 현재 슬롯 순서를 사용한다.
            for (let id = -1; id > -PENDING_CONNECTION_SLOTS; id -= 1) if (this.receiveOne(id).consumed) count += 1;
            // 각 정상 현재 슬롯은 한 프레임이 다시 읽기를 허용할 때만 반복한다.
            for (let id = 0; id < TRANSCEIVER_SLOTS; id += 1) {
                // 같은 ID를 다시 조회하므로 콜백이 바꾼 세대를 다음 수신에 반영한다.
                for (;;) {
                    const result = this.receiveOne(id);
                    if (result.consumed) count += 1;
                    if (!result.again) break;
                }
            }
            return count;
        } finally { this.endPoll(); }
    }

    // 실제 현재 Registry 토큰과 자기 세대/존재가 같은 끝만 돌려준다.
    connection(id) {
        const token = currentTransportToken(this.#registry, id);
        if (token && this.#alive[0] && token === this.#tokens[0]) return this.#client;
        if (token && this.#alive[1] && token === this.#tokens[1]) return this.#pending;
        return null;
    }

    // depth0인 실제 끝만 기존 close→free 순서로 반납한다.
    #retire(node) {
        if (!this.#alive[this.#side(node)] || node.depth) return;
        const hooks = this.#wrappedHooks();
        hooks.close(node); hooks.release(node);
    }

    // 같은 현재 표의 Native 종료 부모를 사용한다. 수신 중에는 최외곽 복귀까지 반납이 미뤄진다.
    disconnect(id) { this.#registry.disconnect(id); }

    // listener만 실제 외부 장치에 반납하며 두 전송 끝은 대신 종료하지 않는다.
    closeListener() {
        if (!this.#listenerAlive) return;
        this.#listener.flags |= CLOSED;
        this.#hooks.close(this.#listener); this.#hooks.release(this.#listener);
        this.#listenerAlive = false;
    }

    // 자기 Source의 현재 양끝만 반납하고 공용 표에 남은 외부 Source는 보존한다.
    closeOwnedConnections() {
        // 정상 현재 슬롯 순서로 자기 끝만 닫는다.
        for (let id = 0; id < TRANSCEIVER_SLOTS; id += 1) if (this.connection(id)) this.#registry.disconnect(id);
        // 남은 자기 pending 끝만 원문 순서로 닫는다.
        for (let id = -1; id > -PENDING_CONNECTION_SLOTS; id -= 1) if (this.connection(id)) this.#registry.disconnect(id);
        this.closeListener();
    }

    // 같은 노드/큐를 보존하며 짧은 Runtime 장치를 현재 Client 장치 사본으로 교체한다.
    rebindHooks(hooks) { checkHooks(hooks); this.#hooks = { ...hooks }; }

    // 실제 현재 서버 모드에서 자기 accepted 끝을 owner1..8로 재배치하고 buffered를 켠다.
    assignConnection(pending, owner) {
        if (!this.#server() || pending >= 0 || owner < 1 || owner > 8 || this.connection(pending) !== this.#pending) throw new Error('기존 Editor Source의 실제 pending 재배치 계약 오류');
        this.#registry.assign(pending, owner, this.#server() ? 1 : 0, (token) => {
            if (token !== this.#tokens[1]) throw new Error('기존 Editor 재배치의 다른 buffered 노드');
            this.#pending.flags |= BUFFERED; this.#outputs[1] = new Uint8Array(0);
        });
    }

    // 정상 ID의 실제 자기 끝에만 flush한다.
    flushOne(id) {
        if (!Number.isInteger(id) || id < 0 || id >= TRANSCEIVER_SLOTS) throw new RangeError('기존 Editor Source flush 정상 ID 범위');
        const node = this.connection(id);
        if (node) this.#flushNode(node);
    }

    // 가상 this의 아직 확정하지 않은 누적을 type4로 복제하고 반대 큐에 공개한다. 동기 수신하지 않는다.
    #flushNode(node) {
        if (node.flags & CLOSED) return;
        const side = this.#side(node), output = this.#outputs[side];
        if (!output.length) return;
        const frame = new Uint8Array(output.length + 4).fill(0xff);
        frame[1] = 4; frame[2] = frame.length; frame[3] = frame.length >>> 8;
        frame.set(output, 4);
        this.#outputs[side] = new Uint8Array(0);
        this.#queues[1 - side].push(frame);
    }

    // 대기/반납 중에도 같은 세 고정 물리 주소만 소유한다.
    ownsConnection(node) { return node === this.#listener || node === this.#client || node === this.#pending; }

    // 로그인/건설/편집 명령이 공유하는 같은 실제 분배기를 빌린다.
    get dispatch() { return this.#dispatcher.dispatch; }
    // 복사하지 않은 현재 Player9의 물리를 빌린다.
    get players() { return this.#players; }
    // 생성/재배치/반납이 공유하는 실제 Client 등록소를 빌린다.
    get registry() { return this.#registry; }
    // 별도 listener의 고정 필드를 읽으며 접속을 만들지 않는다.
    get listener() { return this.#listener; }
    // client9의 고정 필드를 빌린다. 반납 뒤 조회도 송신 권한을 만들지 않는다.
    get client() { return this.#client; }
    // 현재 음수/owner 재배치와 무관한 accepted 끝의 고정 주소를 빌린다.
    get pending() { return this.#pending; }
    // client 끝의 현재 실제 존재만 읽는다.
    get clientAlive() { return this.#alive[0]; }
    // 수락 끝의 현재 실제 존재만 읽는다.
    get pendingAlive() { return this.#alive[1]; }
    // 새 수락을 제공하는 listener의 현재 존재만 읽는다.
    get listenerAlive() { return this.#listenerAlive; }
    // open에 사용한 실제 포트 입력을 읽는다.
    get port() { return this.#port; }
    // 아직 수신하지 않은 두 방향의 완성 프레임 수만 읽는다. buffered 미확정 바이트는 제외한다.
    get queuedFrames() { return this.#queues[0].length + this.#queues[1].length; }
}
