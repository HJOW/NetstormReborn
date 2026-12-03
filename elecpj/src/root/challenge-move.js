// CCh 이동/전투 입장의 검증·명단 변경·현재 송신 순서를 보존한다. 근거: cpppj/src/root/ChallengeMove.cpp.
import {readRootField as read,putRootField as put,copyRootBytes as copy,rootChallengePacket as packet,writeRootChallengeHeader as header,supplyRootAllocationInput,needRootChallenge as need} from './challenge-detail.js';

// 실제 CCh의 DWORD 주소 계산이며 논리10칸 관문과 다르다.
const atBattle=(battle)=>(8+Math.imul(battle,344))>>>0;
// 현재8자리의0 개수만 센다. 참가자의 활성 여부는 다른 부모가 검사한다.
function freeSlots(record) { let count=0;for(let slot=0;slot<8;slot++)if(!read(record,0x20+slot*4))count++;return count; }
// 입력8BYTE의 자동 절삭을 막고 원문 좌표 두DWORD를 그대로 빌린다.
function positionBytes(input) { if(input.length<12)throw new RangeError('R 이동 좌표의 실제8BYTE 물리 범위');return input.subarray(4,12); }

// 지역25h의 미작성4/5BYTE를 실제 host 입력으로 보존한 뒤 상태WORD만 쓴다.
export async function rootSailResult(runtime,challenge,participant,status) { const reply=packet(0x25,8,8);supplyRootAllocationInput(reply,runtime._hooks.allocate);header(reply,0x25,8);put(reply,6,status,2);await runtime.send(challenge,participant,reply); }
// 실제 명단의 valid/flag200을 세되 폐기 외부 클라이언트 검증을 실행하지 않는다.
export function rootCountBattlePirates(runtime,challenge,battle) {
    battle>>>=0;if(battle<1||battle>9)runtime.assertion('bId > 0 && bId < CL_NUM_CHAL_BATTLES',2178);const at=atBattle(battle),bytes=runtime._store.bytes(challenge);let count=0;
    if(!(read(bytes,at)&1)){need(runtime._hooks.log)(9,'ERROR in countPirates: battle '+(battle|0)+' is not valid!\n');return count;}
    // 명단의 비영 참가자만 검사하며 invalid 로그 뒤에도 다음 현재 슬롯을 읽는다.
    for(let slot=0;slot<8;slot++){const member=read(bytes,(at+0x20+slot*4)>>>0);if(!member)continue;const flags=read(runtime.player(challenge,member),0x64);if(!(flags&1))need(runtime._hooks.log)(9,'ERROR in countPirates: player '+(member|0)+' is not valid!\n');else if(flags&0x200)count++;}
    return count;
}
// 원문의 유효 진단이 복귀하면 같은 참가자의 현재 master bit4를 다시 읽는다.
export function rootHasBattleMaster(runtime,challenge,battle) {
    const at=atBattle(battle),bytes=runtime._store.bytes(challenge);
    // 실제 현재8명의 첫 master에서 즉시 반환한다.
    for(let slot=0;slot<8;slot++){const member=read(bytes,(at+0x20+slot*4)>>>0);if(!member)continue;const player=runtime.player(challenge,member);if(!(read(player,0x64)&1))runtime.assertion('p->isValid()',5537);if(read(player,0x64)&4)return true;}
    return false;
}
// 요청 검증이 끝난 뒤에만 기존 소속을 제거하고 현재 명단/버전·옵션을 전송한다.
export async function rootMoveParticipant(runtime,challenge,participant,request) {
    participant>>>=0;const player=runtime.player(challenge,participant);let destination=null;
    if(read(request,12,1)){
        // 실패 응답이 완료된 뒤 현재 PlayerChange를 보내며 기존 소속은 보존한다.
        const validate=async()=>{
            const battle=read(request,12,1);if(battle>=10){need(runtime._hooks.log)(9,'Invalid battle id in RequestSailTo. pId == '+participant+', battleId == '+battle+'\n');await runtime.invoke('sailResult',challenge,participant,2);return false;}const slot=read(request,13,1);
            if(slot>=8){need(runtime._hooks.log)(9,'Invalid battle slot in RequestSailTo. pId == '+participant+', slot == '+slot+'\n');await runtime.invoke('sailResult',challenge,participant,3);return false;}
            destination=battle;const record=runtime.battle(challenge,battle);if(!(read(record,0)&1)){await runtime.invoke('sailResult',challenge,participant,4);return false;}
            // 금지 subscriber16개는 끝에서 앞으로 읽으며0도 비교한다.
            for(let remaining=16;remaining;remaining--)if(read(record,0x10c+(remaining-1)*4)===read(player,4)){await runtime.invoke('sailResult',challenge,participant,1);return false;}
            const free=freeSlots(record);runtime.invoke('countBattlePirates',challenge,battle);if(!free||read(record,0x20+slot*4))return false;
            if(read(player,0x64)&0x400){const emptyName=new Uint8Array(1),extended=!(read(player,0xb0,2)<7&&read(player,0xb2,2)<2);await runtime.invoke('message',challenge,participant,runtime._options.badVersionNoBattle??'~w~3~EYou cannot join until you install the current Netstorm 11.01 build.\n',emptyName,extended);return false;}
            if(free!==8&&((read(player,0xb2,2)|0)<(read(record,0x18)|0)||(read(record,0x1c)|0)<(read(player,0xb4,2)|0))){await runtime.invoke('sailResult',challenge,participant,6);return false;}return true;
        };
        if(!await validate()){await runtime.send(challenge,participant,runtime.invoke('playerChange',challenge,participant));return;}
    }
    if(read(player,0xa4)){
        const old=read(player,0xa4),slot=read(player,0xa8),bytes=runtime._store.bytes(challenge);put(bytes,(atBattle(old)+0x20+Math.imul(slot,4))>>>0,0);await runtime.invoke('recalculateBattleVersions',challenge,read(player,0xa4));await runtime.invoke('updateBattleMaster',challenge,read(player,0xa4));put(player,0xa4,0);put(player,0xa8,0);put(player,0x64,read(player,0x64)&0xffff5ff9);
    }
    if(!read(request,12,1)){copy(player,0x9c,positionBytes(request));await runtime.broadcast(challenge,runtime.invoke('playerChange',challenge,participant));return;}
    if(destination===null){runtime.assertion('b',3121);throw new RangeError('R 이동의 원문 NULL 목적 전투 읽기 거부');}const free=freeSlots(runtime.battle(challenge,destination)),bytes=runtime._store.bytes(challenge),at=(atBattle(destination)+0x20+read(request,13,1)*4)>>>0;
    if(read(bytes,at))runtime.assertion('!playerIds[slot]',446);put(bytes,at,participant);await runtime.invoke('recalculateBattleVersions',challenge,read(request,12,1));if(!(read(player,0x64)&0x800)&&(free===8||!runtime.invoke('hasBattleMaster',challenge,read(request,12,1))))put(player,0x64,read(player,0x64)|4);
    put(player,0xa4,read(request,12,1));put(player,0xa8,read(request,13,1));copy(player,0x9c,positionBytes(request));await runtime.broadcast(challenge,runtime.invoke('playerChange',challenge,participant));const battle=read(player,0xa4),record=runtime.battle(challenge,battle);
    // 자기 자신을 포함한 현재 전투의 비영8명 변경을 새 참가자에게 차례로 보낸다.
    for(let slot=0;slot<8;slot++){const member=read(record,0x20+slot*4);if(member)await runtime.send(challenge,participant,runtime.invoke('playerChange',challenge,member));}
    const length=read(record,0x40,1),options=packet(0x67,length+7);put(options,4,read(player,0xa4,1),1);put(options,5,length,2);copy(options,7,record.subarray(0x41,0x41+length));await runtime.send(challenge,participant,options);
}

// 실제 이동/조회/오류 응답 본문만 최종 고정 함수 표에 공급한다.
export const ROOT_CHALLENGE_MOVE_OPERATIONS=Object.freeze({sailResult:rootSailResult,countBattlePirates:rootCountBattlePirates,hasBattleMaster:rootHasBattleMaster,moveParticipant:rootMoveParticipant});
