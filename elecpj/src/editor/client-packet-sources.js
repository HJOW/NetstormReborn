// CPP ClientPacketSources의 실제 Editor/Meta/Composite 경로와 weak 배송 수명을 보관한다.
import { RawConnectionRegistry } from '../../../webpj/www/core/raw-connection-registry.js';
import { EditorLocalTransport } from './editor-local-transport.js';

// 종류별 실제 전송 형식이다. LAN 형식은 그 모듈이 적재될 때 스스로 등록하므로 이 파일은 LAN을 import하지 않는다. (2027-01-01 E3088 WB-CMAP-1)
const SOURCE_TYPES = new Map();
// 전송 형식 하나를 종류 이름으로 등록한다. 사용: 형식을 정의한 모듈 끝에서 registerPacketSourceType('meta', MetaConnectionRuntime). 같은 종류를 다른 형식으로 바꾸지 않는다. (2027-01-01 E3088 WB-CMAP-1)
export function registerPacketSourceType(kind, type) {
    if (typeof kind !== 'string' || typeof type !== 'function') throw new TypeError('전송 출처 형식 등록 계약');
    if (SOURCE_TYPES.has(kind) && SOURCE_TYPES.get(kind) !== type) throw new Error('이미 등록한 전송 출처 형식:' + kind);
    SOURCE_TYPES.set(kind, type);
}
// 등록한 실제 형식의 객체인지 본다. 등록하지 않은 종류는 어떤 객체도 받지 않는다.
function isSource(kind, source) { const type = SOURCE_TYPES.get(kind); return type !== undefined && source instanceof type; }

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
    // 실제 device의 약한 경로와 종류이며 마지막 공개가 먼저 선택된다.
    #routes = [];
    // 장치의 강한 참조를 closure에 저장하지 않고 만료한 주소 검색만 정리한다.
    #add(source,kind) { this.#routes=this.#routes.filter((route)=>route.device.deref());this.#routes.push({device:new WeakRef(source),kind}); }
    // 실제 장치를 만들거나 열지 않고 만료한 약한 장부만 버린 뒤 새 경로를 추가한다.
    publishEditor(source) {
        if (!(source instanceof EditorLocalTransport)) throw new TypeError('실제 Editor Source 공개 누락');
        this.#add(source,'editor');
    }
    // 사용: 실제 Runtime 생성 완료 뒤 공개한다. 현재 World/phase나 접속 성공 상태를 요구하지 않는다.
    publishMeta(source) { if(!isSource('meta',source))throw new TypeError('실제 Meta Source 공개 누락');this.#add(source,'meta'); }
    // 사용: 실제 인계 coordinator를 공개해 같은 Meta node도 최신 Composite 경로로 배송한다.
    publishComposite(source) { if(!isSource('composite',source))throw new TypeError('실제 Composite Source 공개 누락');this.#add(source,'composite'); }
    // 현재 node를 실제로 소유한 가장 최근 경로만 강하게 돌려준다. 닫힌 같은 node도 실제 주소 판정은 보존한다.
    resolve(connection) {
        // 뒤에서 앞으로 현재 실제 장치의 동일 node 판정만 실행한다.
        for (let index = this.#routes.length - 1; index >= 0; index -= 1) {
            const route=this.#routes[index],current=route.device.deref();
            if(current?.ownsConnection(connection)) {
                if(route.kind==='editor')return { network: { ...emptyNetwork(), editor: current }, meta: null, device: current };
                return {network:current.sharedNetwork(),meta:route.kind==='meta'?current:current.metaSource(),device:current};
            }
        }
        return null;
    }
    // App 최종 종료 전용이다. 전체 State cleanup의 Node 정리에는 listener/경로 반납을 섞지 않는다.
    shutdown(closeNodes) {
        if (typeof closeNodes !== 'function') throw new TypeError('App 최종 Node 정리 장치 없음');
        const owners = this.#routes.map((route) => ({owner:route.device.deref(),kind:route.kind})); // 같은 실제 장치만 동기 종료 구간까지 보유한다.
        closeNodes();
        // Node 정리 뒤에도 같은 모든 실제 Source를 보유한 채 listener를 순서대로 닫는다.
        for (const {owner,kind} of owners) {
            if(!owner)continue;
            if(kind==='editor')owner.closeListener();
            else if(kind==='composite')owner.closeRoom();
            else { const network=owner.sharedNetwork();network.tcp.closeAll();network.udp.close(); }
        } // 최종 OS 완료 대기는 실제 source.dispose가 맡으며 여기서는 Native 동기 정리 순서를 지킨다.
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
