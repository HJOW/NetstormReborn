// NSInfo 루트 입력과 같은 Client의 실제 메타 참가자 메뉴를 조립한다.
import {ClientMetaParticipantMenu} from './client-meta-participant-menu.js';
import {createClientNsHudRootDevices} from './client-ns-root-input.js';

// command와 playerMenu는 같은 Client의 현재 명령·Player 메뉴 제공자다.
export function createClientNsHudRootMenu(app,ui,hud,devices){
 if(!app||!ui||typeof ui.borrowNsInfoParts!=='function'||!devices||typeof devices.command!=='function'||typeof devices.playerMenu!=='function')throw new TypeError('NSInfo 루트 메뉴의 실제 Client 장치 필요');
 const menu=new ClientMetaParticipantMenu(ui.borrowNsInfoParts(),{
  // CS와 subscriber는 로그인 등으로 바뀔 수 있어 호출 때마다 조회한다.
  participant:index=>app._clientChallenge.participant(index),subscriber:()=>app._clientSubscriber.mySubscriber().value,
  // 번역과 명령·다른 Player 메뉴도 현재 제공자에서 읽는다.
  translate:text=>app._menuLabel(text),command:address=>devices.command(address),playerMenu:subscriber=>devices.playerMenu(subscriber),
 });
 // 루트 입력의 메뉴 효과만 실제 공유 작성기에 연결한다.
 return createClientNsHudRootDevices(app,ui,hud,(index,point)=>menu.open(index,point));
}
