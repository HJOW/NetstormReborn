// 같은 일반 Fort의 실제 LAN 대기실을 HTML·프레임 Poll·Client 소켓 수명에 연결한다.
import {prepareDialogContent} from '../../../webpj/www/ui/html-text.js';
import {TellWindow} from '../../../webpj/www/ui/tell-window.js';
import {BUTTON_SOUND_NAME} from '../../../webpj/www/assets/menu-assets.js';
import {decodeOriginalText} from '../../../webpj/www/assets/text-encoding.js';
import {lanHtmlText} from '../editor/netstorm-lan-choice.js';
import {freezeNetstormModLanSnapshot} from './netstorm-mod-lan-snapshot.js';
import {NetstormLanBattleRequest} from './netstorm-lan-battle-request.js';

// 한 Client의 현재 창/대기실과 OS 준비 세대를 보유한다. 실제 게임 World는 소유하지 않는다.
export class NetstormLanLobbyUi {
    #app;#local;#network;#requests;#lobby=null;#world=null;#dialog=null;#body=''; // 같은 Client와 자기 표시/시작 요청이다.
    #generation=0;#opening=null;#preparing=new Set();#closing=new Set();#disposed=false; // 늦은 준비·종료를 실제 소켓 반납까지 추적한다.
    // 생성은 창·소켓·State·MOD 저장소를 열지 않는다.
    constructor(app,network){this.#app=app;this.#local=app._clientLocal;this.#network=network;this.#requests=new NetstormLanBattleRequest(this.#local);}
    // 실제 설치된 같은 비편집 Fort만 호출의 부모가 된다.
    #fort(){const app=this.#app;if(this.#disposed||app._clientLocal!==this.#local)throw new Error('반납/교체한 LAN 대기실 UI');const world=app._campaignWorld;if(!world?.session().loaded||!app._surfaceStorage.ownerMode.fort||app._clientGameplay.world.editor)throw new Error('LAN 대기실의 설치된 실제 일반 Fort 필요');return world;}
    // 자기 HTML만 닫고 다른 Tell/옵션 창과 원래 World는 보존한다.
    #closeDialog(){const app=this.#app,dialog=this.#dialog;this.#dialog=null;this.#body='';if(!dialog)return;dialog.close();if(app._mainMenu?.dialog===dialog)app._mainMenu.setDialog(null);if(app._tellDialog===dialog){app._tellDialog=null;app._tellBriefing=false;}app._displayDirty=true;}
    // 같은 본문/창이면 유지하고 명단·실패가 바뀐 경우만 원문 폭440으로 다시 배치한다.
    #show(body){
        if(body===this.#body&&this.#dialog&&!this.#dialog.closed)return;
        this.#closeDialog();const app=this.#app,view=this.#world.mapView(),content=prepareDialogContent(body,{substitute:(text)=>app._gameData.substitute(text),okButton:app._gameData.get('OkButton')??undefined});
        const dialog=new TellWindow({resources:app._resources,content,screen:{left:view.left,top:view.top,width:view.right-view.left,height:view.bottom-view.top},requested:{width:440,height:0},nowSeconds:app._frameSeconds,now:()=>app._frameSeconds,onCommand:(command)=>app._onDialogCommand(command),onSound:()=>app._audio?.playSound(BUTTON_SOUND_NAME)});
        this.#dialog=dialog;this.#body=body;dialog.fit();dialog.place();app._mainMenu.setDialog(dialog);app._tellDialog=dialog;app._tellBriefing=false;app._displayDirty=true;
    }
    // 같은 Client 채널은 남기고 자기 TCP의 OS 반납 완료를 장부에서 기다린다.
    #retire(lobby){if(!lobby)return;const pending=this.#network.releaseLobby(lobby);this.#closing.add(pending);pending.then(()=>this.#closing.delete(pending),()=>{});}
    // 취소/새 Fort는 준비 결과도 무효화한다. 시작 인계 때만 이미 예약한 같은 요청을 보존한다.
    close(preserveBattle=false){this.#generation++;this.#opening=null;this.#closeDialog();const lobby=this.#lobby;this.#lobby=null;this.#world=null;if(!preserveBattle)this.#requests.cancel();this.#retire(lobby);}
    // 명시 Host/Join만 소켓을 연다. 같은 열린 host의 Start는 새 채널/구성을 만들지 않는다.
    start(host,startOnly=false){
        const world=this.#fort();if(this.#opening)return this.#opening;
        if(this.#lobby){if(!host||!this.#lobby.isHost())throw new Error('이미 열린 다른 역할의 LAN 대기실');this.#lobby.start();this.#showLobby();return Promise.resolve();}
        if(startOnly)throw new Error('LAN Start의 실제 열린 host 대기실 없음');
        this.close();this.#world=world;const generation=this.#generation,app=this.#app,current=()=>!this.#disposed&&generation===this.#generation&&app._clientLocal===this.#local&&app._campaignWorld===world;
        const pending=(async()=>{
            let lobby=null;
            try{
                await Promise.all([...this.#closing]);if(!current())return;
                const mods=await freezeNetstormModLanSnapshot(app);if(!current())return;
                lobby=await this.#network.createLobby(mods);if(!current()){this.#retire(lobby);return;}
                this.#lobby=lobby;const subscriber=app._clientSubscriber.mySubscriber().value>>>0,bytes=app._clientSubscriber.handle(),end=bytes.indexOf(0),name=String.fromCharCode(...bytes.subarray(0,end<0?bytes.length:end)),port=app._gameData.readInt('lanLobbyPort',6800).value>>>0,game=app._clientGameplay.gameServerPort().value>>>0;
                if(host)await lobby.host(subscriber,name,port,game,(app._gameClock.unixSeconds()^subscriber)>>>0);
                else await lobby.join(subscriber,name,app._gameData.get('lanServerAddress')||'127.0.0.1',port,game);
                if(current())this.#showLobby();else this.#retire(lobby);
            }catch(error){
                if(lobby&&this.#lobby===lobby)this.#lobby=null;this.#retire(lobby);
                if(current())this.#show('<h2>LAN</h2><p>'+lanHtmlText(error.message)+'\n$Button='+app._resources.translate('Back')+',Connect,1\n');
            }
        })();this.#opening=pending;this.#preparing.add(pending);pending.finally(()=>{this.#preparing.delete(pending);if(this.#opening===pending)this.#opening=null;}).catch(()=>{});return pending;
    }
    // 실제 좁은 이름을 표시 경계에서만 해독하고 원격 HTML 기호는 텍스트로 보호한다.
    #showLobby(){
        const lobby=this.#lobby;if(!lobby)return;const tr=(text)=>this.#app._resources.translate(text);let body='<h2>'+lanHtmlText(tr('Local TCP/IP Battle'))+'</h2>';
        for(const participant of lobby.participants())body+='<p>'+(participant.slot+1)+'. '+lanHtmlText(decodeOriginalText(Uint8Array.from(participant.name,(letter)=>letter.charCodeAt(0))))+' '+lanHtmlText(participant.address); // 실제 가입 순서/슬롯을 유지한다.
        if(lobby.error())body+='<p>'+lanHtmlText(lobby.error());
        if(!lobby.failed()){if(lobby.starting())body+='<p>'+lanHtmlText(tr('Waiting for all players...'));else if(lobby.isHost())body+='\n$Button='+tr('Start Battle')+',Connect,5\n';else body+='<p>'+lanHtmlText(tr('Waiting for host...'));}
        this.#show(body+'\n$Button='+tr('Cancel')+',Connect,6\n');
    }
    // 실제 Poll·ACK/drain 뒤 TakeBattle 한 번만 같은 next7/소유 Zone에 인계한다.
    poll(){
        if(this.#disposed)return;if(this.#world&&this.#world!==this.#app._campaignWorld){this.close();return;}
        const lobby=this.#lobby;if(!lobby||this.#opening)return;lobby.poll();const battle=lobby.takeBattle();
        if(battle){this.#requests.reserve(battle,this.#app._clientSubscriber.handle().slice());this.close(true);return;}
        this.#showLobby();
    }
    // 후속 State7 부모는 같은 실제 예약을 조회하며 다음 프레임 전에 성공값을 합성하지 않는다.
    battleRequest(){return this.#requests.current();}
    // 현재 자기 TCP만 진단/집중 검사에 빌린다. 새 대기실을 만들지 않는다.
    current(){return this.#lobby;}
    // 같은 입력이 시작한 MOD 고정/채널/Host·Join 완료만 빌린다. 조회로 새 준비를 시작하지 않는다.
    pendingInput(){return this.#opening;}
    // 준비 중 취소의 늦은 TCP도 반납한 뒤 UI의 Client 참조를 놓는다.
    async dispose(){if(this.#disposed)return;this.close();this.#disposed=true;await Promise.all([...this.#preparing]);await Promise.all([...this.#closing]);this.#app=this.#local=this.#network=null;}
}
