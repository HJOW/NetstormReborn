// NSInfo 루트 입력과 같은 Client의 실제 메타 참가자 메뉴를 조립한다.
import {ClientMetaParticipantMenu} from './client-meta-participant-menu.js';
import {createClientNsHudRootDevices} from './client-ns-root-input.js';
import {readClientNsInfo} from './client-ns-info-read.js';
import {createClientMetaPlayerMenu} from './client-meta-player-menu.js';

// 기본 명령과 Player 메뉴는 같은 Client 장기 상태·현재 Session을 읽으며 명시적 장치도 허용한다.
export function createClientNsHudRootMenu(app,ui,hud,devices={}){
 if(!app||!ui||typeof ui.borrowNsInfoParts!=='function'||!devices||(devices.command!==undefined&&typeof devices.command!=='function')||(devices.playerMenu!==undefined&&typeof devices.playerMenu!=='function'))throw new TypeError('NSInfo 루트 메뉴의 실제 Client 장치 필요');
 const parts=ui.borrowNsInfoParts(),player=createClientMetaPlayerMenu(app,app._clientGump,parts);
 const menu=new ClientMetaParticipantMenu(parts,{
  // CS와 subscriber는 로그인 등으로 바뀔 수 있어 호출 때마다 조회한다.
  participant:index=>app._clientChallenge.participant(index),subscriber:()=>app._clientSubscriber.mySubscriber().value,
  // 번역과 명령·다른 Player 메뉴도 현재 제공자에서 읽는다.
  translate:text=>app._menuLabel(text),command:address=>devices.command?devices.command(address):address===0x542960?player.viewInfo():readClientNsInfo(app,parts.buttonState,parts.titleState,address),playerMenu:subscriber=>devices.playerMenu?devices.playerMenu(subscriber):player.open(subscriber),
 });
 // 루트 입력의 메뉴 효과만 실제 공유 작성기에 연결한다.
 return createClientNsHudRootDevices(app,ui,hud,(index,point)=>menu.open(index,point));
}
