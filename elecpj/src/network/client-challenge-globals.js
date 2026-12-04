// CPP ClientChallengeGlobals의 current/Prepare/CS 실제 물리 접두를 Client 수명에 보유한다. 조회·배열/이미지 API는 다음 단위다.
import {CHALLENGE_BYTES,CHALLENGE_BATTLE_OFFSET,CHALLENGE_BATTLE_BYTES,CHALLENGE_BATTLES,CHALLENGE_PARTICIPANT_OFFSET,CHALLENGE_PARTICIPANT_BYTES,CHALLENGE_PARTICIPANTS,createChallengeGeometry,constructChallengeState,resetChallengeState} from './raw-challenge-state.js';

// JS가 복구 가능한 할당 RangeError를 원문 nothrow의 NULL로 바꾸며 다른 장치 예외는 보존한다.
function allocateChallenge(size) { try{return new Uint8Array(size);}catch(error){if(error instanceof RangeError)return null;throw error;} }

// 현재 포인터를 임의 호스트 주소로 바꾸지 않고 같은 할당 토큰/버퍼를 보유한다.
export class ClientChallengeGlobals {
    #current=0;#nextToken=1;#allocations=new Map(); // 현재 DWORD·단조 토큰과 옛 할당까지 유지하는 실제 저장소다.
    #geometry=createChallengeGeometry();#allocate;#disposed=false; // 같은 Client의 공통 좌표와 실제 할당 장치/최종 수명이다.
    // 명시 allocate는 실패 관측용 실제 할당 공급자다. 제품은 같은 크기의 Uint8Array를 만들며 생성 자체는 CS를 할당하지 않는다.
    constructor({allocate=allocateChallenge}={}) { if(typeof allocate!=='function')throw new TypeError('CS 실제 할당 장치 필요');this.#allocate=allocate; }
    // 최종 Client 반납 뒤에는 남은 외부 참조로 이전 할당을 다시 사용하지 못한다.
    #live() { if(this.#disposed)throw new Error('반납한 Client CS owner'); }
    // 같은 현재DWORD만 읽고 쓰며 별도 성공/준비 비트는 만들지 않는다.
    get current() { this.#live();return this.#current; }
    set current(value) { this.#live();this.#current=value>>>0; }
    // CS 객체를 다시 만들거나 Reset해도 같은 물리 좌표를 반환한다.
    geometry() { this.#live();return this.#geometry; }
    // 기존 CS의 진단 정상 복귀 뒤 현재 포인터를 다시 읽는다. 신규 할당은 생성자가 끝난 뒤에만 공개한다.
    prepare(uninitialized) {
        this.#live();
        if(this.#current){if(!this.#geometry.initialized){if(typeof uninitialized!=='function')throw new Error('기존 CS listsInitialized의 실제 진단 장치 미연결');const assertion=uninitialized;assertion();this.#live();}resetChallengeState(this.bytes());return true;}
        if(!this.#nextToken)throw new RangeError('CS 실제 할당 토큰 소진');
        const memory=this.#allocate(CHALLENGE_BYTES);this.#live();if(memory===null){this.#current=0;return false;}
        if(!(memory instanceof Uint8Array)||memory.length!==CHALLENGE_BYTES)throw new RangeError('CS 실제 신규 할당21328BYTE 필요');
        constructChallengeState(memory,this.#geometry);const token=this.#nextToken;this.#allocations.set(token,memory);this.#nextToken=(token+1)>>>0;this.#current=token;return true;
    }
    // 선택 시점의 current가 지칭하는 같은21328BYTE를 직접 빌린다.
    bytes() { this.#live();const bytes=this.#allocations.get(this.#current);if(!this.#current||!bytes)throw new Error('현재 CS의 실제 할당 물리 미등록');return bytes; }
    // 활성/참가 조건은 caller에 남기고 물리10칸 범위만 검사한다.
    battle(index) { this.#live();index>>>=0;if(index>=CHALLENGE_BATTLES)throw new RangeError('CS 전투10기록 물리 범위');return this.bytes().subarray(CHALLENGE_BATTLE_OFFSET+index*CHALLENGE_BATTLE_BYTES,CHALLENGE_BATTLE_OFFSET+(index+1)*CHALLENGE_BATTLE_BYTES); }
    // 유효 플래그를 앞에 추가하지 않고 실제40개·각460BYTE를 직접 빌린다.
    participant(index) { this.#live();index>>>=0;if(index>=CHALLENGE_PARTICIPANTS)throw new RangeError('CS 참가자40기록 물리 범위');return this.bytes().subarray(CHALLENGE_PARTICIPANT_OFFSET+index*CHALLENGE_PARTICIPANT_BYTES,CHALLENGE_PARTICIPANT_OFFSET+(index+1)*CHALLENGE_PARTICIPANT_BYTES); }
    // World 전환이 아니라 최종 Client 반납에서만 모든 CS 할당과 장치 참조를 놓는다.
    dispose() { if(this.#disposed)return;this.#disposed=true;this.#allocations.clear();this.#geometry=this.#allocate=null; }
}
