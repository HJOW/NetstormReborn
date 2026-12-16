// World 도킹과 별도로 현재 Client·Session의 메타 Player 메뉴를 같은 공유 작성기에 연결한다.
import {RawPlayerIdentity} from '../../../webpj/www/core/raw-player-identity.js';
import {createPlayerMenuState} from '../../../webpj/www/core/raw-player-menu.js';
import {ClientPlayerMenu} from '../../../webpj/www/ui/client-player-menu.js';
import {displayTextCodec} from '../../../webpj/www/assets/display-text.js';
import {CHALLENGE_PARTICIPANT_OFFSET,CHALLENGE_PARTICIPANT_BYTES,CHALLENGE_PARTICIPANTS} from '../network/raw-challenge-state.js';
import {nativeMetaPlayerReliability} from './native-meta-player-menu.js';

// 공통 Gump 수명 동안 메타 명령과 두 정적 문자열을 Session 교체와 별도로 유지한다.
const states=new WeakMap();
// 현재 Subscriber handle의 첫 NUL 앞 바이트를 원문 문자열로 빌린다.
function handle(app){const bytes=app._clientSubscriber.handle(),end=bytes.indexOf(0);if(end<0)throw new RangeError('메타 Player 현재 handle NUL 없음');return Array.from(bytes.subarray(0,end),byte=>String.fromCharCode(byte)).join('');}
// 선택할 때마다 같은 Client Player·Chat과 현재 CS의 참가자 기록을 빌린다.
function identity(app){return new RawPlayerIdentity(app._clientPlayers.records(),new Uint8Array(0),app._clientChatRecords,{
 localOwner:()=>app._clientGameplay.player.battleOwner,subscriber:()=>app._clientSubscriber.mySubscriber().value,address:()=>app._clientGameplay.localAddress().value,name:()=>handle(app),
 battle:()=>app._surfaceStorage.ownerMode.battle,editor:()=>app._clientGameplay.world.editor!==0,metamap:()=>app._surfaceStorage.ownerMode.challenge,unknownName:()=> 'SOMEONE',
 metaRecords:()=>app._clientChallenge.bytes().subarray(CHALLENGE_PARTICIPANT_OFFSET,CHALLENGE_PARTICIPANT_OFFSET+CHALLENGE_PARTICIPANT_BYTES*CHALLENGE_PARTICIPANTS),
});}
// subscriber를 실제 식별자로 풀고 현재 Chat 입력줄에서 귓속말 대상을 검사한다.
function whispered(app,finder,subscriber){const record=new Uint8Array(60);RawPlayerIdentity.initialize(record,0);new DataView(record.buffer).setUint32(4,subscriber>>>0,true);if(!finder.resolve(record))return 0;const end=record.indexOf(0,8);if(end<0)throw new RangeError('메타 Player 이름 NUL 없음');const name=Array.from(record.subarray(8,end),byte=>String.fromCharCode(byte)).join(''),chat=app._campaignProduction?.ui?.chat();if(!chat)throw new Error('메타 Player의 현재 Chat 장치 미연결');return Number(chat.containsRecipient(name));}
// 소유자 없는 메뉴 상태를 만들지 않으며 호출 시 현재 Session·CS와 실제 메뉴 스택을 조회한다.
export function createClientMetaPlayerMenu(app,root,parts){
 if(!app||!root||!parts?.menu)throw new TypeError('메타 Player 메뉴의 실제 Client·공유 메뉴 필요');let state=states.get(root);if(!state){state=createPlayerMenuState();states.set(root,state);}
 return {
  // 자기 참가자 메뉴는 Session 없이 같은 장기 명령을 읽는다.
  viewInfo:()=>state.viewInfo>>>0,
  // 다른 참가자 메뉴는 현재 식별자와 실제 Session의 동맹·숨김·사제 상태를 사용한다.
  open:subscriber=>{const finder=identity(app),session=app._clientGameplay.requireSession(),devices={translate:value=>app._menuLabel(value),assertion:value=>console.info('메타 Player 메뉴 원문 진단:',value),parseAddress:(address,port)=>app.platform.extensions.invoke('network.parsePlayerAddress',()=>{throw new Error('메타 Player 주소 해석 미연결');},app,address,port),reliability:index=>nativeMetaPlayerReliability(app._surfaceStorage.ownerMode.challenge,index,number=>app._clientChallenge.participant(number)),ignored:value=>app._clientChatWindows.ignored.includes(value),whispered:value=>whispered(app,finder,value),decodeName:value=>displayTextCodec.decode(Uint8Array.from(value,character=>character.charCodeAt(0)))};
   return new ClientPlayerMenu(session,finder,parts.menu,devices,state).open(subscriber);},
 };
}
