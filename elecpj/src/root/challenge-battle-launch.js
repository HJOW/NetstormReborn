// CCh 전투 시작/재배치의 현재 명단·접속 안내·연결 종료를 보존한다. 근거: cpppj/src/root/ChallengeBattleLaunch.cpp.
import {RootChallengeDirectoryView} from './root-directory.js';
import {readRootField as read,putRootField as put,copyRootBytes as copy,putRootText,rootChallengePacket as packet,writeRootChallengeHeader as header,supplyRootAllocationInput,needRootChallenge as need,rootReachableAddress,rootNeedsReachableAddress} from './challenge-detail.js';

// string은 현대 CPP UTF-8로, wire 문자열은 raw BYTE로 전달한다. 길이 검사는 첫NUL 뒤도 포함한다.
function textBytes(text) { const bytes=typeof text==='string'?new TextEncoder().encode(text):text;if(!(bytes instanceof Uint8Array))throw new TypeError('R 전투 시작의 실제 주소 문자열 BYTE');return bytes; }
// strncpy의 고정32/29BYTE를 모두 쓰고 긴 입력에 임의 NUL을 추가하지 않는다.
function fixedText(output,at,count,text) {
    const bytes=textBytes(text),nul=bytes.indexOf(0),length=nul<0?bytes.length:nul;
    // 첫NUL 뒤는0으로 패딩하며 고정 폭 밖에는 쓰지 않는다.
    for(let index=0;index<count;index++)put(output,at+index,index<length?bytes[index]:0,1);
}
// 현재 CCh의 동일 참가자 연결을 읽는다. 사본 표/이전 token을 재사용하지 않는다.
const connection=(runtime,challenge,participant)=>new RootChallengeDirectoryView(runtime._store.bytes(challenge)).transceiver(participant);
// 원문 float32 위치를 읽거나 쓸 때 같은 비정렬 폭을 사용한다.
const view=(bytes)=>new DataView(bytes.buffer,bytes.byteOffset,bytes.byteLength);

