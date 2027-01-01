// CPP MissionNetwork.h의 다섯 실제 소유 참조와 Composite 생성자의 인계 검사를 제공한다.
import {LocalTcpTransport} from './local-tcp-transport.js';
import {LocalUdpTransport} from './local-udp-transport.js';
import {EditorLocalTransport} from '../../../webpj/www/editor/editor-local-transport.js';
// 실제 TCP/UDP/전체 메타 owner를 인계받을 수 있는 원문 역할이다.
const LAN_ROLES=new Set(['LanHost','LanClient']);

// 값 사본/재접속 없이 같은 owner를 보관한다. 빈 묶음은 새 backend 생성 경로이며 이 클래스가 소켓을 만들지 않는다.
export class MissionNetwork {
    tcp=null; // 현재9/10/11·pending/listener를 보유하는 같은 실제 TCP owner다.
    udp=null; // 현재12의 같은 실제 데이터그램 owner다.
    lifetime=null; // 기존 메타 수신 callback의 전체 장기 owner를 함께 보유한다.
    composite=null; // 재진입할 때 같은 내부 끝/조정자를 보유한다.
    editor=null; // 있는 경우 기존 unbuffered9/pending의 실제 Editor owner다.
    // 사용: new MissionNetwork({tcp,udp,lifetime,composite,editor}). 복제도 다섯 참조만 복사하고 기존 객체를 폐기하지 않는다.
    constructor({tcp=null,udp=null,lifetime=null,composite=null,editor=null}={}) { this.tcp=tcp;this.udp=udp;this.lifetime=lifetime;this.composite=composite;this.editor=editor; }
}

// CPP Composite 생성자의 인계 분기만 실행한다. 소비자는 먼저 TCP 또는 Editor의 같은 등록표를 선택해 전달한다.
// 현재 TCP→UDP→Editor 순서로 hooks를 바꾸며 실제 Node/Registry/token/주소/depth/지연 큐는 만들거나 지우지 않는다.
export function bindInheritedMissionNetwork(source,role,registry,registrations,hooks) {
    const network=source instanceof MissionNetwork?source:new MissionNetwork(source);
    if(network.tcp||network.udp||network.lifetime){
        if(!(network.tcp instanceof LocalTcpTransport)||!(network.udp instanceof LocalUdpTransport)||!network.lifetime||!LAN_ROLES.has(role)||network.tcp.registry!==registry||network.udp.registry!==registry||network.tcp.dispatch.registrations!==registrations||network.udp.dispatch.registrations!==registrations)throw new TypeError('인계한 실제 TCP/UDP/두 표/전체 owner 불일치');
        network.tcp.rebindHooks(hooks);network.udp.rebindHooks(hooks);
    }
    if(network.editor){if(!(network.editor instanceof EditorLocalTransport)||network.editor.registry!==registry||network.editor.dispatch.registrations!==registrations)throw new TypeError('기존 Editor device의 실제 표/Registry 불일치');network.editor.rebindHooks(hooks);}
    return network;
}

// CPP SharesNetwork의 현재 coordinator/네 owner 정체성과 같은 실제 두 표를 확인한다. 주소/phase로 소유자를 추정하지 않는다.
export function sharesMissionNetwork(current,candidate,registry,registrations,composite) {
    if(!current||!candidate)return false;current=current instanceof MissionNetwork?current:new MissionNetwork(current);candidate=candidate instanceof MissionNetwork?candidate:new MissionNetwork(candidate);if(candidate.composite&&candidate.composite!==composite)return false;if(!candidate.composite&&!candidate.tcp&&!candidate.udp&&!candidate.lifetime&&!candidate.editor)return false;
    return current.tcp===candidate.tcp&&current.udp===candidate.udp&&current.lifetime===candidate.lifetime&&current.editor===candidate.editor&&(!current.tcp||(current.tcp.registry===registry&&current.tcp.dispatch.registrations===registrations))&&(!current.udp||(current.udp.registry===registry&&current.udp.dispatch.registrations===registrations));
}
