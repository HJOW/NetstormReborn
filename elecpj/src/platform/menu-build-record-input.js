// World가 없는 메뉴에서 같은 입력 큐의 Ctrl+F6을 Guide·Gump 뒤에 처리한다.
import {InputCode} from '../../../webpj/www/core/input-queue.js';

// 메뉴의 실제 맨 앞 사건만 처리하며 다른 사건이나 다음 World의 큐는 그대로 둔다.
export function dispatchMenuBuildRecordFrame(app,recording){
    if(app._campaignWorld||app._modPanel||!app._clientInputQueue)return false;
    const queue=app._clientInputQueue,next=queue.peek();if(!next||((next.code&0x03ffffff)>>>0)!==0x750000||!(next.code&InputCode.control)||(next.code&InputCode.release))return false;
    if(!app._clientGump)throw new Error('메뉴 기록 입력의 실제 Gump 미연결');
    const event=queue.pop(false),guide=app._clientGuide?.current()?.runtime.tutorial;
    if(guide?.event(event)||app._clientGump.input().route(event.code,event.x,event.y))return true;
    if(!app._mainMenu?.dialog&&!(event.code&InputCode.release))recording.key(app,event);
    return true;
}
