// PlayerInfo 입력을 같은 Client의 CS·버튼·메뉴·메타 송신에 연결한다.
import {readClientNsInfo} from './client-ns-info-read.js';
import {displayTextCodec} from '../../../webpj/www/assets/display-text.js';

// 표시 문자열을 원문 입력 본문의 손실 없는 BYTE 문자열로 바꾼다.
function bytes(text){return Array.from(displayTextCodec.encode(text),value=>String.fromCharCode(value)).join('');}
// 원문 BYTE 문자열을 같은 Client 표시 문자열로 되돌린다.
function display(text){return displayTextCodec.decode(Uint8Array.from(text,character=>character.charCodeAt(0)));}

// 현재 저장소와 메뉴를 빌리며 선택된 입력 효과만 실제 호출 시 실행한다.
export function createClientPlayerInfoInput(app,root,parts){
 if(!app||!root||typeof root.node!=='function'||!parts?.menu||!parts.buttonState||!parts.titleState)throw new TypeError('PlayerInfo의 실제 Client 장치 필요');
 const menu=parts.menu;
 // 원문 자식 토큰을 같은 등록표에서 다시 조회한다.
 const node=token=>{const value=root.node(token);if(!value)throw new Error('PlayerInfo의 현재 자식 노드 없음');return value;};
 // 연결 교체를 반영하기 위해 송신할 때 현재 네트워크 소유자를 조회한다.
 const network=()=>app.platform.extensions.invoke('network.client',()=>{throw new Error('PlayerInfo의 현재 네트워크 Client 미연결');},app);
 return {
  // 명령·serial·버튼 값과 참가자 정보를 현재 Client에서 읽는다.
  command:address=>readClientNsInfo(app,parts.buttonState,parts.titleState,address),serial:token=>node(token).serial,buttonValue:token=>node(token).value,
  owner:()=>app._clientGameplay.player.battleOwner,subscriber:()=>app._clientSubscriber.mySubscriber().value,
  participant:index=>app._clientChallenge.participant(index),battle:index=>app._clientChallenge.battle(index),
  // 같은 전역 보조 값과 실제 메타 상태·자료 송신을 사용한다.
  auxiliary:value=>{app._clientGameplay.stateAuxFC4().value=value;},status:writer=>network().sendMetaStatus(writer),data:(...args)=>network().sendMetaData(...args),
  // 서식은 BYTE 문자열을 유지하고 공유 메뉴에 넣을 때 표시 문자열로 해독한다.
  translate:text=>bytes(app._menuLabel(text)),beginMenu:()=>menu.beginFancy(),title:text=>menu.title(display(text)),
  item:(text,command,parameter)=>menu.entry(display(text),command,parameter,true,true,false),
  // 현재 Client 선택 전역의 화면 좌표에서 같은 메뉴 스택을 부착한다.
  attachMenu:()=>menu.attach({x:app._clientGameplay.selection.mouse.x|0,y:app._clientGameplay.selection.mouse.y|0},menu.root()),
 };
}
