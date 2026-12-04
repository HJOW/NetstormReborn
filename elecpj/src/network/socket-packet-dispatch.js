// 웹 분배기의 공통 검증/등록/프레임을 사용하고 실제 소켓의 실행 계수·수신기 진입 경계를 보완한다.
import {RawPacketDispatch} from '../../../webpj/www/core/raw-packet-dispatch.js';
import {dispatchPacketFrame} from '../../../webpj/www/core/raw-packet-frame.js';
// Canonical.invoke 자체는 계수하지 않아 직접/즉시/지연 진입의 중복을 막는다.
export class SocketPacketDispatch extends RawPacketDispatch {
    // hooks.execution은 연결 없는 직접 진입만 사용하고 Node는 최초 장부를 보유한다.
    #recordEntry(type,connection,nativeEntry) { if(connection?.execution?.ledger)connection.execution.record('dispatched',type,nativeEntry);else this.hooks.execution?.unboundDispatch(type,nativeEntry); }
    // 공통 원문 집합 분해와 같은 현재 표/상위 효과를 사용한다.
    dispatchFrame(connection,packet) { return dispatchPacketFrame(this,connection,packet,this.hooks); }
    // 선택한 현재 F의 실제 호출 직전만 계수하며 예외에도 depth/pin을 복구한다.
    deliverReceiver(type,connection,packet,delay=-1) { const entry=this.registration(type);if(!entry.receive&&!entry.directReceive)return 0;if(connection.delayQueue)return connection.delayQueue.enqueue(connection,this.snapshotReceiver(type),this,packet,delay,type);if(connection.delayed)throw new Error('지연 표시가 있는 연결의 실제 FIFO 미연결');const pin=entry.pin();try{const receive=entry.receive;if(!receive)return 0;connection.depth++;try{this.#recordEntry(type,connection,entry.canonicalReceive?.nativeEntry??0);receive(connection.sender,connection,packet);}finally{connection.depth--;}}finally{pin.release();}return 0; }
    // 연결 없는 고정 Native 호출도 실제 본문 진입 직전에 별도로 기록한다.
    invokeDirect(type,sender,connection,packet) { const entry=this.registration(type);if(!entry.receive&&!entry.directReceive)return;const pin=entry.pin();try{const direct=entry.directReceive;if(direct){this.#recordEntry(type,connection,entry.canonicalReceive?.nativeEntry??0);direct(sender,connection,packet);return;}const receive=entry.receive;if(!connection)throw new TypeError('NULL 연결을 지원하지 않는 일반 수신기 직접 호출');if(receive){this.#recordEntry(type,connection,entry.canonicalReceive?.nativeEntry??0);receive(sender,connection,packet);}}finally{pin.release();} }
}
