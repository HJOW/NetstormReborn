// 현재 CCh 물리/숫자 token·Root 배치·40개 송수신 수명을 소유한다. 근거: cpppj/src/root/ChallengeStore.cpp.
import {createRootChallengeGeometry,constructRootChallengeState,ROOT_CHALLENGE_BYTES,ROOT_CHALLENGE_CONNECTION_OFFSET} from './challenge-state.js';
import {RootChallengeDirectoryView} from './root-directory.js';
import {readRootField as read,putRootField as put,needRootChallenge as need} from './challenge-detail.js';
import {continueRootOperation,runRootSequence} from './async-lifetime.js';

// 실제 전송 callback보다 오래 살아야 하는 CCh 소유자다. 생성은 최초 표만 만들고 IO를 실행하지 않는다.
export class RootChallengeStore {
    // 같은 현재 Root 표·실제 전송과 선택 시 실제 미작성 물리를 공급하는 동기 allocator다.
    #state;#transport;#allocate;
    // 현재 안정된 물리/재사용하지 않는 숫자 세대와 최종 반납 관문이다.
    #records=new Map();#serial=0;#disposed=false;
    // 객체 재생성/Root 재초기화에서도 같은 프로세스 최초 좌표와51칸 소유 번호를 유지한다.
    #geometry=createRootChallengeGeometry();#processOwners=new Uint32Array(51);
    // allocator는 실제 길이만큼의 독립 새 Uint8Array 물리를 반환해야 한다. 임의0 할당 기본값은 없다.
    constructor(state,transport,allocate) { this.#state=state;this.#transport=transport;this.#allocate=allocate; }
    // 반납한 owner를 새 CCh 세대로 해석하지 않는다.
    #alive() { if(this.#disposed)throw new Error('R 반납된 CCh owner'); }
    // C++ array.at의 현재51칸 물리 범위를 보존한다.
    #at(array,index) { if(index<0||index>=array.length)throw new RangeError('R CCh 현재51칸 표 물리 범위');return array[index]; }
    // 현재 실제 r.cpp 진단이 복귀하면 뒤 원문 쓰기를 계속한다.
    #assert(expression,line) { need(this.#transport.lifecycle().assertion)(expression,'c:\\ns\\r\\r.cpp',line); }
    // 실제 입력 물리→생성자→새 token 순서다. 표 공개는 호출자가 수행한다.
    create() {
        this.#alive();if(this.#serial===0xffffffff)throw new RangeError('R CCh 숫자 토큰 소진');const bytes=need(this.#allocate)(ROOT_CHALLENGE_BYTES);if(!(bytes instanceof Uint8Array)||bytes.length!==ROOT_CHALLENGE_BYTES)throw new RangeError('R CCh allocator의 실제2b80BYTE 물리 필요');
        // 서로 다른 생존 CCh가 같은 native malloc 구간을 소유하는 것으로 성공시키지 않는다.
        for(const current of this.#records.values())if(current.buffer===bytes.buffer&&current.byteOffset<bytes.byteOffset+bytes.byteLength&&bytes.byteOffset<current.byteOffset+current.byteLength)throw new RangeError('R CCh allocator의 생존 물리 별칭');
        constructRootChallengeState(bytes,this.#geometry);const token=++this.#serial;this.#records.set(token,bytes);return token;
    }
    // 현재 생존한 동일 물리를 빌린다. 정리 전까지 복사/재할당하지 않는다.
    bytes(token) { this.#alive();const bytes=this.#records.get(token);if(!bytes)throw new RangeError('R 생존 CCh 토큰 범위');return bytes; }
    // 같은 프로세스 최초 좌표 표를 빌린다. Root 재초기화 때도 새로 만들지 않는다.
    geometry() { this.#alive();return this.#geometry; }
    // 같은 현재51개 프로세스 소유 번호 표를 빌린다.
    processOwners() { this.#alive();return this.#processOwners; }
    // 실제 Root 모드에서 단일 프로세스 강제·1..count-1 생성/공개·index/flags·CHAL OR를 수행한다.
    initializeRoot(options,log) {
        this.#alive();if(!(this.#state.modeFlags&2))return;need(log)(0,'rootServerNumChalStates = '+this.#state.challengeStateCount+'\n');need(log)(0,'rootServerNumChalStatesPP = '+options.challengeStatesPerProcess+'\n');
        if(this.#state.challengeStateCount>50)this.#assert('rootServerNumChalStates < NUM_CHALLENGE_STATES',2015);options.challengeStatesPerProcess=this.#state.challengeStateCount;if(!this.#state.challengeStateCount)throw new RangeError('R numProcesses 계산의 원문0 나누기 거부');
        // count/count=1인 원문에서 유효 index/count는0이다. 현재 count가 실제51칸을 넘으면 앞선0만 남긴다.
        for(let index=0;index<this.#state.challengeStateCount;index++){this.#at(this.#processOwners,index);this.#processOwners[index]=0;}
        this.#processOwners[0]=0;if(this.#state.challengeStateCount>50)this.#assert('rootServerNumChalStates < NUM_CHALLENGE_STATES',2115);
        // 각 객체 생성 뒤 현재 표를 공개하고 같은 물리의 index/flags를 쓴 다음 CHAL 모드를 켠다.
        for(let index=1;index<this.#state.challengeStateCount;index++){const token=this.create();this.#at(this.#state.challenges,index);this.#state.challenges[index]=token;const bytes=this.bytes(token);put(bytes,0,index);if(index<options.challengeStatesPerProcess)put(bytes,4,read(bytes,4)|2);if(index>=0&&index<options.challengeStatesPerProcess)put(bytes,4,read(bytes,4)|1);this.#state.modeFlags=(this.#state.modeFlags|4)>>>0;}
    }
    // 각 수신 완료 뒤 같은 현재 CCh의 다음 연결을 읽는다.
    async receive(token) { this.#alive();for(let participant=0;participant<40;participant++){const current=read(this.bytes(token),ROOT_CHALLENGE_CONNECTION_OFFSET+participant*4);if(current)await this.#transport.receiveOne(current,true);} }
    //0번 포함 현재40연결만 flush하며 선택된 비동기 종료 뒤 다음 현재 칸을 읽는다.
    flush(token) { this.#alive();return runRootSequence(0,40,(participant)=>{const current=read(this.bytes(token),ROOT_CHALLENGE_CONNECTION_OFFSET+participant*4);if(current)return this.#transport.flush(current);}); }
    // 상위 hook을 값 복사해 같은 실제 물리/전송에 현재40token·수신·송신을 연결한다.
    bindNetwork(hooks={}) { this.#alive();return{...hooks,challengeConnection:(token,participant)=>new RootChallengeDirectoryView(this.bytes(token)).transceiver(participant),receiveChallenge:(token)=>this.receive(token),sendChallenge:(token)=>this.flush(token)}; }
    // 현재40연결을 close→같은 칸0 순서로 정리한 뒤 자기 물리만 반납한다.
    destroy(token) {
        this.#alive();if(!this.#records.has(token))throw new RangeError('R 반납할 생존 CCh 토큰 없음');
        // close callback이 바꾼 다음 현재 연결도 다시 읽고 자기 소유권을 마지막까지 유지한다.
        return continueRootOperation(runRootSequence(0,40,(participant)=>{const at=ROOT_CHALLENGE_CONNECTION_OFFSET+participant*4,current=read(this.bytes(token),at);if(current)return continueRootOperation(this.#transport.close(current),()=>{put(this.bytes(token),at,0);});}),()=>{this.#records.delete(token);});
    }
    // 원문 정상 cleanup은0번 제외1..50의 현재 CCh를 소멸하고 같은 칸0을 쓴다.
    shutdown() {
        this.#alive();if(this.#transport.callbacksActive())throw new Error('R 실제 전송 callback 중 CCh 소유권 반납 거부');
        // orphan/0번은 정상 cleanup에 추가하지 않는다. 중복/실패는 앞선 정리 효과만 남긴다.
        return runRootSequence(1,this.#state.challenges.length,(index)=>{const token=this.#state.challenges[index];if(token)return continueRootOperation(this.destroy(token),()=>{this.#state.challenges[index]=0;});});
    }
    // 최종 host 반납은 사용자 callback 없이 자기 현재 별칭만 지우고 물리를 놓는다.
    dispose() {
        if(this.#disposed)return;if(this.#transport.callbacksActive())throw new Error('R 실제 전송 callback 중 CCh 최종 반납 거부');
        // 다른 소유자의 token은 건드리지 않고 이 owner의 현재 숫자 별칭만 제거한다.
        for(let index=0;index<this.#state.challenges.length;index++)if(this.#records.has(this.#state.challenges[index]))this.#state.challenges[index]=0;
        this.#records.clear();this.#disposed=true;
    }
}
