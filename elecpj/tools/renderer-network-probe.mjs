// 실제 앱 검사에서 제품과 같은 브라우저 네트워크 모듈을 하나의 ES 모듈로 묶는 진입점이다.
export {LanSocketPort} from '../src/network/lan-socket-port.js';
export {LocalUdpTransport} from '../src/network/local-udp-transport.js';
export {createMetaConnectionProbe} from './renderer-meta-probe.mjs'; // 실제 앱에서 같은 제품 Meta Runtime/고정 파일 통로를 검사한다.
export {ClientPacketRecord} from '../src/network/client-packet-record.js'; // 실제 앱 프레임/보호 FILE의 원문 기록을 검증한다.
