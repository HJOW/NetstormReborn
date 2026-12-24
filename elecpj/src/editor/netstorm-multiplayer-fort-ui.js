// 일반 Fort의 원문 ReadFort 입력과 같은 현재 Client의 Multiplayer Options 장치를 연결한다.
import {ScriptStringRing,queueScriptCommand} from '../../../webpj/www/ui/script-command.js';
import {displayTextCodec} from '../../../webpj/www/assets/display-text.js'; // 원문64BYTE 이름을 현재 UI 문자열 경계에서만 해독한다.
import {InputCode} from '../../../webpj/www/core/input-queue.js';
import {queueFortSelectionAction,READ_FORT} from './fort-selection.js';
import {MultiplayerOptionsAction as ACTION} from '../network/client-multiplayer-options.js';
import {ClientFortNameDialog} from './client-fort-name-dialog.js';
import {ClientGumpBackground} from '../../../webpj/www/ui/client-gump-background.js';
import {ClientGumpDecoration,createClientDecorationState} from '../../../webpj/www/ui/client-gump-decoration.js';
import {ClientTextGump} from '../../../webpj/www/ui/client-text-gump.js';
import {GumpHelp,GumpHelpState} from '../../../webpj/www/ui/gump-help.js';
import {NetstormLanChoice,lanHtmlText} from './netstorm-lan-choice.js'; // 같은 Client의 LAN 선택과 주소 입력 복귀 수명이다.
import {parseMultiplayerServerAddress} from '../network/direct-meta-server.js'; // 직접 서버 주소 해석(2026-12-24 EL-MPIP-1)
// 원문 일반 Connect의 공통 명령 ID다. y0은 마지막 Fort 선택이며 나머지 LAN 선택은 별도 caller다.
export const MULTIPLAYER_CONNECT=0x020000c4;
// 선택한 플랫폼 장치만 그 위치에서 요구한다.
function missing(name) { throw new Error('일반 Fort의 실제 선택 장치 미연결:'+name); }

