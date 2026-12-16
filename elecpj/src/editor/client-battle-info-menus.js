// BattleInfo 메뉴 작성기를 같은 Client의 실제 공유 메뉴와 현재 장치에 묶는다.
import {buildBattleSortMenu,buildBattleOptionsMenu,buildBattleOptionMenu,buildBattleExcludeMenu,buildBattleRemoveMenu} from './native-battle-info-menus.js';

// 호출 시마다 현재 좌표와 명령·TYPE 장치를 빌리며 메뉴 소유권은 가져가지 않는다.
export class ClientBattleInfoMenus {
 // 실제 공유 메뉴와 나머지 현재 게임 장치다.
 #menu;#devices;
 // 생성은 메뉴를 열거나 전투·좌표를 미리 읽지 않는다.
 constructor(parts,devices){if(!parts?.menu||!devices||typeof devices.mouse!=='function')throw new TypeError('BattleInfo의 실제 공유 메뉴와 좌표 장치 필요');this.#menu=parts.menu;this.#devices=devices;}
 // 메뉴 공통 효과만 실제 controlled 스택에 연결하고 나머지 장치는 현재 호출자에서 읽는다.
 #hooks(){const menu=this.#menu,devices=this.#devices;return {...devices,beginFancy:()=>menu.beginFancy(),beginVertical:()=>menu.beginVertical(),title:text=>menu.title(text),item:(text,command,parameter,enabled)=>menu.entry(text,command,parameter,true,enabled,false),take:()=>menu.takeCurrent(),submenu:(text,child)=>menu.submenu(text,child),attach:()=>{const point=devices.mouse();menu.attach(point,menu.root());}};}
 // 현재 mode의 정렬 메뉴를 공유 스택에 만든다.
 sort(node){return buildBattleSortMenu(node,this.#hooks());}
 // 현재 전투 옵션과 활성 설정의 하위 메뉴를 만든다.
 options(node,options){return buildBattleOptionsMenu(node,options,this.#hooks());}
 // 지정한 현재 옵션의 선택 메뉴를 만든다.
 option(options,index){return buildBattleOptionMenu(options,index,this.#hooks());}
 // 현재 TYPE·전역 제외표의 분류 메뉴를 만든다.
 exclude(){return buildBattleExcludeMenu(this.#hooks());}
 // 현재 TYPE의 제외 해제 확인 메뉴를 만든다.
 remove(type){return buildBattleRemoveMenu(type,this.#hooks());}
}
