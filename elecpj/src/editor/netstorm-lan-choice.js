// 같은 일반 Fort의 로컬 LAN 선택 창만 소유한다. TCP 대기실과 전투 World의 수명은 후속 부모가 맡는다.
import {prepareDialogContent} from '../../../webpj/www/ui/html-text.js';
import {TellWindow} from '../../../webpj/www/ui/tell-window.js';
import {BUTTON_SOUND_NAME} from '../../../webpj/www/assets/menu-assets.js';

// CPP LanHtmlText와 같은 네 기호를 본문 문자로 보호한다.
export function lanHtmlText(value) {
    return String(value).replace(/[&<>"]/gu,(letter)=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;'}[letter]));
}

// 실제 앱/Client를 빌리고 자신이 만든 창과 주소 입력의 복귀 대상만 기억한다.
export class NetstormLanChoice {
    #app;#local;#actions;#world=null;#dialog=null;#choosing=false;#disposed=false; // 자기 창/World 세대와 최종 반납 관문이다.
    // 생성은 실제 창·큐·설정·파일·소켓을 변경하지 않는다.
    constructor(app,actions) { this.#app=app;this.#local=app._clientLocal;this.#actions=actions; }
    // 반납/Client 교체 뒤 이전 창을 새 세대의 입력으로 사용할 수 없다.
    #live() { if(this.#disposed||this.#app._clientLocal!==this.#local)throw new Error('반납/교체한 LAN 선택');return this.#app; }
    // CPP OpenLanChoice처럼 실제 설치된 비편집 Fort만 선택의 부모가 될 수 있다.
    #fort() { const app=this.#live(),world=app._campaignWorld;if(!world||!world.session().loaded||!app._surfaceStorage.ownerMode.fort||app._clientGameplay.world.editor)throw new Error('LAN 선택의 설치 완료된 실제 일반 Fort 필요');return world; }
    // 자기 HTML만 정리한다. 다른 Tell/옵션 창이나 Client의 소켓/State를 닫지 않는다.
    close() {
        this.#actions.close?.(); // 같은 Fort의 실제 대기실 준비/소켓도 World보다 먼저 정리한다.
        const app=this.#app,dialog=this.#dialog;this.#dialog=null;this.#world=null;this.#choosing=false;
        if(dialog) { dialog.close();if(app._mainMenu?.dialog===dialog)app._mainMenu.setDialog(null);if(app._tellDialog===dialog){app._tellDialog=null;app._tellBriefing=false;}app._displayDirty=true; }
    }
    // 같은 HtmlWindow 준비/배치와 일반 Connect 큐를 사용하는 호스트/참가/주소/취소 창이다.
    open() {
        const world=this.#fort(),app=this.#app;this.close();this.#world=world;this.#choosing=true;
        const tr=(text)=>app._resources.translate(text),address=app._gameData.get('lanServerAddress')||'127.0.0.1'; // 미설정/빈 주소만 CPP loopback 기본값으로 보인다.
        const body='<h2>'+lanHtmlText(tr('Local TCP/IP Battle'))+'</h2><p>'+lanHtmlText(tr('Server'))+': '+lanHtmlText(address)+'\n$Button='+tr('Host Local Battle')+',Connect,2\n$Button='+tr('Join Local Battle')+',Connect,3\n$Button='+tr('Server Address')+',Connect,4\n$Button='+tr('Cancel')+',Connect,6\n';
        const view=world.mapView(),content=prepareDialogContent(body,{substitute:(text)=>app._gameData.substitute(text),okButton:app._gameData.get('OkButton')??undefined});
        try {
            const dialog=new TellWindow({resources:app._resources,content,screen:{left:view.left,top:view.top,width:view.right-view.left,height:view.bottom-view.top},requested:{width:440,height:0},nowSeconds:app._frameSeconds,now:()=>app._frameSeconds,
                onCommand:(command)=>app._onDialogCommand(command),onSound:()=>app._audio?.playSound(BUTTON_SOUND_NAME)});
            this.#dialog=dialog;dialog.fit();dialog.place();app._mainMenu.setDialog(dialog);app._tellDialog=dialog;app._tellBriefing=false;app._displayDirty=true;return dialog;
        } catch(error) { this.close();throw error; }
    }
    // 주소 입력에서 돌아올 때만 같은 선택을 다시 만든다. 옵션의 독립 주소 입력에는 적용하지 않는다.
    resume() { this.#live();if(!this.#choosing)return false;if(this.#fort()!==this.#world)throw new Error('교체한 Fort의 LAN 주소 복귀');this.open();return true; }
    // 이미 일반 Guide/Gump 부모를 거친 숫자 Connect 선택을 같은 현재 Client에서 분배한다.
    event(value) {
        this.#fort();
        switch(value) {
        case 1:this.open();break;
        case 2:case 3:this.close();this.#actions.start(value===2,false);break;
        case 4:this.#actions.input();break;
        case 5:this.#actions.start(true,true);break;
        case 6:this.close();this.#actions.options();break;
        default:throw new RangeError('로컬 LAN Connect 선택 인자 범위');
        }return true;
    }
    // 현재 선택을 시작한 실제 World이며 주소 확정/취소의 복귀 여부만 판정한다.
    choosing() { this.#live();return this.#choosing; }
    // 마지막 자기 창만 진단에 공개하며 새 창/State를 만들지 않는다.
    current() { this.#live();return this.#dialog; }
    // 같은 Client보다 먼저 자기 창 참조를 반납한다. 반복 반납은 효과가 없다.
    dispose() { if(this.#disposed)return;this.close();this.#disposed=true;this.#app=this.#local=this.#actions=null; }
}