// 한 실제 앱의 문자열/옵션 토큰을 보유하며 파일/World/Player는 소유하지 않는다.
export class NetstormMultiplayerFortUi {
    #app;#request;#local;#changeName;#dialog=null;#inputWorld=null;#nativeInputPrevious=null; // 실제 입력 모달과 같은 World 수명·문자 분배 복원 값이다.
    #strings;#token=0;#disposed=false; // 같은 Client 수명과 원문80문자열/40입력·마지막 실제 창 토큰이다.
    #lan;#resumeLan=false; // 주소 모달의 실제 반납 뒤에만 자기 LAN 선택을 다시 연다. true=선택 복귀, 'open'=선택 새로 열기, {notice}=안내 창(2026-12-24 EL-MPIP-1).
    #metaDraft=null; // 형식 오류로 거부한 직접 서버 입력이다. 안내의 OK(Connect,7)로 입력창을 다시 열 때 채우고 비운다(2026-12-24 EL-MPIP-1).
    // 생성은 큐/State/파일/창을 변경하지 않는다.
    constructor(app,request,changeName,strings) { this.#app=app;this.#request=request;this.#changeName=changeName;this.#strings=strings??new ScriptStringRing();this.#local=app._clientLocal;this.#lan=new NetstormLanChoice(app,{input:()=>this.openInput(true),metaInput:()=>this.openInput('meta'),metaServer:(direct)=>this.#requestMeta(direct),options:()=>this.showOptions(),close:()=>app.platform?.extensions.invoke('multiplayer.closeLobby',()=>{},app),retire:()=>app.platform?.extensions.invoke('multiplayer.closeLobby',()=>{},app,true),start:(host,startOnly)=>app.platform.extensions.invoke('multiplayer.startLobby',()=>missing('LAN 대기실 시작 부모'),app,host,startOnly)}); }
    // 반납/교체한 Client의 입력이나 World를 새 세대에 사용하지 않는다.
    #live() { if(this.#disposed||this.#app._clientLocal!==this.#local)throw new Error('반납/교체한 일반 Fort 선택 장치');return this.#app; }
    // 같은 원문 parser/문자열 고리로 ReadFort만 큐에 넣는다. pending/State는 실제 입력 소비 때 쓴다.
    queueRead(name) { const app=this.#live();queueFortSelectionAction('ReadFort',name,app._clientInputQueue,this.#strings); }
    // HTML Connect도 같은 원문 parser·80문자열·40입력을 사용해 숫자/문자 인자 구분을 보존한다.
    queueConnect(argument){const app=this.#live();queueScriptCommand('Connect,'+String(argument??''),app._clientInputQueue,this.#strings,{lookup:()=>MULTIPLAYER_CONNECT});}
    // 이미 일반 입력 부모가 선택한 사건의 문자열을 해석하고 원문 next6만 예약한다.
    event(event) { const app=this.#live();if((event.code&0x03ffffff)===MULTIPLAYER_CONNECT){if(event.code&InputCode.release)return true;if(event.y!==0)return this.#lan.event(event.y);app._clientFort.selectionMode().value=0;const name=app._gameData.pathSpec('lastMultiplayerFort');this.#request(name);return true;}if((event.code&0x03ffffff)===0x020000b9){if(!(event.code&InputCode.release)){if(!app._campaignWorld||app._clientGameplay.world.editor)throw new Error('이름 입력의 실제 일반 Fort 없음');this.openInput(false);}return true;}if((event.code&0x03ffffff)!==READ_FORT||event.code&InputCode.release)return false;this.#request(this.#strings.resolve(event.y>>>0));return true; }
    // World 없는 메뉴의 큐 앞 ReadFort/Connect0·Connect 뗌만 소비한다. World 입력은 같은 Guide/Gump 뒤 일반 부모가 맡는다.
    frame() { const app=this.#live(),queue=app._clientInputQueue;if(this.#dialog){if(this.#inputWorld!==app._campaignWorld)throw new Error('교체한 Fort의 보류 이름 입력');while(this.inputToken()&&queue.peek()){const event=queue.pop(false);app._clientGump.input().route(event.code,event.x,event.y);}if(!this.inputToken()){const resume=this.#resumeLan;this.closeInput();if(resume==='open')this.#lan.open();else if(typeof resume==='object'&&resume)this.#lan.notice(resume.notice);else if(resume)this.#lan.resume();}return true;}if(app._campaignWorld)return false;let handled=false;while(queue.peek()&&((queue.peek().code&0x03ffffff)===READ_FORT||((queue.peek().code&0x03ffffff)===MULTIPLAYER_CONNECT&&(queue.peek().y===0||(queue.peek().code&InputCode.release))))){handled=this.event(queue.pop(false))||handled;}return handled; } // 연속 요청도 현재 순서대로 pending/next를 덮어쓴다.
    // 옵션 창과 모든 현재 getter는 같은 실제 일반 Fort/Subscriber/설정을 읽는다.
    showOptions() {
        const app=this.#live();if(!app._campaignWorld||app._clientGameplay.world.editor)throw new Error('Multiplayer Options의 실제 일반 Fort World 누락');
        const current=()=>{this.#live();if(!app._campaignWorld)throw new Error('옵션 현재 이름의 실제 Fort World 누락');const bytes=app._clientSubscriber.handle(),end=bytes.indexOf(0);return displayTextCodec.decode(bytes.subarray(0,end<0?bytes.length:end));},context={editor:{now:()=>app._gameClock.wallSeconds(),clipboardRead:(bytes)=>app._chatClipboardRead(bytes),clipboardWrite:(bytes)=>app._chatClipboardWrite(bytes)},translate:(text)=>app._resources.translate(text),fortName:()=>{this.#live();return app._clientFort.current();},playerName:current,serverName:()=>{this.#live();return app._gameData.get('lanServerAddress')||app._resources.translate('Find Local Server');},rememberFort:(name)=>{this.#live();app._gameData.set('lastMultiplayerFort',name);},special:()=>{this.#live();return app._clientGameplay.player.special!==0;},action:(value)=>this.action(value)},owner=app.platform.extensions.invoke('network.client',()=>missing('현재 Client 옵션 공장'),app);
        this.#token=owner.multiplayerWindow().show(context);app._displayDirty=true;return this.#token;
    }
    // 원문 선택은 현재 모드/목록 또는 일반 입력만 예약하며 버튼 callback에서 World를 교체하지 않는다.
    action(value) {
        const app=this.#live();if(value===ACTION.ChooseFort){app._clientFort.selectionMode().value=0;app._clientFort.fileSpec().selectFort();app._clientFort.selectFileSpec();return app.platform.extensions.invoke('multiplayer.openFortList',()=>missing('실제 Fort 목록'),app);}
        if(value===ACTION.ChooseName)app._clientInputQueue.pushCommand(0x020000b9,0,0);
        else if(value===ACTION.ChooseServer)return app.platform.extensions.invoke('multiplayer.openInput',()=>missing('로컬 서버 입력'),app,true);
        else if(value===ACTION.Connect)app._clientInputQueue.pushCommand(0x020000c4,0,1);
        // 최상위 Cancel은 창만 닫지 않고 원문 LeaveBattle(이유2/2)을 같은 큐에 예약해 다음 입력/State3가 World를 반납하고 메인 메뉴를 복원한다(cpppj CP1479).
        // 선택 callback 안에서 World를 직접 파괴하지 않는다. (2026-12-18 WB04-E2796: 선택 창만 닫히고 메인 메뉴가 복원되지 않던 제보 수정)
        else if(value===ACTION.Cancel){app._clientInputQueue.pushCommand(0x020000c5,2,2);this.#token=0;}
    }
    // 같은 현재 Client 옵션 창의 실제 라벨을 다시 부착한다. 닫힌 창을 새로 만들지 않는다.
    #refresh(){const app=this.#live();app.platform.extensions.invoke('network.client',()=>missing('현재 옵션 갱신'),app).multiplayerWindow().refresh(this.#token);app._displayDirty=true;}
    // 원문 HTML 입력 공장은 파일/World를 만들지 않고 실제 공통 TextEntry·두 버튼을 빌린다.
    openInput(server){
        const app=this.#live(),world=app._campaignWorld;if(!world||app._clientGameplay.world.editor||!world.session().loaded)throw new Error('입력의 설치 완료된 실제 일반 Fort 없음');if(this.inputToken())return this.inputToken();this.closeInput();
        const root=app._clientGump,game=app._gameAssets,screen=app._clientPaletteScreen,help=new GumpHelp(root.createState(),new GumpHelpState(),{node:(token)=>root.node(token)}),base=(...args)=>help.handle(...args),backgroundType=game.find('fortGump').block+70,background=new ClientGumpBackground(root,game,()=>35,()=>screen.shadeMaps(),()=>screen.colors(),base),decoration=new ClientGumpDecoration(root,game,background,createClientDecorationState(backgroundType),base,(rect)=>app._clientRenderer.invalidate(rect,0)),text=new ClientTextGump(root,app._resources.fonts,base),key=server==='meta'?'MetaServerAddress':server?'LanServerAddress':'LanPlayerName';
        const dialog=new ClientFortNameDialog(root,game,app._resources.fonts,screen,{text,decoration,background,backgroundType,html:true},{now:()=>app._gameClock.wallSeconds(),poll:(code)=>app._clientInputPoll.poll(code),sound:(name)=>app._audio?.playSound(name),baseHandle:base,translate:(value)=>app._resources.translate(value),changed:()=>{app._displayDirty=true;},clipboardRead:(bytes)=>app._chatClipboardRead(bytes),clipboardWrite:(bytes)=>app._chatClipboardWrite(bytes),tell:(section)=>{
            this.#live();if(app._campaignWorld!==world)throw new Error('교체한 Fort의 입력 확정');const prefix=key+'(';if(!section.startsWith(prefix)||!section.endsWith(')')){app._openTell(section);if(server&&section.toLowerCase()==='blank')this.#resumeLan=server==='meta'?'open':this.#lan.choosing();return;}const value=section.slice(prefix.length,-1);
            if(server==='meta'){this.#acceptMeta(value);return;} // 직접 서버 주소 확정(2026-12-24 EL-MPIP-1)
            if(server){app._gameData.set('lanServerAddress',value);app.platform.extensions.invoke('lan.saveServerAddress',()=>{},app,value);}else {if(typeof this.#changeName!=='function')missing('현재 Session Subscriber 변경');this.#changeName(Uint8Array.from(value+'\0',(letter)=>letter.charCodeAt(0)));}this.#refresh();if(server)this.#resumeLan=this.#lan.choosing();
        }});
        this.#inputWorld=world;try{this.#dialog=dialog;const initial=server==='meta'?(this.#metaDraft??app._gameData.get('multiplayerServerAddress')??''):'';this.#metaDraft=null;const token=dialog.openHtml(1,server==='meta'?'Multiplayer Server IPv4[:port]?':server?'Local TCP/IP Server Address?':'Player Name?',key,initial);this.#resumeLan=server==='meta'?'open':server&&this.#lan.choosing();this.#nativeInputPrevious=app._clientNativeInputEnabled;app._clientNativeInputEnabled=true;if(app._canvas&&app._layout.visible){const bounds=root.collection().bounds(root.node(token).entry);app._activateClientTextInput(bounds.left,bounds.top);}return token;}catch(error){this.closeInput();throw error;}
    }
    // 직접 서버 주소를 검사한다. 성공하면 같은 Client의 직접 접속 상태·설정(options.cfg multiplayerServerAddress)에 정규화해 저장하고 Connect,8을 큐에 넣는다.
    // 실패하면 저장·접속하지 않고 입력창이 닫힌 뒤 형식 안내를 띄우며 그 OK(Connect,7)가 같은 입력을 채운 입력창을 다시 연다. cpppj UberGump::OpenMetaServerInput·DN 2.439와 같다(2026-12-24 EL-MPIP-1).
    #acceptMeta(value) {
        const app=this.#live();let endpoint;
        try{endpoint=parseMultiplayerServerAddress(value,app._gameData.getInt('rootServerBasePort'));}
        catch(error){if(!(error instanceof RangeError)&&!(error instanceof TypeError))throw error;this.#metaDraft=value;const tr=(text)=>app._resources.translate(text);this.#resumeLan={notice:'<p>'+lanHtmlText(tr('Invalid server address. Enter IPv4[:port], port 1-65535.'))+'\n$Button='+tr('OK')+',Connect,7\n'};return;}
        const direct=app.platform.extensions.invoke('network.client',()=>missing('직접 서버 접속의 자연 Client'),app).directMeta();direct.select(endpoint);
        app._gameData.set('multiplayerServerAddress',direct.endpoint);app.platform.extensions.invoke('lan.saveMetaServerAddress',()=>{},app,direct.endpoint);
        this.#resumeLan=false;this.queueConnect(8); // 입력창이 닫힌 뒤 실제 State19 준비를 시작한다.
    }
    // 실제 State19(Fort·Core·CS 준비)를 예약한다. direct면 선택한 주소로 직접 접속하고, 아니면 기존 UDP 검색·필요 시 로컬 서버를 고른다(cpppj UberGump::RequestMetaServer, 2026-12-24 EL-MPIP-1).
    #requestMeta(direct) {
        const app=this.#live(),world=app._campaignWorld;if(!world||app._clientGameplay.world.editor)throw new Error('메타 접속은 일반 Fort에서만 시작 가능합니다');
        const state=app.platform.extensions.invoke('network.client',()=>missing('메타 접속의 자연 Client'),app).directMeta();if(direct&&!state.active)throw new Error('직접 메타 접속의 유효 주소 없음');if(!direct)state.clear();
        this.closeInput();this.#lan.close();const next=app._clientLocal.state().next;if(next[0]!==0)throw new Error('메타 접속 예약 앞의 실제 다음 State 잔존');
        next[0]=19;next[0x40/4]=0;next[0x44/4]=0xffffffff;app._displayDirty=true;
    }
    // 현재 실제 모달만 브라우저 문자 경계에 공개한다.
    inputToken(){return this.#dialog?.current()??0;}
    // World 반납/부분 실패 전에 모달과 문자 분배를 원래 상태로 돌린다.
    closeInput(){this.#resumeLan=false;if(this.#nativeInputPrevious!==null){if(this.#app._canvas&&this.#app._layout.visible)this.#app._deactivateClientTextInput();this.#app._clientNativeInputEnabled=this.#nativeInputPrevious;this.#nativeInputPrevious=null;}this.#dialog?.close();this.#dialog=null;this.#inputWorld=null;}
    // World가 교체되기 전에 입력/자기 LAN 창을 함께 정리한다. 옵션 공장 소유 창은 별도로 남긴다.
    close(){this.closeInput();this.#lan.retire();}
    // 같은 Root에 실제 생성한 마지막 토큰이며 새 창을 만들지 않는다.
    current() { this.#live();return this.#token; }
    // Gump 노드는 실제 Client 옵션 공장이 반납한다. 이 비소유 선택 장치만 먼저 닫는다.
    dispose() { this.closeInput();this.#lan.dispose();this.#disposed=true;this.#token=0;this.#app=this.#request=this.#local=this.#changeName=null; }
}
