// R 전송의 고정 노드/외곽 대여와 실제 헤더·폐기 검증 정책이다. 근거: cpppj/src/root/TransceiverInternals.h.
import {PacketConnection} from '../../../webpj/www/core/raw-packet-dispatch.js';

// 선택된 실제 전송 callback만 요구한다. 호출하지 않은 장치의 부재는 선행 오류로 만들지 않는다.
export function needRootTransceiver(device) { if(typeof device!=='function')throw new Error('R transceiver 실제 장치 미연결');return device; }
// 패킷 선언 WORD는 실제 최소4BYTE 헤더가 있을 때만 읽는다.
export function rootPacketLength(bytes) { if(!(bytes instanceof Uint8Array)||bytes.length<4)throw new RangeError('R 패킷 헤더 물리 범위');return bytes[2]|(bytes[3]<<8); }
// 현재 BYTE0과 후행 버퍼를 보존하고 타입/WORD 길이만 쓴다.
export function writeRootPacketHeader(bytes,type,length) {
    if(!(bytes instanceof Uint8Array)||bytes.length<4||!Number.isInteger(length)||length<0||length>65535)throw new RangeError('R 패킷 헤더 쓰기 범위');bytes[1]=type;bytes[2]=length;bytes[3]=length>>>8;
}
// 단일/집합 내부의 폐기7f/80을 실제 송수신 전에 거른다. 중첩 집합/손상 물리는 정상 패킷으로 만들지 않는다.
export function retiredRootPacket(packet) {
    if(!(packet instanceof Uint8Array)||packet.length<4)throw new RangeError('R 검증 정책 헤더 범위');if(packet[1]===0x7f||packet[1]===0x80)return true;if(packet[1]!==4)return false;
    const total=rootPacketLength(packet);if(total<4||total>packet.length)throw new RangeError('R 집합 송신 길이 범위');
    // 실제 선언된 집합 접두의 각 내부 패킷만 순회한다. 후행 저장소는 해석하지 않는다.
    for(let at=4;at<total;){
        if(total-at<4)throw new RangeError('R 집합 내부 헤더 범위');const length=rootPacketLength(packet.subarray(at));if(length<4||length>total-at)throw new RangeError('R 집합 내부 길이 범위');
        if(packet[at+1]===0x7f||packet[at+1]===0x80)return true;if(packet[at+1]===4)throw new Error('R 중첩 집합 미복원');at+=length;
    }
    return false;
}

// Node 수명이 패킷/OS 자원과 독립된 고정 객체다. 실제 socket/할당·등록은 다음 Transport owner가 수행한다.
export class RootTransceiverNode {
    // 같은 현재 분배 연결과 실제 OS 장치의 독립 owner 참조다.
    connection=new PacketConnection();socket=null;
    // 최초 ff 초기화와 쓰기 재할당은 실제 Adopt/Send 단계에서 수행한다. 읽기 물리는 함께 바꾸지 않는다.
    input=new Uint8Array();write=new Uint8Array();
    // 숫자 토큰·공유 논리 크기·수락 물리 크기·현재 timeout 예외 DWORD다.
    token=0;bufferSize=0;acceptedCapacity=0;noMainTimeout=0;
    // 현재 수신 부분 길이·예약 헤더 뒤 offset·확정 집합 경계와 최초 signed 송신 한계다.
    received=0;cursor=4;aggregate=0;writeLimit=100000;
    // 가상 수신 종류와 소멸 중/소멸 완료/최외곽 수거 대기를 구별한다.
    listener=false;destroying=false;destroyed=false;retired=false;
}

// 실제 Transport owner의 대여 수를 올리고 최외곽 복귀에서만 그 owner의 현재 retired 노드를 수거한다.
export class RootTransceiverCallGuard {
    // 한 번 반납한 대여를 다시 감소시키지 않는 현재 owner 참조다.
    #owner;
    // owner는 같은 activeCalls와 collect()를 가진 실제 장기 전송 객체다. 생성 시 수거하지 않는다.
    constructor(owner) { if(!Number.isSafeInteger(owner?.activeCalls)||owner.activeCalls<0||typeof owner.collect!=='function')throw new TypeError('R 실제 전송 대여 owner 필요');this.#owner=owner;owner.activeCalls++; }
    // 동기 반환형을 유지하되 선택된 Promise의 정상/실패 완료까지 같은 대여를 보유한다.
    run(callback) { try{const value=callback();if(value&&typeof value.then==='function')return Promise.resolve(value).finally(()=>this.release());this.release();return value;}catch(error){this.release();throw error;} }
    // 정상/예외/await 복귀의 finally에서 호출한다. 중첩 대여가 남으면 물리를 유지한다.
    release() { const owner=this.#owner;if(!owner)return;this.#owner=null;if(!--owner.activeCalls)owner.collect(); }
}