// 실제 R 난수 위치→같은 MoveParticipant를 호출한 뒤 원래 참가자의 임시 bit8만 내린다.
export async function rootSailOut(runtime,challenge,participant,battle,clearStart) {
    const player=runtime.player(challenge,participant);put(player,0x64,read(player,0x64)|8);if(clearStart)put(player,0x64,read(player,0x64)&~0x10);const record=runtime.battle(challenge,battle),center=new Float32Array([view(record).getFloat32(0x10,true),view(record).getFloat32(0x14,true)]),position=runtime.invoke('findPosition',challenge,center,10,10),request=packet(0x1e,14,14);view(request).setFloat32(4,position[0],true);view(request).setFloat32(8,position[1],true);put(request,12,0,1);put(request,13,0,1);await runtime.invoke('moveParticipant',challenge,read(player,0),request);put(player,0x64,read(player,0x64)&~8);
}
// 전체 또는 지정된 참가자(0도 지정 가능)의 현재 명단을 순회해 재배치한다.
export async function rootRepositionBattle(runtime,challenge,battle,participant=null) {
    const record=runtime.battle(challenge,battle);if(!(read(record,0)&1))return;const specified=participant!==null&&participant!==undefined,selected=participant>>>0;
    // 이동이 앞선 명단을 지워도 다음 현재 슬롯을 원문 순서대로 읽는다.
    for(let slot=0;slot<8;slot++){const member=read(record,0x20+slot*4);if(specified?member!==selected:!member)continue;if(!(read(runtime.player(challenge,member),0x64)&1))continue;await runtime.invoke('sailOut',challenge,member,battle,true);await runtime.broadcast(challenge,runtime.invoke('playerChange',challenge,member));}
}
// 실제 참가자 행/seed·master/접속 안내→현재 전체 flush→종료→전투 삭제 순서다.
export async function rootStartBattle(runtime,challenge,battle) {
    const record=runtime.battle(challenge,battle),launch=packet(0x1a,583);let count=0,master=0,names=null;
    // 각 참가자 bit20/방송 뒤 현재 필드와 현재 슬롯의 주소를 읽어71BYTE 행을 작성한다.
    for(let slot=0;slot<8;slot++){
        const member=read(record,0x20+slot*4);if(!member)continue;const player=runtime.player(challenge,member);put(player,0x64,read(player,0x64)|0x20);await runtime.broadcast(challenge,runtime.invoke('playerChange',challenge,member));if(read(player,0x64)&4)master=read(record,0x20+slot*4);const at=15+count*71;put(launch,at,slot,1);put(launch,at+1,read(player,4));put(launch,at+5,read(player,0x64)&0x800?1:0);launch.fill(0,at+41,at+71);const address=runtime._transport.connection(connection(runtime,challenge,read(record,0x20+slot*4))).address.slice();fixedText(launch,at+41,29,need(runtime._hooks.addressText)(address,false));fixedText(launch,at+9,32,player.subarray(0x26,0x46));count++;if(names===null)names='';names+='['+(read(player,4)|0)+']';
    }
    if(names===null)throw new RangeError('R 전투 시작의 원문 미초기화 로그 문자열 읽기 거부');need(runtime._hooks.log)(0,'Battle Launch:'+names+'\n');put(launch,14,count,1);copy(launch,4,record.subarray(8,14));let seed=0;
    // 같은 R process 난수를 정확히 네 번 소비해 큰BYTE부터 DWORD를 만든다.
    for(let byte=0;byte<4;byte++)seed=((seed<<8)|(runtime._random.next()&255))>>>0;
    put(launch,10,seed);if(!master)runtime.assertion('masterId',5273);await runtime.send(challenge,master,launch);const peer=runtime._transport.connection(connection(runtime,challenge,master)).address.slice();if(read(peer,0,2)===2&&read(peer,4)===0x0100007f)need(runtime._hooks.localAddress)(peer);const address=textBytes(need(runtime._hooks.addressText)(peer,false));if(address.length+1>30)throw new RangeError('R 전투 시작 주소의 실제30BYTE 범위');const connect=packet(0x1b,38,38);supplyRootAllocationInput(connect,runtime._hooks.allocate);header(connect,0x1b,38);putRootText(connect,8,address);put(connect,4,seed);
    // master 자신을 포함한 현재 명단에1Bh를 전송한다. 방장이 서버 PC에 있으면 다른 PC의 참가자에게는 그 PC가 닿은 서버 주소를 적는다(2026-12-28 E3043).
    for(let slot=0;slot<8;slot++){const member=read(record,0x20+slot*4);if(!member)continue;const target=connection(runtime,challenge,member),origin=connection(runtime,challenge,master);if(rootNeedsReachableAddress(runtime,origin,target))putRootText(connect,8,rootReachableAddress(runtime,origin,target));else putRootText(connect,8,address);await runtime.send(challenge,member,connect);}
    // 해당 전투뿐 아니라 CCh0..39의 현재 모든 연결을 먼저 flush한다.
    for(let participant=0;participant<40;participant++){const current=connection(runtime,challenge,participant);if(current)await runtime._transport.flush(current);}
    // 실제 종료가 명단을 지우므로 매번 현재 슬롯/연결을 읽는다.
    for(let slot=0;slot<8;slot++){const member=read(record,0x20+slot*4);if(member)await runtime._transport.terminate(connection(runtime,challenge,member));}
    const removed=runtime.shared(0x24);put(removed,4,read(record,4,1),1);await runtime.broadcast(challenge,removed);record.fill(0);put(record,0x18,0xffffffff);put(record,0x1c,256);view(record).setFloat64(0x150,runtime._clock.game,true);
}

// 실제 전투 시작/퇴장/재배치 본문만 고정 함수 표에 공급한다.
export const ROOT_CHALLENGE_LAUNCH_OPERATIONS=Object.freeze({sailOut:rootSailOut,repositionBattle:rootRepositionBattle,startBattle:rootStartBattle});
