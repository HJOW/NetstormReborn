// 현재 Client 설정·포커스·Chat manager를 메타 참가자 입장 감시에 연결한다.
import {monitorNativeMetaParticipant} from './native-meta-participant-monitor.js';
import {encodeOriginalText} from '../../../webpj/www/assets/text-encoding.js';
import {submitTemporaryChatFormat} from '../../../webpj/www/core/raw-monitor-time.js';

// 설정의 원본 바이트를 한 문자당 한 바이트인 문자열로 전달한다.
function narrow(text) { return Array.from(encodeOriginalText(text), byte => String.fromCharCode(byte)).join(''); }

// 현재 Client와 같은 실제 채팅 관리자에 임시 서식으로 입장 메시지를 제출한다.
export function monitorClientMetaParticipant(app, client, name) {
 const state=client.localStateGlobals().monitorTime();
 monitorNativeMetaParticipant(state,name,{
  focused:()=>{const document=app._root?.ownerDocument;if(typeof document?.hasFocus!=='function')throw new Error('메타 입장 감시의 실제 포커스 조회 미연결');return document.hasFocus();},
  focus:()=>{const view=app._root?.ownerDocument?.defaultView;if(typeof view?.focus!=='function')throw new Error('메타 입장 감시의 실제 창 포커스 미연결');view.focus();},
  handle:()=>client.gameplayGlobals().subscribers().handle(),
  message:()=>narrow(client.configuration().pathSpec('monitorMessage')),
  format:()=>narrow(client.configuration().pathSpec('monitorFormat')),
  submit:(format,line)=>{
   const manager=client.chatManagerGlobals(),devices=app._campaignChatDevices(app._campaignProduction,()=>app._campaignProduction?.ui);
   submitTemporaryChatFormat(manager.current(),format,line,'patch1078',{
    memory:token=>manager.bytes(token),
    submit:(token,value)=>devices.sendChat(token,Uint8Array.from([...value].map(letter=>letter.charCodeAt(0)).concat(0))),
   });
  },
 });
}
