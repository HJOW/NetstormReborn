// CPP ClientChallengeGlobals의 현재 CS·좌표/투영·조회와 독립 가변 배열/이미지를 Client 수명에 보유한다.
import {CHALLENGE_BYTES,CHALLENGE_BATTLE_OFFSET,CHALLENGE_BATTLE_BYTES,CHALLENGE_BATTLES,CHALLENGE_PARTICIPANT_OFFSET,CHALLENGE_PARTICIPANT_BYTES,CHALLENGE_PARTICIPANTS,createChallengeGeometry,constructChallengeState,resetChallengeState} from './raw-challenge-state.js';
import {MetaProjectionState} from './native-meta-projection.js'; // 기록 Reset과 독립인 같은 초기 카메라/기준값이다.
import {RawImage} from '../../../webpj/www/ui/raw-image.js'; // 기존 제품의 같은 crop/RLE 본문을 CS 이미지에도 사용한다.

const EMPTY_NAME=Uint8Array.of(0),PEER_ADDRESS=0x1a0; // 비활성 이름의 정적 NUL과 참가자460BYTE 중 주소44BYTE 꼬리다.
// 선택된 현재 비정렬 필드만 읽고 미선택 packet/CS를 앞에서 요구하지 않는다.
function read(bytes,at,width=4) { if(!(bytes instanceof Uint8Array)||at>bytes.length||width>bytes.length-at)throw new RangeError('CS 조회의 실제 필드 읽기 범위');let value=0;for(let byte=0;byte<width;byte++)value|=bytes[at+byte]<<(byte*8);return value>>>0; } // 낮은 BYTE부터 지정 폭만 조합한다.
// 지정 DWORD만 쓰며 인접 기록과 앞선 부분 쓰기를 보존한다.
function put(bytes,at,value) { if(at>bytes.length||4>bytes.length-at)throw new RangeError('CS 버전의 실제 DWORD 쓰기 범위');for(let byte=0;byte<4;byte++)bytes[at+byte]=value>>>(8*byte); } // x86 네 BYTE 순서로 기록한다.

// JS가 복구 가능한 할당 RangeError를 원문 nothrow의 NULL로 바꾸며 다른 장치 예외는 보존한다.
function allocateChallenge(size) { try{return new Uint8Array(size);}catch(error){if(error instanceof RangeError)return null;throw error;} }

// 전체 선검사 없이 DWORD 뒤 남은 BYTE를 복사하며 실패 전 접두 쓰기와 겹침을 보존한다.
function copyImageBytes(target,source,length) {
    let at=0;
    for(let words=length>>>2;words;words--,at+=4)put(target,at,read(source,at)); // 한 DWORD는 먼저 전부 읽고 목적지 네 BYTE 범위를 확인한다.
    for(let bytes=length&3;bytes;bytes--,at++){const value=read(source,at,1);if(at>=target.length)throw new RangeError('CS Image의 실제 BYTE 쓰기 범위');target[at]=value;} // 나머지 BYTE도 source를 먼저 읽는다.
}

