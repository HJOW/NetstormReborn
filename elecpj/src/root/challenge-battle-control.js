// CCh 전투 제어 수신·옵션/설명의 현재 바이트와 통지 순서를 보존한다. 근거: cpppj/src/root/ChallengeBattleControl.cpp.
import {readRootField as read,putRootField as put,copyRootBytes as copy,rootTextBytes,rootChallengePacket as packet,needRootChallenge as need} from './challenge-detail.js';

// 원문 DWORD 주소 계산은 논리10칸 관문과 다르며 실제 CCh 물리만 검사한다.
const battleOffset=(battle)=>(8+Math.imul(battle,344))>>>0;
// DWORD 오프셋 덧셈도 x86의 모듈러 폭을 유지한다.
const advance=(at,length)=>(at+length)>>>0;
// memcpy의 실제 입력 구간만 빌린다. JS subarray의 자동 절삭을 허용하지 않는다.
function controlBytes(bytes,at,length) { if(at>bytes.length||length>bytes.length-at)throw new RangeError('R 전투 제어의 실제 CCh/입력 물리 범위');return bytes.subarray(at,at+length); }
// 로그는 현대 CPP UTF-8 계약으로 해석하고 wire/레코드 이름은 raw BYTE로 유지한다.
function violation(operation,participant,reason,player) { return 'HACK ATTEMPT in '+operation+': player '+participant+' '+reason+'\nName="'+new TextDecoder().decode(rootTextBytes(player,0x26))+'", subId='+(read(player,4)|0)+'\n'; }
// 각 수신 타입의 원문 진단 줄과 실제 본문 이름을 고정한다. 미이식 본문은 invoke가 명시 거부한다.
const CONTROL=Object.freeze({16:[1333,null],30:[1409,'moveParticipant'],31:[1424,'readyParticipant'],103:[1455,'battleOptions'],104:[1471,'queryBattleOptions'],113:[1487,'updateBattleDescription'],131:[1349,'adminCommand'],135:[1365,'command']});

// 종료/CHAL 진단 뒤 signed 존·현재 CCh 관문을 적용하고 같은 mutable packet을 하위에 전달한다.
export async function rootReceiveBattleControl(runtime,type,sender,input) {
    type&=255;sender>>>=0;if(runtime._state.exitRequested){need(runtime._transport.lifecycle().exit)(0);throw new Error('R 전투 제어 _exit 장치가 복귀했습니다');}const operation=CONTROL[type];if(!(runtime._state.modeFlags&4))need(runtime._transport.lifecycle().assertion)('smModeFlags & smCHAL','c:\\ns\\r\\r.cpp',operation?.[0]??1487);
    const zone=(sender|0)>>8;if(zone<=0||zone>=runtime._state.challengeStateCount)return;const current=runtime._state.challenges[zone];if(!current)return;const participant=sender&255;
    if(type===0x10){put(runtime._store.bytes(current),0x2b78,read(input,4)?1:0);return;}if(!operation)throw new Error('등록하지 않은 R 전투 제어 타입');await runtime.invoke(operation[1],current,participant,input);
}
// 소속/master 관문 뒤 실제 옵션 길이만 복사하고 모든 현재 참가자의 bit2/통지를 갱신한다.
export async function rootBattleOptions(runtime,challenge,participant,input) {
    const player=runtime.player(challenge,participant),at=battleOffset(read(player,0xa4)),bytes=runtime._store.bytes(challenge);need(runtime._hooks.log)(0,'Battle Command by '+(read(player,0xa4)|0)+' to '+read(input,4,1)+'\n');
    if(!read(player,0xa4)){need(runtime._hooks.log)(9,violation('handleChalBattleOptions',participant,'is not in a battle',player));return;}
    if(read(player,0xa4)!==read(input,4,1)){need(runtime._hooks.log)(9,violation('handleChalBattleOptions',participant,'is not in battle '+read(input,4,1),player));return;}
    if(!(read(player,0x64)&4)){need(runtime._hooks.log)(9,violation('handleChalBattleOptions',participant,'is not the master.',player));return;}
    const length=read(input,5,2);if(length<=160){copy(bytes,advance(at,0x41),controlBytes(input,7,length));put(bytes,advance(at,0x40),read(input,5,1),1);}else need(runtime._hooks.log)(9,'ERROR in handleChalBattleOptions: option data too long\n[bufferLen == 160, optionLen == '+length+']\n');
    // 최초 자기 전투 위치를 유지하되 await 뒤 다음 현재 명단과 요청 전투BYTE를 다시 읽는다.
    for(let slot=0;slot<8;slot++){const member=read(bytes,advance(at,0x20+slot*4));if(!member)continue;const record=runtime.player(challenge,member);put(record,0x64,read(record,0x64)&~2);const change=runtime.invoke('playerChange',challenge,member);await runtime.sendBattle(challenge,read(input,4,1),change);}
    await runtime.sendBattle(challenge,read(input,4,1),input);
}
// 요청 전투가 유효하면 소속/master/보관 길이와 무관하게160BYTE 전체를67h로 응답한다.
export async function rootQueryBattleOptions(runtime,challenge,participant,input) {
    const at=battleOffset(read(input,4,1)),bytes=runtime._store.bytes(challenge);if(!(read(bytes,at)&1)){need(runtime._hooks.log)(9,'ERROR in handleChalBattleQueryOptions: battle '+read(input,4,1)+' not valid.\n');return;}const reply=packet(0x67,167);put(reply,4,read(input,4,1),1);put(reply,5,160,2);copy(reply,7,controlBytes(bytes,advance(at,0x41),160));await runtime.send(challenge,participant,reply);
}
// 관리자 예외/marked 관문과 자기 전투 쓰기를 보존하고 입력71h를 전체 방송한다.
export async function rootUpdateBattleDescription(runtime,challenge,participant,input) {
    const player=runtime.player(challenge,participant),at=battleOffset(read(player,0xa4)),bytes=runtime._store.bytes(challenge);
    if(!read(player,0xa4)&&player[0x75]!==1){need(runtime._hooks.log)(9,violation('handleChalBattleUpdate',participant,'is not in a battle',player));return;}
    if(read(player,0xa4)!==read(input,4,1)&&player[0x75]!==1){need(runtime._hooks.log)(9,violation('handleChalBattleUpdate',participant,'is not in battle '+read(input,4,1),player));return;}
    if(!(read(player,0x64)&4)&&player[0x75]!==1){need(runtime._hooks.log)(9,violation('handleChalBattleUpdate',participant,'is not the master.',player));return;}
    if(player[0x74]&&player[0x75]!==1)return;const length=read(input,9,1);if(length<=41){copy(bytes,advance(at,0xe1),controlBytes(input,10,length));put(bytes,advance(at,0xe0+length),0,1);}else need(runtime._hooks.log)(9,'ERROR in handleChalBattleUpdate: desc too long\n[bufferLen == 41, optionLen == '+length+']\n');await runtime.broadcast(challenge,input);
}

// 실제 제어 본문만 고정 함수 표에 제공한다. 나머지 이동/준비/관리 본문은 별도 단위다.
export const ROOT_CHALLENGE_CONTROL_OPERATIONS=Object.freeze({receiveBattleControl:rootReceiveBattleControl,battleOptions:rootBattleOptions,queryBattleOptions:rootQueryBattleOptions,updateBattleDescription:rootUpdateBattleDescription});
