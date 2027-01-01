// 웹 연결표의 동일 물리를 확장해 Electron Client 수명에 실제 실행 장부·지연·Source 경로를 보유한다.
import {ClientConnectionGlobals} from '../../../webpj/www/core/client-connection-globals.js';
import {clientPacketSources} from '../../../webpj/www/editor/client-packet-sources.js';
import {PacketExecutionLedger} from './packet-execution-ledger.js';
import {PacketDelayGlobals} from './raw-packet-delay.js';
// 사용: new ClientLanConnectionGlobals(local). 실제 같은 local 동기화 칸을 빌리며 생성은 소켓/난수를 소비하지 않는다.
export class ClientLanConnectionGlobals extends ClientConnectionGlobals {
    #execution=new PacketExecutionLedger();#delay=null; // 장부는 최초 구성하고 지연 분포만 첫 조회 때 준비한다.
    // 원문 인자 없는 독립 연결표와 명시 local 검증 계약을 그대로 보존한다.
    constructor(...args) { super(...args); }
    // 같은 현재 장부이며 Session/World 교체·조회·종료가 누계를 초기화하지 않는다.
    executionLedger() { return this.#execution; }
    // 같은 지연 분포/시계/CRT owner를 반환하고 조회에서 큐/소켓/난수를 만들지 않는다.
    packetDelays() { return this.#delay??=new PacketDelayGlobals(); }
    // 같은 연결표의 weak 실제 경로만 조회하고 Meta/Composite/Editor를 생성하지 않는다.
    packetSources() { return clientPacketSources(this); }
    // 실제 Source들을 pin한 동기 구간에서 Native Node→listener 순서로 닫는다. 최종 OS 완료는 각 owner 반납에서 기다린다.
    shutdownDevices() { this.packetSources().shutdown(()=>super.shutdownDevices()); }
}
