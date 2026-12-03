// CCh 참가자 지정 필드/전투 버전·master/삭제를 현재 물리/실제 송신에 연결한다. 근거: ChallengeParticipants.cpp.
import {initializeRootParticipant} from './participant-state.js';
import {RootChallengeDirectoryView} from './root-directory.js';
import {readRootField as read,putRootField as put,rootTextBytes,putRootText,needRootChallenge as need} from './challenge-detail.js';

// 현대 CPP UTF-8 이름을 로그 문자열로 해석한다. 실제 wire/저장 이름은 raw BYTE를 유지한다.
const logText=(bytes)=>new TextDecoder().decode(bytes);
// hook 문자열의 전체 UTF-8/raw 폭을 검사할 때 첫NUL 뒤도 포함한다. PutText는 그 뒤 별도 첫NUL 규칙을 적용한다.
function stringBytes(text) { const bytes=typeof text==='string'?new TextEncoder().encode(text):text;if(!(bytes instanceof Uint8Array))throw new TypeError('R 참가자의 실제 주소 문자열 BYTE');return bytes; }
// 원문의188BYTE 생성자 뒤 marked/주소·버전/레벨 후속 필드를 쓴다.
export function rootInitializePlayer(runtime,challenge,participant,request) {
    const player=runtime.player(challenge,participant),name=rootTextBytes(request,46),point=runtime._store.geometry().grid[participant];if(!(point instanceof Float32Array)||point.length!==2)throw new RangeError('R 참가자 현재 grid40칸/float2 물리');const position=new Uint8Array(point.buffer,point.byteOffset,8).slice();
    initializeRootParticipant(player,participant,read(request,11),name,request.subarray(20,26),request.subarray(26,36),position,read(request,37),runtime._hooks.participantClock);
    if(need(runtime._hooks.markedSubscriber)(read(request,11)))put(player,0x74,1,1);const connection=new RootChallengeDirectoryView(runtime._store.bytes(challenge)).transceiver(participant),address=stringBytes(need(runtime._hooks.addressText)(runtime._transport.connection(connection).address,false));if(address.length+1>30)throw new RangeError('R 참가자 주소의 실제30BYTE 범위');putRootText(player,8,address);
    put(player,0xb0,read(request,4,2),2);put(player,0xb2,read(request,6,2),2);put(player,0xac,read(request,10,1));put(player,0xb4,read(request,8,2),2);put(player,0x5e,read(request,36,1),1);
}
// 현재 전투8명의+b4 최대값/-1 초깃값과+b2 최소256을 원문 signed 비교로 쓴다.
export function rootRecalculateBattleVersions(runtime,challenge,battle) {
    battle>>>=0;if(battle>=10)runtime.assertion('bId >= 0 && bId < CL_NUM_CHAL_BATTLES',1104);if(!(read(runtime.battle(challenge,battle),0)&1))runtime.assertion('b->isValid()',1107);let maximum=0xffffffff,minimum=256;
    // 각 현재 명단을 다시 읽으며 참가자/레벨의 추정 필터를 추가하지 않는다.
    for(let slot=0;slot<8;slot++){const participant=read(runtime.battle(challenge,battle),0x20+slot*4);if(!participant)continue;const player=runtime.player(challenge,participant),value=read(player,0xb4,2);if((value|0)>=(maximum|0))maximum=value;minimum=Math.min(minimum,read(player,0xb2,2));}
    put(runtime.battle(challenge,battle),0x18,maximum);put(runtime.battle(challenge,battle),0x1c,minimum);
}
// 현재8명에서 master를 고르고 실제 알림/ready·설명을 원문 순서로 초기화한다.
export async function rootUpdateBattleMaster(runtime,challenge,battle) {
    let candidate=-1,masters=0;
    // 진단 callback이 복귀해도 이번 참가자의 flags snapshot으로 master/후보를 판정한다.
    for(let slot=0;slot<8;slot++){const participant=read(runtime.battle(challenge,battle),0x20+slot*4);if(!participant)continue;const flags=read(runtime.player(challenge,participant),0x64);if(!(flags&1))runtime.assertion('p->isValid()',5555);if(flags&4)masters++;else if(candidate===-1&&!(flags&0x800))candidate=participant|0;}
    if(masters>1)runtime.assertion('foundMaster <= 1',5565);if(masters)return;
    if(candidate!==-1){const player=runtime.player(challenge,candidate);put(player,0x64,read(player,0x64)|4);await runtime.broadcast(challenge,runtime.invoke('playerChange',challenge,candidate));}
    const record=runtime.battle(challenge,battle);record.fill(0,0x10c,0x14c);record[0x40]=0;record.fill(0,0x41,0xe1);
    // 새 master 선택 뒤 각 현재 참가자의 ready 비트만 내리고 해당 현재 전투에 변경을 보낸다.
    for(let slot=0;slot<8;slot++){const participant=read(runtime.battle(challenge,battle),0x20+slot*4);if(!participant)continue;const player=runtime.player(challenge,participant);put(player,0x64,read(player,0x64)&~0x2000);await runtime.sendBattle(challenge,battle,runtime.invoke('playerChange',challenge,participant));}
    runtime.battle(challenge,battle)[0xe1]=0;await runtime.broadcast(challenge,runtime.invoke('battleDescription',challenge,battle));
}
// 유효성·현재 전투 슬롯 제거/버전/master→현재 로그→188BYTE 전체 지우기를 수행한다.
export async function rootDeletePlayer(runtime,challenge,participant) {
    participant>>>=0;if(!participant||participant>=40)runtime.assertion('0 < pId && pId < CL_NUM_CHAL_PLAYERS',1167);if(!participant||participant>=40){need(runtime._hooks.log)(9,'Cannot delete illegal player number '+participant+'\n');return;}
    let player=runtime.player(challenge,participant);if(runtime._state.assertions&&!(read(player,0x64)&1))runtime.assertion('p->isValid()',1175);if(!(read(player,0x64)&1)){need(runtime._hooks.log)(9,'Cannot delete invalid player number '+participant+'\n');return;}
    const battle=read(player,0xa4);if(battle){const slot=read(player,0xa8);if(slot>=8)throw new RangeError('R 전투의 실제8칸 참가자 범위');put(runtime.battle(challenge,battle),0x20+slot*4,0);await runtime.invoke('recalculateBattleVersions',challenge,battle);await runtime.invoke('updateBattleMaster',challenge,battle);}
    player=runtime.player(challenge,participant);const flags=read(player,0x64),reason=flags&0x80?'newchal':flags&0x20?'battle':'disconnect';need(runtime._hooks.log)(0,'Logout by "'+logText(rootTextBytes(player,0x26))+'"['+read(player,4)+']: '+reason+'\n');player.fill(0);
}

// 실제 참가자 본문만 runtime의 선택된 호출 이름에 연결하는 함수 표다.
export const ROOT_CHALLENGE_PARTICIPANT_OPERATIONS=Object.freeze({initializePlayer:rootInitializePlayer,recalculateBattleVersions:rootRecalculateBattleVersions,updateBattleMaster:rootUpdateBattleMaster,deletePlayer:rootDeletePlayer});