// 현재 포인터를 임의 호스트 주소로 바꾸지 않고 같은 할당 토큰/버퍼를 보유한다.
export class ClientChallengeGlobals {
    #current=0;#nextToken=1;#allocations=new Map(); // 현재 DWORD·단조 토큰과 옛 할당까지 유지하는 실제 저장소다.
    #geometry=createChallengeGeometry();#allocate;#disposed=false; // 같은 Client의 공통 좌표와 실제 할당 장치/최종 수명이다.
    #projection=new MetaProjectionState();#scalars=Uint32Array.of(0,161,108,109,52,53); // 현재 투영과 geometryMode/존/참가자/전투·두 Animator TYPE의 실제 DWORD다.
    #arrays=new Map();#nextArrayToken=1;#allocateArray; // CS와 별도인 가변 배열 주소공간·단조 DWORD 토큰·실제 할당 장치다.
    // allocate/allocateArray는 실패 관측용 실제 공급자다. 제품은 같은 크기의 Uint8Array를 만들며 생성 자체는 CS를 할당하지 않는다.
    constructor({allocate=allocateChallenge,allocateArray=allocate}={}) { if(typeof allocate!=='function'||typeof allocateArray!=='function')throw new TypeError('CS 실제 할당 장치 필요');this.#allocate=allocate;this.#allocateArray=allocateArray; }
    // 최종 Client 반납 뒤에는 남은 외부 참조로 이전 할당을 다시 사용하지 못한다.
    #live() { if(this.#disposed)throw new Error('반납한 Client CS owner'); }
    // 같은 현재DWORD만 읽고 쓰며 별도 성공/준비 비트는 만들지 않는다.
    get current() { this.#live();return this.#current; }
    // 현재 DWORD를 부호 없는 32비트 값으로 저장한다.
    set current(value) { this.#live();this.#current=value>>>0; }
    // CS 객체를 다시 만들거나 Reset해도 같은 물리 좌표를 반환한다.
    geometry() { this.#live();return this.#geometry; }
    // CS 재사용/옵션 변경에도 같은 장기 카메라/보정 기준값을 빌린다.
    projection() { this.#live();return this.#projection; }
    // 현재 배치 모드는 고정 링과 공통 CS 반경을 선택한다.
    get geometryMode() { this.#live();return this.#scalars[0]; }
    // 고정 링과 반경 선택에 쓰는 배치 모드를 저장한다.
    set geometryMode(value) { this.#live();this.#scalars[0]=value>>>0; }
    // 원격 존의 현재 그림 TYPE이며 조회가 초기161로 되돌리지 않는다.
    get zoneGlyphType() { this.#live();return this.#scalars[1]; }
    // 원격 존 그림의 TYPE 번호를 저장한다.
    set zoneGlyphType(value) { this.#live();this.#scalars[1]=value>>>0; }
    // 참가자 그림/카메라 검색이 공유하는 현재 TYPE다.
    get participantType() { this.#live();return this.#scalars[2]; }
    // 참가자 그림과 카메라 검색에 쓰는 TYPE 번호를 저장한다.
    set participantType(value) { this.#live();this.#scalars[2]=value>>>0; }
    // 전투섬 그림의 TYPE는 참가자/존과 독립이다.
    get battleType() { this.#live();return this.#scalars[3]; }
    // 전투섬 그림의 TYPE 번호를 저장한다.
    set battleType(value) { this.#live();this.#scalars[3]=value>>>0; }
    // 섬 Rig의 현재 TYPE52이며 CS Reset에서도 변경값을 보존한다.
    get islandAnimatorType() { this.#live();return this.#scalars[4]; }
    // 섬 Rig에 쓰는 TYPE 번호를 저장한다.
    set islandAnimatorType(value) { this.#live();this.#scalars[4]=value>>>0; }
    // 카메라 Rig의 별도 현재 TYPE53을 같은 Client 수명에 저장한다.
    get cameraAnimatorType() { this.#live();return this.#scalars[5]; }
    // 카메라 Rig에 쓰는 TYPE 번호를 저장한다.
    set cameraAnimatorType(value) { this.#live();this.#scalars[5]=value>>>0; }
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
    // 현재 CS 참가자의 섬 객체 DWORD를 그대로 읽어 번개와 카메라의 부모 조회에 사용한다.
    participantObject(index) { return read(this.participant(index),0xb8); }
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
    // 현재 CS와 독립인 size_t 할당이다. 실패는 토큰을 소비하지 않고 공급자가 준 미작성 BYTE를 보존한다.
    allocateArray(size) {
        this.#live();if(!this.#nextArrayToken)throw new RangeError('CS 가변 배열 토큰 소진');
        if(typeof size!=='bigint'&&(typeof size!=='number'||!Number.isFinite(size)))throw new TypeError('CS 배열의 실제 size_t 필요');
        const nativeSize=BigInt.asUintN(64,typeof size==='bigint'?size:BigInt(Math.trunc(size)));if(nativeSize>BigInt(Number.MAX_SAFE_INTEGER))return 0;
        const bytes=this.#allocateArray(Number(nativeSize));this.#live();if(bytes===null)return 0;
        if(!(bytes instanceof Uint8Array)||bytes.length!==Number(nativeSize))throw new RangeError('CS 배열의 실제 할당 BYTE 폭 불일치');
        const token=this.#nextArrayToken;this.#arrays.set(token,bytes);this.#nextArrayToken=(token+1)>>>0;return token;
    }
    // 실제0BYTE 할당도 유효한 토큰이며 미등록/해제 포인터를 빈 배열로 바꾸지 않는다.
    arrayBytes(token) { this.#live();token>>>=0;const bytes=this.#arrays.get(token);if(!token||!bytes)throw new Error('CS 가변 배열의 실제 할당 미등록');return bytes; }
    // 두 현재 포인터의 free가 모두 끝나야 헤더를 지운다. 둘째 실패는 첫 free와 원래 헤더를 남긴다.
    clearArray(header) {
        this.#live();if(!(header instanceof Uint8Array)||header.length<16)throw new RangeError('CS 가변 배열의 실제16BYTE 헤더 부족');
        for(const at of [0,4]) { const token=read(header,at);if(token&&!this.#arrays.delete(token))throw new Error('CS 가변 배열 free의 실제 할당 미등록'); } // NULL만 건너뛰며 같은 토큰의 중복 해제를 숨기지 않는다.
        for(const at of [0,4,12,8])put(header,at,0); // 이미지의 +10을 포함한16BYTE 뒤 꼬리는 그대로 둔다.
    }
    // 먼저 두 포인터를 지운 뒤 현재 source를 읽는 깊은 복사다. 자기 복사는 크기0/옛 shapeSize를 남긴다.
    copyImage(target,source,assertion) {
        this.#live();this.clearArray(target);put(target,8,read(source,8));put(target,12,read(source,12));
        if(read(source,0)) {
            const width=read(source,8),height=read(source,12);
            if(read(target,0)){if(typeof assertion!=='function')throw new Error('Image.cpp 실제 진단 미연결');assertion('imageBits == NULL',0x37);this.#live();}
            const length=Math.imul(width,height)>>>0,token=this.allocateArray(length);put(target,12,height);put(target,0,token);put(target,8,width);const input=this.arrayBytes(read(source,0)),output=this.arrayBytes(token);copyImageBytes(output,input,length);
        }
        if(read(source,4)){const length=read(source,16);put(target,16,length);if((length|0)>0){const token=this.allocateArray(length),currentLength=read(target,16);put(target,4,token);const input=this.arrayBytes(read(source,4)),output=this.arrayBytes(token);copyImageBytes(output,input,currentLength);}}
    }
    // 값으로 받은 bitmap을 같은 RawImage로 바꾸되 기존 두 포인터를 선행 ClearArray하지 않는다.
    convertImage(target,bitmap,crop,assertion) {
        this.#live();const input={width:bitmap.width|0,height:bitmap.height|0,pixels:Uint8Array.from(bitmap.pixels)}; // 진단이 외곽 원본을 바꿔도 전달된 값/소유 픽셀은 유지한다.
        if(read(target,0)){if(typeof assertion!=='function')throw new Error('CS Image 변환의 실제 진단 미연결');assertion('imageBits == NULL',0x40);this.#live();}
        const size=input.pixels.length;if(size>0xffffffff)throw new RangeError('CS Image 입력의 실제32비트 bitmap 범위');const bits=this.allocateArray(size);put(target,0,bits);put(target,8,input.width);put(target,12,input.height);copyImageBytes(this.arrayBytes(bits),input.pixels,size);
        const image=new RawImage();image.convert(input,crop);put(target,16,image.shapeSize());const shape=this.allocateArray(read(target,16));put(target,4,shape);copyImageBytes(this.arrayBytes(shape),image.shape(),read(target,16));
        put(target,8,image.width());put(target,12,image.height());const currentBits=read(target,0);if(currentBits&&!this.#arrays.delete(currentBits))throw new Error('CS Image 변환의 실제 bitmap free 미등록');put(target,0,0);
    }
    // World 전환이 아니라 최종 Client 반납에서만 모든 CS/가변 할당과 장치 참조를 놓는다.
    dispose() { if(this.#disposed)return;this.#disposed=true;this.#allocations.clear();this.#arrays.clear();this.#geometry=this.#projection=this.#scalars=this.#allocate=this.#allocateArray=null; }
}
