// 같은 Client의 NSInfo 루트·참가자·전투 입력과 공유 메뉴를 하나의 HUD로 조립한다.
import {ClientNsHud} from './client-ns-hud.js';
import {createClientNsHudRootMenu} from './client-ns-hud-root-menu.js';
import {createClientPlayerInfoInput} from './client-player-info-input.js';
import {createClientBattleInfoInput} from './client-battle-info-input.js';
import {createClientBattleOptionMenus} from './client-battle-option-menus.js';

// 호출자가 제공한 실제 HUD 기본 입력과 현재 공유 메뉴를 한 수명으로 빌린다.
export function createClientNsHud(app,root,ui,hud){
 if(!app||!root||!ui||!hud)throw new TypeError('NSInfo HUD의 실제 Client 조립 장치 필요');
 const parts=ui.borrowNsInfoParts(),devices=createClientNsHudRootMenu(app,ui,hud),menus=createClientBattleOptionMenus(app,parts);
 // 각 가상 입력은 같은 현재 Client와 공통 메뉴에 효과를 전달한다.
 devices.player=()=>createClientPlayerInfoInput(app,root,parts);
 devices.battle=()=>createClientBattleInfoInput(app,root,parts,menus);
 return new ClientNsHud(app,root,ui,{devices});
}
