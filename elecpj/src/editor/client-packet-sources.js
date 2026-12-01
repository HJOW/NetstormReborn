// CPP ClientPacketSources의 실제 Editor 경로와 weak 배송 수명을 보관한다. Meta/Composite 공개는 실제 LAN 장치 이식 뒤 확장한다.
import { RawConnectionRegistry } from '../../../webpj/www/core/raw-connection-registry.js';
import { EditorLocalTransport } from './editor-local-transport.js';

// Client 연결표마다 같은 경로 장부 하나를 빌리며 연결표/장치 자체를 강하게 되참조하지 않는다.
const CLIENT_SOURCES = new WeakMap();
// NativeBattleSource의 값형 빈 network다. 반환 때마다 새 그릇을 만들며 실제 장치는 복사하지 않는다.
function emptyNetwork() { return { tcp: null, udp: null, lifetime: null, composite: null, editor: null }; }
// nullptr는 그대로 두고 실제 객체의 약한 동일성만 보관한다.
function weak(value) { return value === null || value === undefined ? null : new WeakRef(value); }
// 만료한 약한 포인터는 nullptr로 복구한다.
function lock(value) { return value?.deref() ?? null; }

// next7 등 대기 기간에는 Source를 소유하지 않고 Lock 배송 구간에만 실제 장치를 복구한다.
export class WeakNativeBattleSource {
    // 원래 실제 network 다섯 owner·선택적 Meta·배송 device의 weak 정체성이다.
    #network; #meta; #device;
    // 복사한 그릇의 후속 변경은 이미 기억한 실제 owner 정체성을 바꾸지 않는다.
    constructor(source) {
        this.#network = Object.fromEntries(Object.keys(emptyNetwork()).map((key) => [key, weak(source.network?.[key])]));
        this.#meta = weak(source.meta); this.#device = weak(source.device);
    }
    // device가 만료했으면 별도 가짜 Source 없이 빈 원문 값을 반환한다.
    lock() {
        const device = lock(this.#device);
        if (!device) return { network: emptyNetwork(), meta: null, device: null };
        return { network: Object.fromEntries(Object.entries(this.#network).map(([key, value]) => [key, lock(value)])), meta: lock(this.#meta), device };
    }
}

// 실제 node 주소를 숫자 ID/phase와 구별해 같은 현재 Source만 배송한다.
export class ClientPacketSources {
    // 실제 Editor device의 약한 경로이며 마지막 공개가 먼저 선택된다.
    #routes = [];
    // 실제 장치를 만들거나 열지 않고 만료한 약한 장부만 버린 뒤 새 경로를 추가한다.
    publishEditor(source) {
        if (!(source instanceof EditorLocalTransport)) throw new TypeError('실제 Editor Source 공개 누락');
        this.#routes = this.#routes.filter((route) => route.deref());
        this.#routes.push(new WeakRef(source));
    }
    // 현재 node를 실제로 소유한 가장 최근 경로만 강하게 돌려준다. 닫힌 같은 node도 실제 주소 판정은 보존한다.
    resolve(connection) {
        // 뒤에서 앞으로 현재 실제 장치의 동일 node 판정만 실행한다.
        for (let index = this.#routes.length - 1; index >= 0; index -= 1) {
            const current = this.#routes[index].deref();
            if (current?.ownsConnection(connection)) return { network: { ...emptyNetwork(), editor: current }, meta: null, device: current };
        }
        return null;
    }
    // App 최종 종료 전용이다. 전체 State cleanup의 Node 정리에는 listener/경로 반납을 섞지 않는다.
    shutdown(closeNodes) {
        if (typeof closeNodes !== 'function') throw new TypeError('App 최종 Node 정리 장치 없음');
        const owners = this.#routes.map((route) => route.deref()); // 같은 실제 장치만 동기 종료 구간까지 보유한다.
        closeNodes();
        // Node 정리 뒤에도 같은 모든 실제 Source를 보유한 채 listener를 순서대로 닫는다.
        for (const owner of owners) owner?.closeListener();
        this.#routes = [];
    }
}

// WWW ClientConnectionGlobals를 바꾸지 않고 Electron Client 수명의 같은 경로 장부를 제공한다.
export function clientPacketSources(registry) {
    if (!(registry instanceof RawConnectionRegistry)) throw new TypeError('실제 Client 연결표의 packet-source 장부 필요');
    let sources = CLIENT_SOURCES.get(registry);
    if (!sources) { sources = new ClientPacketSources(); CLIENT_SOURCES.set(registry, sources); }
    return sources;
}
