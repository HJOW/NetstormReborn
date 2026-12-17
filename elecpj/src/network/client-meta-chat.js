// 메타 전투 참가자의 현재 Chat 채널과 접두 갱신을 실제 Client 물리에서 수행한다.
import {displayTextCodec} from '../../../webpj/www/assets/display-text.js';

// 현재 참가자·전투 기록의 비정렬 DWORD를 읽는다.
function read(bytes,at){if(!(bytes instanceof Uint8Array)||at<0||at>bytes.length||4>bytes.length-at)throw new RangeError('Chat 메타 기록 DWORD 범위');return new DataView(bytes.buffer,bytes.byteOffset+at,4).getUint32(0,true);}
// 원문 이름은 같은 기록의 첫 NUL 이전 바이트만 사용한다.
function name(bytes,at){const end=bytes.indexOf(0,at);if(end<0)throw new RangeError('메타 Chat 참가자 이름의 실제 NUL 없음');return Array.from(bytes.subarray(at,end),value=>String.fromCharCode(value)).join('');}
// 기존 채널8을 먼저 지우고 현재 전투의 여덟 자리에서만 다시 추가한다.
export function refreshClientMetaChatMembers(client,channels){
 if(!channels||typeof channels.clear!=='function'||typeof channels.addToChannel!=='function')throw new Error('메타 Chat의 현재 채널 장치 없음');const player=client.gameplayGlobals().player;channels.clear(8);if(!player.playerKnown)return;const challenge=client.challengeGlobals(),battleIndex=read(challenge.participant(player.battleOwner),0xa4);if(!battleIndex)return;const battle=challenge.battle(battleIndex);
 for(let index=0;index<8;index++){ // 전투 포인터를 고정하고 각 참가자는 현재 CS에서 다시 조회한다.
  const owner=read(battle,0x38+index*4);if(!owner)continue;const participant=challenge.participant(owner);channels.addToChannel(read(participant,4),name(participant,0x26),8);
 }
}
// 실제 창이 있고 조건이 맞을 때만 접두를 변경한 뒤 공통 멤버를 갱신한다.
export function refreshClientMetaChatMode(client,channels,mode,change){
 const player=client.gameplayGlobals().player,window=client.chatWindowGlobals().window;mode>>>=0;
 if(window.current&&(!mode||!player.playerKnown||!(client.challengeGlobals().participant(player.battleOwner)[0x64]&4))){const bytes=displayTextCodec.encode(client.translate('BATTLE')),text=Array.from(bytes,value=>String.fromCharCode(value)).join('');if(typeof change!=='function')throw new Error('메타 BATTLE 접두의 실제 Chat 장치 없음');change(window.current,text,mode?0:1);}
 refreshClientMetaChatMembers(client,channels);
}

// 같은 앱의 현재 Chat 기록과 실제 입력창을 메타 전투 갱신에 빌린다.
export function refreshProductMetaChatMode(app,client,mode){const channels=app._clientChatChannels;if(!channels)throw new Error('메타 Chat의 현재 채널 장치 없음');return refreshClientMetaChatMode(client,channels,mode,(token,name,operation)=>{const chat=app._campaignProduction?.ui?.chat();if(!chat)throw new Error('메타 Chat의 현재 입력창 미연결');return chat.changeRecipient(token,name,operation);});}
