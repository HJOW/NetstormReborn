// R의 전역 패킷 초기화·원문104개 observer/version 등록을 같은 실제 표에 연결한다. 근거: cpppj/src/root/PacketRegistration.cpp.
import {RootTransceiverCallGuard} from './transceiver-internals.js';
import {observeRootPacketFields} from './packet-observers.js';

// 원문의 실제 등록 순서다. 83은 수신 전용이어서 들어 있지 않으며7f/80은 마지막 순회에서 은퇴한다.
const OBSERVER_TYPES=Object.freeze([
    0x0b,0x0c,0x0f,0x10,0x11,0x12,0x16,0x17,0x1a,0x1b,0x1c,0x1d,0x1e,0x1f,0x20,0x88,
    0x21,0x22,0x23,0x24,0x25,0x26,0x27,0x28,0x29,0x2a,0x2b,0x2c,0x2d,0x2e,0x2f,0x30,
    0x31,0x32,0x33,0x34,0x35,0x37,0x38,0x39,0x3a,0x3b,0x3c,0x3d,0x3e,0x3f,0x40,0x87,
    0x86,0x41,0x42,0x4a,0x4b,0x4d,0x4f,0x50,0x51,0x52,0x53,0x54,0x55,0x56,0x57,0x58,
    0x5a,0x5b,0x5c,0x5f,0x60,0x61,0x62,0x63,0x64,0x65,0x66,0x67,0x85,0x68,0x69,0x6a,
    0x6b,0x6c,0x6d,0x6e,0x6f,0x70,0x71,0x72,0x73,0x74,0x75,0x76,0x77,0x78,0x79,0x7a,
    0x7b,0x7c,0x7d,0x7e,0x7f,0x80,0x81,0x84,
]);
// 실제 NULL과 비NULL 빈 함수를 구별한다. 목록에 없는 빈 관찰기도 함수가 있으면 실제 등록한다.
const NULL_OBSERVERS=new Set([0x37,0x38,0x39,0x3a,0x3b,0x3c,0x6a,0x73,0x74]);

// 선택된 실제 module의 등록 메서드만 호출한다. 비어 있는 수신 부모를 성공으로 처리하지 않는다.
async function install(target,method,name) { if(typeof target?.[method]!=='function')throw new Error('R 패킷 초기화의 실제 수신 부모 미연결:'+name);await target[method](); }

// 함수/버전만 초기화하고 길이/entry 정체성은 유지한다. 모든 실제 수신 부모는 이 표보다 오래 살아야 한다.
export async function initializeRootPackets(transport,control,directory,login,routing,challenges) {
    if(transport.callbacksActive())throw new Error('R 전송 콜백 안에서 전역 패킷 초기화 금지');const guard=new RootTransceiverCallGuard(transport);
    try{
        const dispatch=transport.packetHandlers();dispatch.registrations.resetCallbacks();await install(control,'install','control');await install(directory,'install','directory');await install(login,'install','login');await install(routing,'install','routing');await install(challenges,'installPacketObservers','challenges');
        // 원문 순서의 현재 슬롯만 등록하며 폐기된 외부 유효성 검증의 observer/version은0을 유지한다.
        for(const type of OBSERVER_TYPES){
            if(type===0x7f||type===0x80)continue;
            if(NULL_OBSERVERS.has(type))dispatch.observe(type,null);else dispatch.observePacket(type,(packet,sending)=>observeRootPacketFields(type,packet,sending,transport.lifecycle().assertion));
            dispatch.version(type,1,0);
        }
        transport.installTerminationReceiver();
    }finally{guard.release();}
}
