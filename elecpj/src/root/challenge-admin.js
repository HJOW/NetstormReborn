// 83h 관리자 명령의 현재 암호·하위 소켓/예약/전투·전체 안내를 연결한다. 근거: ChallengeAdmin.cpp.
import {RootChallengeDirectoryView} from './root-directory.js';
import {readRootField as read,putRootField as put,rootTextBytes,putRootText,rootChallengePacket as packet,supplyRootAllocationInput,needRootChallenge as need} from './challenge-detail.js';

// 원문 전처리는 입력을 읽거나 수정하지 않는 지역 위상30회다.
function prepareAdmin() { let phase=0;for(let index=0;index<30;index++)phase=phase===9?0:phase+1; }
// 암호는 첫NUL까지 UTF-8/raw BYTE로 정확히 비교하며 길이/대소문자를 바꾸지 않는다.
function passwordBytes(input) { const bytes=typeof input==='string'?new TextEncoder().encode(input):input;if(!(bytes instanceof Uint8Array))throw new TypeError('R 관리자 현재 암호 BYTE 필요');const end=bytes.indexOf(0);return bytes.subarray(0,end<0?bytes.length:end); }

// 실제 현재 요청/연결만 사용하며 비밀번호 불일치와 원문 무동작 명령은 하위 장치를 요구하지 않는다.
export async function rootAdminCommand(runtime,challenge,participant,input) {
    prepareAdmin();const expected=passwordBytes(runtime._options.clientAdmin),actual=rootTextBytes(input,16);if(expected.length!==actual.length||expected.some((value,index)=>value!==actual[index]))return;
    switch(read(input,4)){
    case 0:
        // 활성 여부와 무관한 첫 subscriber 일치의 실제 레코드id로 하위 OS 소켓만 닫는다.
        for(let candidate=0;candidate<40;candidate++){const player=runtime.player(challenge,candidate);if(read(player,4)!==read(input,8))continue;const current=new RootChallengeDirectoryView(runtime._store.bytes(challenge)).transceiver(read(player,0));if(current)await runtime._transport.closeSocket(current);break;}break;
    case 3:await need(runtime._hooks.schedule)(0,read(input,8)|0);break;
    case 4:await runtime.invoke('repositionBattle',challenge,read(input,12),read(input,8));break;
    case 5:await runtime.invoke('repositionBattle',challenge,read(input,8));break;
    case 6:{const request=packet(0x1e,14,14);put(request,12,read(input,174,1),1);put(request,13,read(input,175,1),1);put(request,4,read(input,166));put(request,8,read(input,170));await runtime.invoke('moveParticipant',challenge,read(input,8),request);break;}
    case 7:case 8:{const message=new Uint8Array(124);supplyRootAllocationInput(message,runtime._hooks.allocate);const value=rootTextBytes(input,46);putRootText(message,0,value);putRootText(message,value.length,'\n');await need(runtime._hooks.broadcastRoot)(message.subarray(0,122),read(input,4)===8);break;}
    case 9:put(runtime.player(challenge,participant),0x75,1,1);break;
    case 10:await runtime.invoke('startBattle',challenge,read(input,8));break;
    default:break;
    }
}

// 실제 CCh runtime 고정 함수 표에 공급하는 관리자 본문이다.
export const ROOT_CHALLENGE_ADMIN_OPERATIONS=Object.freeze({adminCommand:rootAdminCommand});
