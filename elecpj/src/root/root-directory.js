// Root16h 요청의 현재 존/친구/추천과0Fh 응답을 같은 실제 전송에 연결한다. 근거: cpppj/src/root/RootDirectory.cpp.
import {readRootField as read,putRootField as put,rootChallengePacket,needRootChallenge as need} from './challenge-detail.js';
import {pendingRootTransceiver,closeRootPending} from './connection-lifecycle.js';
import {observeRootPacketFields} from './packet-observers.js';

// 실제 관리자가 소유하는 현재2b80BYTE 이상을 읽기 전용으로 빌린다. Client 저장소와 혼용하지 않는다.
export class RootChallengeDirectoryView {
    // 같은 물리를 빌리는 동안 상위 owner가 반납/재할당하지 않아야 한다.
    #bytes;
    // 원문 전체 CCh 물리가 없는 경우 임의 빈 참가자 표를 만들지 않는다.
    constructor(bytes) { if(!(bytes instanceof Uint8Array)||bytes.length<0x2b80)throw new RangeError('R CCh 실제2b80BYTE 저장소 누락');this.#bytes=bytes; }
    //0번을 제외한1..39 현재 flags bit1만 센다.
    count() { let count=0;for(let participant=1;participant<40;participant++)if(read(this.#bytes,0xd78+participant*188+0x64)&1)count++;return count; }
    // 실제 활성 참가자의 수와 level BYTE 평균을0방향 정수 나눗셈으로 반환한다.
    statistics() {
        let count=0,levels=0;
        //0번/추정 관전자 필터를 추가하지 않고 실제 활성 비트만 검사한다.
        for(let participant=1;participant<40;participant++){const at=0xd78+participant*188;if(!(read(this.#bytes,at+0x64)&1))continue;count++;levels+=read(this.#bytes,at+0x5e,1);}
        return[count,count>0?Math.trunc(levels/count):0];
    }
    // 친구 검색은 활성 여부와 무관하게0..39의 subscriber DWORD를 찾는다.
    containsSubscriber(subscriber) { for(let participant=0;participant<40;participant++)if(read(this.#bytes,0xd78+participant*188+4)===(subscriber>>>0))return true;return false; }
    // 복합 sender의 lowBYTE 참가자에 대응하는 실제40칸 전송 token이다.
    transceiver(participant) { if(!Number.isInteger(participant)||participant<0||participant>=40)throw new RangeError('R 복합 번호의 실제 참가자40칸 범위');return read(this.#bytes,0x2ad8+participant*4); }
}

// 현재 연결/모드와 설정 getter·실제 CCh 관리자를 빌린다. 생성은 IO/가짜 상태를 만들지 않는다.
export class RootDirectory {
    // 실제 장기 owner/전송과 현재 설정 참조·CCh token 조회 함수다.
    #state;#transport;#globals;#challenge;
    // globals는 groupByLevel/maxPlayers/rootServersChecksum을 호출 시 현재 값으로 제공한다.
    constructor(state,transport,globals,challenge) { if(typeof challenge!=='function')throw new TypeError('R Root의 실제 CCh 관리자 조회 장치 누락');this.#state=state;this.#transport=transport;this.#globals=globals;this.#challenge=challenge; }
    // C++ array.at의 실제51칸 물리와 현재 NULL token을 검사한다.
    #token(index) { if(index<0||index>=this.#state.challenges.length)throw new RangeError('R Root 현재 Challenge 표 물리 범위');return this.#state.challenges[index]; }
    // 현재 token을 다시 읽고 원문 전체 물리를 읽기만 빌린다.
    challenge(index) { const token=this.#token(index);if(!token)throw new RangeError('R Root가 선택한 현재 CCh가 NULL입니다');return new RootChallengeDirectoryView(this.#challenge(token)); }
    // 현재 lifecycle의 실제 원문 표현식/줄 진단만 호출한다.
    #assert(expression,line) { need(this.#transport.lifecycle().assertion)(expression,'c:\\ns\\r\\r.cpp',line); }
    // 실제 같은 표에16h/0Fh observer·버전1·가변 길이와 NULL 가능16h receiver를 설치한다.
    install() {
        const dispatch=this.#transport.packetHandlers();
        // 두 타입이 같은 E1641 몸체/호출 시 현재 진단을 사용한다.
        for(const type of [0x16,0x0f]){dispatch.observePacket(type,(packet,sending)=>observeRootPacketFields(type,packet,sending,this.#transport.lifecycle().assertion));dispatch.version(type,1,0);dispatch.requireLength(type,0xffff);}
        dispatch.registerDirect(0x16,(sender,connection,packet)=>this.receive(sender|0,packet));
    }
    // 종료→실제14BYTE 요청→추천/현재 존 통계/최대16친구→실제 송신 순서를 유지한다.
    async receive(sender,request) {
        if(this.#state.exitRequested){need(this.#transport.lifecycle().exit)(0);throw new Error('R Root의 _exit 장치가 복귀했습니다');}if(!(request instanceof Uint8Array)||request.length<14)throw new RangeError('R16h 실제 고정 필드14BYTE 부족');
        const packet=rootChallengePacket(0x0f,253);put(packet,4,10,2);put(packet,6,71,2);put(packet,8,0,1);put(packet,10,0,1);put(packet,11,0,1);let count=0;
        // 전체51칸의 현재 비NULL 개수를 센다. 예상 연속 존 수로 대체하지 않는다.
        for(const token of this.#state.challenges)if(token)count++;
        if(((this.#state.challengeStateCount-1)|0)!==count)this.#assert('rootServerNumChalStates-1 == activeCount',969);if(!count)this.#assert('activeCount != 0',970);
        let initial=1;if(this.#globals.groupByLevel)initial=Math.trunc(Math.imul((read(request,10)-1)>>>0,count)/43)+1;initial=Math.max(1,Math.min(initial,count));let recommended=initial;
        // 원문의 최초 추천 존이 비면 먼저 아래로 찾는다.
        while(recommended>0&&this.challenge(recommended).count()===0)recommended--;
        recommended=Math.max(1,recommended);
        // IsFull 뒤 현재 maxPlayers가 비0일 때만 같은 존 Count를 다시 읽는다.
        const full=(index)=>{if(this.challenge(index).count()===39)return true;return this.#globals.maxPlayers!==0&&this.challenge(index).count()>=this.#globals.maxPlayers;};
        // 현재 위쪽 가득 찬 존을 건너뛴다.
        while(recommended<=count&&full(recommended))recommended++;
        recommended=Math.min(count,recommended);
        // 위쪽 한계 뒤 아래쪽을 다시 찾아 원문의 마지막 추천 fallback을 적용한다.
        while(recommended>0&&full(recommended))recommended--;
        if(recommended<1||count<recommended)recommended=initial;put(packet,9,Math.max(1,Math.min(count,recommended)),1);read(request,6);put(packet,16,this.#globals.rootServersChecksum);put(packet,12,0);
        // 실제 비NULL 존의 번호/활성 수/평균을 현재 순서로3BYTE씩 쓴다.
        for(let index=0;index<this.#state.challenges.length;index++){if(!this.#state.challenges[index])continue;const[players,average]=this.challenge(index).statistics(),at=20+packet[10]*3;put(packet,at,index,1);put(packet,at+1,players,1);put(packet,at+2,average,1);packet[10]++;}
        // 존 순서로 검색하고 전체16개 결과에서 멈춘다.
        for(let index=0;index<this.#state.challenges.length&&packet[11]<16;index++){
            if(!this.#state.challenges[index])continue;
            // signed BYTE 친구 수/요청 중복을 유지하고 각 친구에서 현재 존을 다시 조회한다.
            for(let friend=0;friend<((request[5]<<24)>>24)&&packet[11]<16;friend++){const subscriber=read(request,14+friend*4);if(!this.challenge(index).containsSubscriber(subscriber))continue;const at=20+packet[10]*3+packet[11]*5;put(packet,at,index,1);put(packet,at+1,subscriber);packet[11]++;}
        }
        await this.reply(sender|0,packet);
    }
    // 음수 송신 guard는 await 뒤 같은 connection의 현재 sender를 읽어 성공/예외 모두 pending을 닫는다.
    async reply(sender,packet) {
        sender|=0;if(sender<0){const token=pendingRootTransceiver(this.#state,sender),connection=this.#transport.connection(token);try{await this.#transport.send(token,packet);}finally{closeRootPending(this.#state,connection.sender|0,this.#transport.lifecycle());}return;}
        if(sender<256){if(sender>0){const token=this.#state.transceivers[sender];if(token)await this.#transport.send(token,packet);}return;}
        const index=sender>>8;if(index>0&&index<this.#state.challengeStateCount&&this.#token(index))await this.#transport.send(this.challenge(index).transceiver(sender&255),packet);
    }
}
