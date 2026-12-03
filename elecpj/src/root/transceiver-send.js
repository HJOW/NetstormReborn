// R의 직접/집합 송신·부분 flush와 현재 기록을 같은 고정 Node에 연결한다. 근거: cpppj/src/root/TransceiverSend.cpp.
import {RootTransceiverCallGuard,rootPacketLength,writeRootPacketHeader,retiredRootPacket,needRootTransceiver as need} from './transceiver-internals.js';
import {emitRootTransceiverControl} from './transceiver-receive.js';
import {continueRootOperation} from './async-lifetime.js';

// 실제 TCP 쓰기는 동기로 확정하고 선택된 종료 callback만 완료를 기다린다. 수락한 접두만 이동한다.
export function flushRootTransceiverNode(owner,node) {
    if(!(node.connection.flags&2))return;if(node.aggregate>node.cursor)throw new RangeError('R flush 실제 버퍼 포인터 범위');const aggregateLength=node.cursor-node.aggregate;
    if(aggregateLength>4){if(node.cursor>node.write.length)throw new RangeError('R flush 확정 본문 물리 범위');writeRootPacketHeader(node.write.subarray(node.aggregate),4,aggregateLength);node.aggregate=node.cursor;node.cursor+=4;}
    if(node.cursor<4||aggregateLength<4)throw new RangeError('R flush 예약 헤더 범위');const length=node.cursor-4;if(length>node.write.length)throw new RangeError('R flush 실제 송신 물리 범위');
    if(node.writeLimit&&(length|0)>node.writeLimit)return owner._emit(node,2);
    if(length>4){
        const written=node.socket.send(node.write.subarray(0,length));if(written<0){need(owner._hooks.log)(0,'flush overflow from R transceiver\n');return owner._emit(node,2);}
        if(written>0&&written<length){if(written>node.aggregate)throw new RangeError('R 부분 송신 집합 포인터 범위');node.write.copyWithin(0,written,node.aggregate);}
        if(written>node.aggregate||written>node.cursor)throw new RangeError('R 실제 송신 반환 길이 범위');node.cursor-=written;node.aggregate-=written;
    }
}

// 같은 외곽 대여에서 실제 현재 Node를 flush한다. callback이 닫은 물리는 마지막 복귀까지 유지한다.
export function flushRootTransceiver(owner,token) { return new RootTransceiverCallGuard(owner).run(()=>flushRootTransceiverNode(owner,owner._get(token))); }

// 켜기는 이미 켜져 있어도 offset4/0을 다시 쓴다. 끄기는 먼저 실제 flush/현재 경계 진단을 실행한다.
export function setRootTransceiverBuffered(owner,token,enabled) {
    return new RootTransceiverCallGuard(owner).run(()=>{
        const node=owner._get(token);if(!(node.socket.flags()&0x418))need(owner._hooks.assertion)('getFlags() & zoCONNBASED','c:\\ns\\zacket\\zacket.cpp',1139);
        if(enabled){node.connection.flags=(node.connection.flags|2)>>>0;node.aggregate=0;node.cursor=4;}
        else return continueRootOperation(flushRootTransceiverNode(owner,node),()=>{if(node.retired||node.destroyed)return;if(node.aggregate)need(owner._hooks.assertion)('startOfCurrentBufferedPacket == writeBuffer','c:\\ns\\zacket\\zacket.cpp',1147);node.connection.flags=(node.connection.flags&~2)>>>0;});
    });
}

// 현재 observer/헤더를 거쳐 직접 또는 집합으로 쓰고 현재 기록을 남긴다. 목적지는 await 전에20BYTE로 복사한다.
export async function sendRootTransceiver(owner,token,packet,destination=null) {
    const guard=new RootTransceiverCallGuard(owner);
    try{
        let address=null;if(destination!==null){if(!(destination instanceof Uint8Array)||destination.length!==20)throw new RangeError('R 송신의 실제20BYTE 목적지');address=destination.slice();}
        const node=owner._get(token);if(retiredRootPacket(packet))return;
        if(address&&!(node.socket.flags()&0x220))need(owner._hooks.assertion)('getFlags() & zoDGRAMBASED','c:\\ns\\zacket\\zacket.cpp',1032);
        owner.packetHandlers().registration(packet[1]).notifyObserver(packet,1);if(node.retired||node.destroyed)return;const length=rootPacketLength(packet);if(length>packet.length)throw new RangeError('R 송신 선언/물리 길이 범위');
        if(address){
            const written=await node.socket.sendTo(packet.subarray(0,length),address);
            if(node.retired||node.destroyed)return; // 실제 비동기 송신 완료가 이미 반납한 Node에 늦은 통지/기록을 만들지 않는다.
            if(written<length)await emitRootTransceiverControl(owner,node,2);if(node.retired||node.destroyed)return;
        }else if(!(node.connection.flags&2)){
            if(node.socket.send(packet.subarray(0,length))<length){need(owner._hooks.log)(0,'write buffer underflow from R transceiver\n');await emitRootTransceiverControl(owner,node,2);return;}
        }else{
            if(node.cursor+length>65535)await flushRootTransceiverNode(owner,node);if(node.retired||node.destroyed)return;
            if(node.cursor+length>65535){need(owner._hooks.log)(0,'write buffer overflow from R transceiver\n');await emitRootTransceiverControl(owner,node,2);return;}
            if(node.bufferSize<=node.cursor+length){
                if(node.write.length&&packet.buffer===node.write.buffer&&packet.byteOffset>=node.write.byteOffset&&packet.byteOffset-node.write.byteOffset<node.write.length)throw new RangeError('R 재할당 중 쓰기 버퍼 자체 별칭');
                const capacity=node.cursor+0x400+length,next=new Uint8Array(capacity);next.set(node.write.subarray(0,capacity));node.write=next;node.bufferSize=capacity;
                if(node.bufferSize<=node.cursor+length)need(owner._hooks.assertion)('currentWriteBufferPtr-writeBuffer+length < bufferSize','c:\\ns\\zacket\\zacket.cpp',1008);
            }
            if(node.cursor>node.write.length||length>node.write.length-node.cursor)throw new RangeError('R 집합 쓰기 물리 범위');node.write.set(packet.subarray(0,length),node.cursor);node.cursor+=length;
        }
        const currentLength=rootPacketLength(packet);await need(owner._hooks.record)(true,node.connection,packet,currentLength);
    }finally{guard.release();}
}
