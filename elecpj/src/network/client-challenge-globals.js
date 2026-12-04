// CPP ClientChallengeGlobals의 현재 CS·좌표/투영·조회 물리를 Client 수명에 보유한다. 가변 배열/이미지는 다음 단위다.
import {CHALLENGE_BYTES,CHALLENGE_BATTLE_OFFSET,CHALLENGE_BATTLE_BYTES,CHALLENGE_BATTLES,CHALLENGE_PARTICIPANT_OFFSET,CHALLENGE_PARTICIPANT_BYTES,CHALLENGE_PARTICIPANTS,createChallengeGeometry,constructChallengeState,resetChallengeState} from './raw-challenge-state.js';
import {MetaProjectionState} from './native-meta-projection.js'; // 기록 Reset과 독립인 같은 초기 카메라/기준값이다.

const EMPTY_NAME=Uint8Array.of(0),PEER_ADDRESS=0x1a0; // 비활성 이름의 정적 NUL과 참가자460BYTE 중 주소44BYTE 꼬리다.
// 선택된 현재 비정렬 필드만 읽고 미선택 packet/CS를 앞에서 요구하지 않는다.
function read(bytes,at,width=4) { if(!(bytes instanceof Uint8Array)||at>bytes.length||width>bytes.length-at)throw new RangeError('CS 조회의 실제 필드 읽기 범위');let value=0;for(let byte=0;byte<width;byte++)value|=bytes[at+byte]<<(byte*8);return value>>>0; } // 낮은 BYTE부터 지정 폭만 조합한다.
// 지정 DWORD만 쓰며 인접 기록과 앞선 부분 쓰기를 보존한다.
function put(bytes,at,value) { if(at>bytes.length||4>bytes.length-at)throw new RangeError('CS 버전의 실제 DWORD 쓰기 범위');for(let byte=0;byte<4;byte++)bytes[at+byte]=value>>>(8*byte); } // x86 네 BYTE 순서로 기록한다.

// JS가 복구 가능한 할당 RangeError를 원문 nothrow의 NULL로 바꾸며 다른 장치 예외는 보존한다.
function allocateChallenge(size) { try{return new Uint8Array(size);}catch(error){if(error instanceof RangeError)return null;throw error;} }

