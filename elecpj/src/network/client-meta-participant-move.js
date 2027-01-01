// 22h 이동을 현재 Client·섬·음향·채팅 장치에 연결한다.
import {receiveNativeMetaParticipantMove} from './native-meta-participant-move.js';
import {explodeClientMetaBattleSlot} from './client-meta-slot-explosion.js';
import {clientMetaSailDevices} from './client-meta-sail.js';
import {refreshClientMetaChatMembers,refreshProductMetaChatMode} from './client-meta-chat.js';
import {sendClientMetaData} from './client-meta-send.js';
import {refreshClientMetaParticipantCore} from './client-meta-participant-core.js';
import {rebuildNativeMetaParticipantLabel} from './native-meta-participant-name.js';
import {resetMissionBattleOptions} from '../../../webpj/www/core/raw-mission-battle-options.js';
import {coreTechnologyWeight} from '../../../webpj/www/core/raw-player-notification.js';
import {displayTextCodec} from '../../../webpj/www/assets/display-text.js';
import {requestNetstormMetaMusic} from '../../../webpj/www/editor/netstorm-fort-music.js';
// 현재 Client와 실제 장치를 각 호출 시점에 조회한다.
export function receiveClientMetaParticipantMove(app,client,packet){
 const surface=client.surfaceStorage();if(!surface.ownerMode.challenge)return;const challenge=client.challengeGlobals();if(!challenge.current)surface.assertDisplay('CS','.\\State.cpp',0xd3c);const game=client.gameplayGlobals(),known={get value(){return game.player.playerKnown;}},sail=clientMetaSailDevices(client);
 const sound=()=>{const player=app._clientSoundPlayer;if(!player)throw new Error('메타 이동의 현재 음향 재생기 없음');return player;};
 const chatMode=mode=>refreshProductMetaChatMode(app,client,mode);
 const h={owner:()=>game.player.battleOwner,assertion:(...args)=>client.surfaceStorage().assertDisplay(...args),kick:(battle,slot)=>explodeClientMetaBattleSlot(app,client,battle,slot),battle:id=>client.updateMetaBattle(id),kickedSound:()=>sound().playByName('kickedoff.wav',0,0,0,1,0),dropSound:()=>sound().playByName('dropPiece.wav',0,0,0,0,0),thunder:(x,y)=>sound().playNameAt(x,y,'thundercrack.wav',0),music:()=>requestNetstormMetaMusic(app,'anticipation.mus'),seat:sail.seat,animate:sail.animate,resetOptions:resetMissionBattleOptions,sendOptions:(battle,options)=>sendClientMetaData(client,battle,options,87),chatMode,chatMembers:()=>refreshClientMetaChatMembers(client,app._clientChatChannels),refreshInfo:()=>client.menu().refreshNativePacketInfo(),update:(id,mask)=>client.updateMetaParticipant(id,mask),refreshCore:()=>refreshClientMetaParticipantCore(client),rebuildName:id=>rebuildNativeMetaParticipantLabel(challenge.participant(id),{translate:text=>Array.from(displayTextCodec.encode(client.translate(text)),byte=>String.fromCharCode(byte)).join(''),weight:core=>coreTechnologyWeight(core,{count:()=>client.surfaceStorage().types.length,type:index=>({bit:client.surfaceStorage().types[index].techBitIndex,level:client.surfaceStorage().types[index].level})})})};
 receiveNativeMetaParticipantMove(challenge,packet,game.subscribers().mySubscriber(),known,h);
}
// 원문의 가변 입력과 고정 진입점을 등록한다.
export function installClientMetaParticipantMoveReceiver(client,dispatch){dispatch.observe(0x22,()=>{});dispatch.version(0x22,1,0);dispatch.requireLength(0x22,17);dispatch.registerCanonicalDirect(0x22,0x004b4820,(_sender,_connection,packet)=>{if(!client.surfaceStorage().ownerMode.challenge)return;if(typeof client.receiveMetaParticipantMove!=='function')throw new Error('메타 참가자 이동의 현재 Client 미연결');return client.receiveMetaParticipantMove(packet);});}
