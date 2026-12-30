// 현재 메타 전투 host와 자기 참가자를 7ch 로그인 패킷으로 보낸다.
import {findMetaBattleMaster} from './native-meta-master.js';
import {CHALLENGE_PARTICIPANT_OFFSET,CHALLENGE_PARTICIPANT_BYTES,CHALLENGE_PARTICIPANTS} from './raw-challenge-state.js';
// 진입 CS에서 지정 참가자의 실제 범위를 빌린다.
function participant(cs,id){if(id>=CHALLENGE_PARTICIPANTS)throw new RangeError('메타 로그인 실제 참가자 범위');const at=CHALLENGE_PARTICIPANT_OFFSET+id*CHALLENGE_PARTICIPANT_BYTES;if(at>cs.length||CHALLENGE_PARTICIPANT_BYTES>cs.length-at)throw new RangeError('메타 로그인 실제 참가자 물리 부족');return cs.subarray(at,at+CHALLENGE_PARTICIPANT_BYTES);}
// 비정렬 원문 DWORD만 읽고 쓴다.
function read(bytes,at){if(!(bytes instanceof Uint8Array)||at<0||at>bytes.length||4>bytes.length-at)throw new RangeError('메타 로그인 실제 DWORD 읽기 범위');return new DataView(bytes.buffer,bytes.byteOffset+at,4).getUint32(0,true);}
// 검사한 범위에 DWORD를 리틀 엔디언으로 쓴다.
function put(bytes,at,value){if(!(bytes instanceof Uint8Array)||at<0||at>bytes.length||4>bytes.length-at)throw new RangeError('메타 로그인 실제 DWORD 쓰기 범위');new DataView(bytes.buffer,bytes.byteOffset+at,4).setUint32(0,value>>>0,true);}
// master 진단 뒤 현재 CS를 다시 캡처하고 원문 순서로 각 필드를 읽는다.
export function sendClientMetaGameLogin(client,send){
 const packet=new Uint8Array(28);packet[0]=1;packet[1]=0x7c;packet[2]=28;const challenge=client.challengeGlobals(),master=findMetaBattleMaster(challenge,client.gameplayGlobals().player.battleOwner);if(master<0)client.surfaceStorage().assertDisplay('master >= 0','.\\State.cpp',0x6f7);
 const bytes=challenge.bytes();put(packet,8,read(participant(bytes,master>>>0),4));const subscriber=client.currentSubscriber(),owner=client.gameplayGlobals().player.battleOwner>>>0;put(packet,12,owner);const own=participant(bytes,owner);put(packet,16,subscriber);put(packet,20,read(own,0xa4));put(packet,24,read(own,0xa8));if(typeof send!=='function')throw new Error('메타 로그인 실제 TCP9 송신 장치 미연결');send(9,packet);
}