// 현재 포인터를 임의 호스트 주소로 바꾸지 않고 같은 할당 토큰/버퍼를 보유한다.
export class ClientChallengeGlobals {
    #current=0;#nextToken=1;#allocations=new Map(); // 현재 DWORD·단조 토큰과 옛 할당까지 유지하는 실제 저장소다.
    #geometry=createChallengeGeometry();#allocate;#disposed=false; // 같은 Client의 공통 좌표와 실제 할당 장치/최종 수명이다.
    #projection=new MetaProjectionState();#scalars=Uint32Array.of(0,161,108,109); // 현재 투영과 geometryMode/존/참가자/전투 TYPE의 실제 DWORD다.
    // 명시 allocate는 실패 관측용 실제 할당 공급자다. 제품은 같은 크기의 Uint8Array를 만들며 생성 자체는 CS를 할당하지 않는다.
    constructor({allocate=allocateChallenge}={}) { if(typeof allocate!=='function')throw new TypeError('CS 실제 할당 장치 필요');this.#allocate=allocate; }
    // 최종 Client 반납 뒤에는 남은 외부 참조로 이전 할당을 다시 사용하지 못한다.
    #live() { if(this.#disposed)throw new Error('반납한 Client CS owner'); }
    // 같은 현재DWORD만 읽고 쓰며 별도 성공/준비 비트는 만들지 않는다.
    get current() { this.#live();return this.#current; }
    set current(value) { this.#live();this.#current=value>>>0; }
    // CS 객체를 다시 만들거나 Reset해도 같은 물리 좌표를 반환한다.
    geometry() { this.#live();return this.#geometry; }
    // CS 재사용/옵션 변경에도 같은 장기 카메라/보정 기준값을 빌린다.
    projection() { this.#live();return this.#projection; }
    // 현재 배치 모드는 고정 링과 공통 CS 반경을 선택한다.
    get geometryMode() { this.#live();return this.#scalars[0]; }
    set geometryMode(value) { this.#live();this.#scalars[0]=value>>>0; }
    // 원격 존의 현재 그림 TYPE이며 조회가 초기161로 되돌리지 않는다.
    get zoneGlyphType() { this.#live();return this.#scalars[1]; }
    set zoneGlyphType(value) { this.#live();this.#scalars[1]=value>>>0; }
    // 참가자 그림/카메라 검색이 공유하는 현재 TYPE다.
    get participantType() { this.#live();return this.#scalars[2]; }
    set participantType(value) { this.#live();this.#scalars[2]=value>>>0; }
    // 전투섬 그림의 TYPE는 참가자/존과 독립이다.
    get battleType() { this.#live();return this.#scalars[3]; }
    set battleType(value) { this.#live();this.#scalars[3]=value>>>0; }
    // 진단이 정상 복귀하면 현재 물리를 다시 사용하며 Client 최종 반납 뒤 쓰기는 막는다.
    #assert(assertion,expression,line) { if(typeof assertion!=='function')throw new Error('CS 원문 Ch.cpp 진단 장치 미연결');assertion(expression,line);this.#live(); }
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
    // current0은 packet보다 먼저 반환한다. 현재 subscriber가 맞으면 len 관문 없이 NUL까지 BYTE별로 복사한다.
    receivePeerAddress(packet) {
        this.#live();if(!this.#current)return;const participant=read(packet,4,1),subscriber=read(this.participant(participant),4);if(subscriber!==read(packet,5))return;
        let source=10,destination=0;const address=this.participant(read(packet,4,1)).subarray(PEER_ADDRESS); // 번호와 current CS를 원문 두 번째 위치에서 다시 읽는다.
        for(;;) { const value=read(packet,source++,1);if(destination>=address.length)throw new RangeError('참가자 주소의 실제44BYTE 꼬리 쓰기 범위');address[destination++]=value;if(!value)return; } // 겹친 입력도 사본 없이 현재 BYTE를 먼저 읽는다.
    }
    // active/비영 관문 없이0..39의 첫 subscriber 일치다. 실제0번과 미발견 null을 구별한다.
    findParticipantBySubscriber(subscriber) { this.#live();subscriber>>>=0;for(let index=0;index<CHALLENGE_PARTICIPANTS;index++)if(read(this.participant(index),4)===subscriber)return index;return null; } // 각 현재 기록의 DWORD를 배열 순서로 읽는다.
    // 진단 복귀 뒤 현재 참가자의 이름40BYTE 뷰만 반환하며 문자열 내용/NUL을 먼저 읽지 않는다.
    participantNameBytes(participant,assertion) { this.#live();participant|=0;if(participant<1||participant>=40)this.#assert(assertion,'pId > 0 && pId < CL_NUM_CHAL_PLAYERS',0x48c);const record=this.participant(participant>>>0);return read(record,0x64,1)&1?record.subarray(0x26,0x26+40):EMPTY_NAME; }
    // 현재 전투의 여덟 playerId가 정확히0인 개수다. active 조건을 앞에 추가하지 않는다.
    freeBattleSlots(battle) { this.#live();const record=this.battle(battle);let count=0;for(let slot=0;slot<8;slot++)if(!read(record,0x38+slot*4))count++;return count; } // 한 번 고정한 같은 전투 기록을 순회한다.
    // 무효 인덱스의 진단은 current CS 조회보다 먼저이며 복귀해도 잘못된 배열은 접근하지 않는다.
    updateBattleVersionBounds(battle,assertion) { this.#live();battle|=0;if(battle<0||battle>=10){this.#assert(assertion,'bId >= 0 && bId < CL_NUM_CHAL_BATTLES',0x45a);throw new RangeError('CS 버전 집계의 실제 전투10칸 범위');}this.updateBattleVersionBoundsIn(this.bytes(),battle,assertion); }
    // 진단 callback이 current를 바꿔도 전달받은 같은 CS/전투/참가자 물리에 집계한다.
    updateBattleVersionBoundsIn(cs,battle,assertion) {
        this.#live();battle|=0;if(battle<0||battle>=10)this.#assert(assertion,'bId >= 0 && bId < CL_NUM_CHAL_BATTLES',0x45a);
        if(!(cs instanceof Uint8Array)||cs.length!==CHALLENGE_BYTES||battle<0||battle>=10)throw new RangeError('CS 버전 집계의 실제 캡처 기록 범위');
        const record=cs.subarray(CHALLENGE_BATTLE_OFFSET+battle*CHALLENGE_BATTLE_BYTES,CHALLENGE_BATTLE_OFFSET+(battle+1)*CHALLENGE_BATTLE_BYTES);if(!(read(record,0,1)&1))this.#assert(assertion,'b->isValid()',0x45d);let maximum=0xffffffff,minimum=0x100;
        for(let slot=0;slot<8;slot++) { // 참가자 active를 검사하지 않고 각 상한WORD 뒤 하한WORD를 현재 순서로 읽는다.
            const participant=read(record,0x38+slot*4);if(!participant)continue;if(participant>=CHALLENGE_PARTICIPANTS)throw new RangeError('CS 버전 집계의 실제 참가자40칸 범위');const peer=cs.subarray(CHALLENGE_PARTICIPANT_OFFSET+participant*CHALLENGE_PARTICIPANT_BYTES,CHALLENGE_PARTICIPANT_OFFSET+(participant+1)*CHALLENGE_PARTICIPANT_BYTES),upper=read(peer,0xb4,2);if((maximum|0)<=upper)maximum=upper;const lower=read(peer,0xb2,2);if(lower<=minimum)minimum=lower;
        }
        put(record,0x1c,minimum);put(record,0x18,maximum);
    }
    // World 전환이 아니라 최종 Client 반납에서만 모든 CS 할당과 장치 참조를 놓는다.
    dispose() { if(this.#disposed)return;this.#disposed=true;this.#allocations.clear();this.#geometry=this.#projection=this.#scalars=this.#allocate=null; }
}
