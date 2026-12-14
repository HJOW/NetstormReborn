// 실제 Runtime 시간 수신/Poll의 앞뒤만 관측한다. 시계·표본·난수·패킷 성공값을 설정하지 않는다.
import { RawClockSynchronization } from '../../webpj/www/core/raw-clock-synchronization.js';
import { parseCppTimeTape } from './cpp-time-tape.mjs';
import { cppFrameWallSeconds } from './cpp-lan-frame-order.mjs';

// 같은 Node 실행의 원문 메서드를 둘 이상의 관측기가 중첩 교체하지 않게 한다.
let borrowed = false;

// 대량 반복 구간을 펼치지 않고 원래1기반 호출 위치의 실제 반환값을 읽는다.
function recordedCall(parsed, wanted) {
    if (!Number.isSafeInteger(wanted) || wanted < 1 || wanted > parsed.calls) throw new RangeError('실제 시각 관측의 호출 위치 범위');
    let position = 0;
    // 각 압축 구간의 원래 호출 수로 이동하고 선택한 한 이벤트만 반환한다.
    for (const segment of parsed.segments) {
        const width = segment.second ? 2 : 1, length = segment.count * width;
        if (wanted <= position + length) return (wanted-position-1)%width ? segment.second : segment.first;
        position += length;
    }
    throw new Error('실제 시각 관측의 호출 누락');
}

// 실제 수신 메서드의 마지막 OS 조회와 같은 C++ 캡처 밀리초에서 정확한 WallSeconds 비트를 복원한다.
export function cppRecordedClockWallSeconds(client, point) {
    const parsed = parseCppTimeTape(client.timeTape), frame = client.frameTable.rows.find(row=>row.frame===point.frame&&row.phase===0);
    if (!frame || point.offset <= frame.offset) throw new Error('실제 시간 수신의 같은 C++ 캡처 위치 누락');
    const captured = recordedCall(parsed,frame.offset-1), current = recordedCall(parsed,point.offset);
    if (captured.kind!==1 || current.kind!==1) throw new Error('실제 시간 수신의 마지막 호출이 OS 밀리초가 아님');
    const milliseconds = (Math.round(cppFrameWallSeconds(frame.wallBits)*1000)+((current.value-captured.value)>>>0))>>>0;
    return Math.trunc(milliseconds/1000)+(milliseconds%1000)*0.001;
}

// 현재 앱/기록 위치를 원문 수치로만 읽는다. 새로운 OS 시간 조회는 실행하지 않는다.
function position(current) {
    return { role: current.role, frame: current.app._gameClock.time().number, phase: current.phase(), offset: current.tape.position().consumed };
}

// 같은 세 Client를 watch한 뒤 records로 읽고 반드시 stop으로 원문 프로토타입을 복구한다.
export function observeCppRuntimeClockSynchronization() {
    if (borrowed) throw new Error('실제 Runtime 시계 관측의 중첩 대여');
    const prototype = RawClockSynchronization.prototype, receive = prototype.receive, poll = prototype.poll, watched = new Map(), rows = [];
    if (typeof receive !== 'function' || typeof poll !== 'function') throw new TypeError('실제 시간 수신/Poll 메서드 필요');
    let active = true; borrowed = true;
    // 실제 수신이 모두 끝난 뒤 같은 장기 표본에 쓰인 원문32BYTE와 실제 공급원 위치를 읽는다.
    function observedReceive(...args) {
        const result = receive.apply(this,args), packet = args[1];
        // 서버 응답과 중첩 배송도 같은 received 값을 두 번 기록하지 않는다.
        for (const current of watched.values()) {
            const count = current.data.received;
            if (count === current.received) continue;
            const previous = current.received; current.received = count;
            if (count !== ((previous+1)>>>0)) throw new Error('실제 시간 표본의 관측 중 수명/횟수 변경');
            const request = new DataView(packet.buffer,packet.byteOffset,packet.byteLength).getFloat64(8,true);
            const sample = current.data.samples.find(bytes=>new DataView(bytes.buffer,bytes.byteOffset,bytes.byteLength).getFloat64(8,true)===request);
            if (!sample) throw new Error('실제 시간 수신 뒤 같은 요청 표본 누락');
            rows.push({ ...position(current), kind:'receive', count, sample:Buffer.from(sample).toString('hex') });
        }
        return result;
    }
    // 실제 Poll의 보정 DWORD 변경만 기록한다. 같은 값 재저장은 별도 전이로 만들지 않는다.
    function observedPoll(...args) {
        const before = new Map([...watched].map(([role,current])=>[role,current.app._clientLocal.gameTicks().value])), result = poll.apply(this,args);
        // 각 앱은 다른 장기 보정 상자를 가지며 원래 Poll이 바꾼 상자만 선택한다.
        for (const current of watched.values()) {
            const previous = before.get(current.role), next = current.app._clientLocal.gameTicks().value;
            if (previous !== next) rows.push({ ...position(current),kind:'poll',previous,next,sent:current.data.sent,received:current.data.received });
        }
        return result;
    }
    prototype.receive = observedReceive; prototype.poll = observedPoll;
    return {
        // 원래 앱의 장기 데이터만 빌리고 현재 카운터부터 관측한다.
        watch(role,app,tape,phase) {
            if (!active || watched.has(role) || !['host','peer','remote'].includes(role) || typeof phase !== 'function' || !app?._clientLocal || !app?._gameClock || typeof tape?.position !== 'function') throw new Error('실제 Runtime 시계 관측의 역할/앱/수명 계약');
            const data=app._clientLocal.clockSamples(); watched.set(role,{role,app,tape,phase,data,received:data.received});
        },
        // 내부 표본/앱을 공개하지 않고 관측 행의 독립 사본만 돌려준다.
        records() { return rows.map(row=>({...row})); },
        // 실패/정상 종료 모두에서 원문 메서드를 복구한다. 두 번째 호출은 무동작이다.
        stop() {
            if (!active) return;
            if (prototype.receive!==observedReceive || prototype.poll!==observedPoll) throw new Error('실제 Runtime 시계 관측 중 다른 메서드 교체');
            prototype.receive=receive;prototype.poll=poll;watched.clear();active=false;borrowed=false;
        },
    };
}
