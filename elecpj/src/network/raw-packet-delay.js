// RawPacketDelay.cpp의 실제 signed 분포·두 난수 소비·FIFO/주소/고정 F 수명을 옮긴다.
// 사용: Client의 wall/random을 PacketDelayGlobals에 연결하고 실제 소켓 Poll에서만 preparePacketDelay를 호출한다.
import {CanonicalPacketReceiver} from '../../../webpj/www/core/raw-packet-dispatch.js';
import {PacketExecutionMark} from './packet-execution-ledger.js';
import {assertDeliveryOwner} from './delivery-owner.js'; // 실제 대기 전후 소유자 검사를 동기로 유지한다.
// 원문 정적 signed BYTE 분포와 최초 ring/분포 상한이다.
const DEFAULT=Object.freeze([1,-1]),LAG1=Object.freeze([0,4,12,6,2,1,1,1,1,-1]),LAG2=Object.freeze([0,0,0,0,1,-1]),LAG3=Object.freeze([0,0,0,0,0,0,0,1,-1]),INITIAL=100,MAX_WEIGHTS=50;
// 새 Client에서만 기본 분포를 선택하며 시계/난수 스트림을 새로 만들지 않는다.
export class PacketDelayGlobals {
    // 현재 선택 분포와 같은 Client의 실제 장기 장치다.
    distribution=DEFAULT;wall=null;random=null;
    // 최초 지도 모드의 명시 기본 선택만 복원한다.
    resetDefault() { this.distribution=DEFAULT; }
    // 1/2/3 외에는 기존 선택을 유지한다. 이미 설치한 큐의 분포는 바꾸지 않는다.
    selectLag(lag) { if(lag===1)this.distribution=LAG1;else if(lag===2)this.distribution=LAG2;else if(lag===3)this.distribution=LAG3; }
}
// 실제 연결 하나의 안정된 Entry를 보유하며 World/등록표/Session 대여를 큐에 붙잡지 않는다.
export class RawPacketDelayQueue {
    // 같은 장기 장치·설치 당시 분포와 원문 ring의 두 위치다.
    #globals;#distribution;#weight=0;#ring=new Array(INITIAL).fill(null);#write=0;#read=0;#disposed=false;#pumping=false;
    // 벽시각/CRT는 실제 enqueue/pump 경계까지 호출하지 않는다.
    constructor(globals) { if(!globals||typeof globals.wall!=='function'||typeof globals.random!=='function'||!globals.distribution?.length)throw new TypeError('지연큐의 실제 현재 분포/벽시각/CRT 미연결');this.#globals=globals;this.#distribution=globals.distribution;for(let index=0;index<this.#distribution.length&&index<MAX_WEIGHTS;index++){const value=this.#distribution[index];if(!Number.isInteger(value)||value< -128||value>127)throw new RangeError('지연 분포 signed BYTE 범위');if(value===-1)break;this.#weight+=value;} } // 원문 ff 전 최대50 signed BYTE의 합계다.
    // 감긴 쓰기 접두만 이전 capacity 뒤로 옮기고 읽기 위치/Entry 정체성은 유지한다.
    #grow() { const capacity=this.#ring.length;if(capacity>Number.MAX_SAFE_INTEGER/2)throw new RangeError('지연 ring 두 배 크기 초과');this.#ring.length=capacity*2;this.#ring.fill(null,capacity);if(this.#write<this.#read){for(let index=0;index<this.#write;index++){this.#ring[capacity+index]=this.#ring[index];this.#ring[index]=null;}this.#write+=capacity;} } // 같은 ring의 감긴 접두만 순서대로 이동한다.
    // NULL F는 난수/시계/packet을 읽지 않는다. 나머지는 원문의 난수→성장→인자 저장→observer1→복사→시각→게시 순서다.
    enqueue(connection,receiver,dispatch,packet,delay=-1,selectedType=0) {
        if(!receiver)return 0;if(this.#disposed)throw new Error('반납한 지연 FIFO');if(!(receiver instanceof CanonicalPacketReceiver))throw new TypeError('지연 수신기의 장기 고정 F 필요');const sender=connection.sender;if(!this.#weight)throw new RangeError('원문 지연 분포 합계0 나눗셈');
        const draw=(this.#globals.random()|0)%this.#weight;let bucket=0,cumulative=this.#distribution[0];while(cumulative<draw){bucket++;if(bucket>=this.#distribution.length||bucket>=MAX_WEIGHTS||this.#distribution[bucket]===-1)throw new RangeError('원문 지연 분포 bucket 물리 범위');cumulative+=this.#distribution[bucket];} // 경계가 같으면 다음 bucket으로 넘어가지 않는다.
        const available=this.#write<this.#read?this.#read-this.#write:this.#ring.length-this.#write+this.#read;if(available<2)this.#grow();delay|=0;if(delay===-1)delay=(this.#globals.random()>>>0)%100+bucket*100;
        const mark=connection.execution,entry={sender,receiver,address:connection.address.slice(),connection,execution:new PacketExecutionMark(mark?.ledger??null,mark?.generation??0),selectedType,packet:null,deadline:0};
        if(!(packet instanceof Uint8Array)||packet.length<4)throw new RangeError('지연 packet 헤더 물리 부족');dispatch.registration(packet[1]).clone().notifyObserver(packet,1);const length=packet[2]|packet[3]<<8;if(length>packet.length)throw new RangeError('지연 packet 선언 길이 물리 초과');entry.packet=packet.slice(0,length);entry.deadline=delay*0.001+this.#globals.wall();this.#ring[this.#write]=entry;this.#write=(this.#write+1)%this.#ring.length;entry.execution.record('queued',selectedType,receiver.nativeEntry);return delay;
    }
    // 아직 배송하지 않은 대기 Entry 수다(ring 쓰기/읽기 위치 차이). 읽기 전용 관측이며 시계·난수·packet을 건드리지 않는다. (2026-12-22 WB EL-9-51 지연 큐 대기 수 관측)
    // 대기 Entry를 읽기 순서의 읽기 전용 사본으로 돌려준다(sender/selectedType/deadline/packet만). 관측 전용이며 상태를 바꾸지 않는다. (2026-12-22 WB EL-9-51)
    snapshot() { const capacity=this.#ring.length,rows=[];for(let index=this.#read;index!==this.#write;index=(index+1)%capacity){const entry=this.#ring[index];if(entry)rows.push({sender:entry.sender,selectedType:entry.selectedType,deadline:entry.deadline,packet:Uint8Array.from(entry.packet??[])});}return rows; }
    // 선두의 deadline<now만 배송한다. 예외는 주소/depth를 복구하고 같은 선두를 다음 시도까지 보존한다.
    pump(connection) {
        this.#beginPump();const steps=this.#pumpSteps(connection);
        // 지연 처리 단계를 끝까지 진행해 처리한 수를 돌려준다.
        try { let item=steps.next();while(!item.done)item=steps.next();return item.value; }
        finally { steps.return();this.#pumping=false; }
    }
    // 실제 비동기 Run 완료까지 같은 선두/주소/depth를 보유한다. 거절 시 선두는 남기고 주소/depth만 복구한다.
    async pumpAsync(connection,pendingState,assertCurrent) {
        if(typeof pendingState!=='function'||typeof assertCurrent!=='function')throw new TypeError('비동기 FIFO의 실제 상태/수명 검사 필요');
        this.#beginPump();const steps=this.#pumpSteps(connection);
        try {
            assertDeliveryOwner(assertCurrent);let item=steps.next();
            // 원래 F가 끝낸 동기 접두 뒤 같은 상태 Run만 기다리며 다음 선두를 미리 소비하지 않는다.
            while(!item.done) {
                const pending=pendingState();
                if(pending!==null&&pending!==undefined) { if(typeof pending?.then!=='function')throw new TypeError('비동기 FIFO의 실제 상태 Promise 필요');await pending; }
                assertDeliveryOwner(assertCurrent);
                item=steps.next();
            }
            return item.value;
        } finally { steps.return();this.#pumping=false; }
    }
    // 동기/비동기 재진입은 선두나 벽시각을 읽기 전에 거부한다.
    #beginPump() { if(this.#disposed||this.#pumping)throw new Error('반납/진행 중 지연 FIFO Pump');this.#pumping=true; }
    // 두 진입점이 공유하는 원문 배송/확정 순서다. yield는 실제 F 뒤이며 선두 반납 전이다.
    *#pumpSteps(connection) {
        let delivered=0;
        // 링에 남은 패킷을 기한이 지난 것부터 순서대로 처리한다.
        while(this.#read!==this.#write) {
            const slot=this.#read,entry=this.#ring[slot];
            if(!entry||entry.connection!==connection)throw new Error('지연 ring의 실제 현재 연결/선두 불일치');
            if(!(entry.deadline<this.#globals.wall()))return delivered;
            const previous=connection.address.slice();connection.depth++;connection.address.set(entry.address);entry.execution.record('dispatched',entry.selectedType,entry.receiver.nativeEntry);
            try { entry.receiver.invoke(entry.sender,entry.connection,entry.packet);yield; }
            finally { connection.address.set(previous);connection.depth--; }
            entry.packet=null;this.#ring[slot]=null;this.#read=(this.#read+1)%this.#ring.length;delivered++;
            if(connection.flags&0x40)return -1;
        }
        return delivered; // callback 중 Grow도 같은 Entry/slot 뒤 현재 capacity로 전진한다.
    }
    // 진단은 같은 두 위치의 차이만 읽으며 시간/게임을 진행하지 않는다.
    pending() { return(this.#write-this.#read+this.#ring.length)%this.#ring.length; }
    // 미배송 packet/F만 반납하고 사용자 callback/시간/난수를 실행하지 않는다.
    dispose() { if(this.#pumping)throw new Error('지연 FIFO callback 복귀 전 반납');this.#ring.fill(null);this.#read=this.#write=0;this.#disposed=true; }
}
// 실제 소켓 Poll에서만 최초 큐를 설치하며 이후 선택/World 인계가 기존 큐를 초기화하지 않는다.
export function preparePacketDelay(connection,globals) { if(!connection.delayQueue&&globals?.distribution?.length)connection.delayQueue=new RawPacketDelayQueue(globals);if(connection.delayQueue)connection.delayed=true; }
