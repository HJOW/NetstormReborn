// Node의 실제 UDP 송신/파일 작업을 await하는 Root 전용 분배 입구다. 웹의 동기 분배기/등록표는 그대로 재사용한다.
// 근거: cpppj o/RawPacketDispatch.cpp·RawPacketFrame.cpp. 같은 callback/핀/깊이는 await가 끝날 때까지 보유한다.
import {rootPacketLength} from './transceiver-internals.js';

// 현재 receiver를 한 번 선택하고 callback이 끝날 때까지 같은 연결 깊이/등록 핀을 보유한다.
export async function deliverRootPacketReceiver(dispatch,type,connection,packet) {
    const entry=dispatch.registrations.entry(type);if(!entry.receive&&!entry.directReceive)return 0;if(connection.delayed)throw new Error('R 지연 표시 연결의 실제 FIFO 미연결');const pin=entry.pin();
    try{const receive=entry.receive;if(!receive)return 0;connection.depth++;try{await receive(connection.sender,connection,packet);}finally{connection.depth--;}}finally{pin.release();}return 0;
}

// 단일 패킷의 버전→현재 시각/기록→현재 receiver→최종 소멸 순서다. 단일에서는 observer를 추가 호출하지 않는다.
export async function dispatchRootSinglePacket(dispatch,connection,packet) {
    if(connection.flags&0x40)return false;if(!dispatch.validate(packet))return true;const type=packet[1];if(type===4)throw new Error('R 단일 분배의 집합 패킷은 프레임 부모 필요');
    const incoming=packet[0]&0x7f,entry=dispatch.registrations.entry(type),hooks=dispatch.hooks;
    if(incoming!==entry.version){const lower=incoming<entry.version;if(entry.mismatch&(lower?8:4)){await hooks.terminate(connection);return false;}if(entry.mismatch&(lower?2:1))return true;}
    const pin=entry.pin();
    try{
        const now=hooks.now();if(type===6)connection.heartbeat=now;else connection.received=now;if(type>9)await hooks.record(connection,packet,rootPacketLength(packet));
        await deliverRootPacketReceiver(dispatch,type,connection,packet);
        if(!connection.depth&&(connection.flags&0x40)){await hooks.close(connection);await hooks.release(connection);return false;}return true;
    }finally{pin.release();}
}

// 단일/집합의 실제 현재 버퍼를 순서대로 분배한다. 집합은 매 내부 패킷을 기록하고 버전 검사 앞에서 시각을 쓴다.
export async function dispatchRootPacketFrame(dispatch,connection,frame,hooks=dispatch.hooks) {
    if(frame.length>=4&&(frame[1]===0x7f||frame[1]===0x80))return !(connection.flags&0x40);
    if(frame.length<4||frame[1]!==4)return dispatchRootSinglePacket(dispatch,connection,frame);if(connection.flags&0x40)return false;
    const total=rootPacketLength(frame);let cursor=4;if(total>frame.length){await hooks.terminate(connection);return false;}
    // 원문 집합의 선언 접두만 순회하며 현재 receiver/observer는 각 기록 callback 뒤에 다시 읽는다.
    while(cursor<total){
        if(total-cursor<4){await hooks.terminate(connection);return false;}const length=frame[cursor+2]|(frame[cursor+3]<<8);if(!length||length>total-cursor){await hooks.terminate(connection);return false;}
        const packet=frame.subarray(cursor,cursor+length);cursor+=length;if(!dispatch.validate(packet)||packet[1]===0x7f||packet[1]===0x80)continue;if(packet[1]===4)throw new Error('R 공통 중첩 집합 패킷 미복원');
        const type=packet[1],now=hooks.now();if(type===6)connection.heartbeat=now;else connection.received=now;const entry=dispatch.registration(type),incoming=packet[0]&0x7f;
        if(incoming!==entry.version){const lower=incoming<entry.version;if(entry.mismatch&(lower?8:4)){await hooks.terminate(connection);return false;}if(entry.mismatch&(lower?2:1))continue;}
        const pin=entry.pin();
        try{await hooks.record(connection,packet,length);dispatch.registration(type).notifyObserver(packet,0);await deliverRootPacketReceiver(dispatch,type,connection,packet);}finally{pin.release();}
    }
    if(cursor!==total){await hooks.terminate(connection);return false;}if(!connection.depth&&(connection.flags&0x40)){await hooks.close(connection);await hooks.release(connection);return false;}return true;
}

// 검증/기록/깊이를 추가하지 않는 실제 직접 호출이다. NULL 연결을 지원하는 등록만 NULL을 받는다.
export async function invokeRootPacketDirect(dispatch,type,sender,connection,packet) {
    if(!Number.isInteger(type)||type<1||type>dispatch.registrations.lastType)throw new RangeError('R 패킷 직접 등록 타입 범위');const entry=dispatch.registrations.entry(type);if(!entry.receive&&!entry.directReceive)return;const pin=entry.pin();
    try{const direct=entry.directReceive;if(direct){await direct(sender,connection,packet);return;}const receive=entry.receive;if(!connection)throw new TypeError('R NULL 연결을 지원하지 않는 일반 직접 호출');if(receive)await receive(sender,connection,packet);}finally{pin.release();}
}
