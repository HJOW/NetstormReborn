// 실제 일반 Session·Login·패킷 장부로 BeginGeneral만 실행한다. UI/OS 경계는 호출·명시 실패를 관측한다.
import {nativeEditorClientScene} from './editor-native-client-support.mjs';
import {editorCheckpointScene} from './editor-session-support.mjs';
import {makeGeneralBattleWorldInstall} from '../src/network/general-battle-world-install.js';
import {beginGeneralBattleLogin} from '../src/network/general-battle-login-begin.js';
import {RawCampaignSessionLoginFront} from '../../webpj/www/core/raw-campaign-session-login-front.js';
import {LocalMissionTransport,makeLocalMissionZone} from '../../webpj/www/core/local-mission-transport.js';
import {bindInternalCampaignTransport} from '../../webpj/www/core/campaign-transport-services.js';

// 원문 전체 BYTE/비트는 hex로 기록하고 host 주소를 만들지 않는다.
const hex=(view)=>Buffer.from(new Uint8Array(view.buffer,view.byteOffset,view.byteLength)).toString('hex');
// 선택된 효과·입력 변경을 CPP 사례와 같은 번호로 지정한다.
export function generalBattleBeginInput(id){
    const c={id,zone:0,stored:false,simul:false,reconnect:false,parent:true,missing:'',failure:'',change:0};
    if([1,2,4,14,24,32,34,35,41,43].includes(id))c.zone=1;
    if([2,14,32,41,43].includes(id))c.stored=true;
    if([3,4,15,23,34].includes(id))c.simul=true;
    if([5,22,40].includes(id))c.reconnect=true;
    if(id===6)c.zone=2;if(id===7)c.parent=false;
    const missing={15:'listen',16:'renderer',17:'ui',18:'wall',19:'progress',20:'palette',21:'clearChat',22:'reconnect'};c.missing=missing[id]??'';
    const failure={23:'listen',24:'serve',25:'renderer',26:'ui',27:'wall',28:'progress',29:'palette',30:'clear64',31:'clear128'};c.failure=failure[id]??'';
    if([32,33,34,39,40,41,43].includes(id))c.change=id;
    return c;
}

// 한 사례의 실제 외곽 Session과 장기 물리를 만든다. 호출자는 dispose로 실제 대여와 자기 임시 파일을 반납한다.
export function generalBattleBeginScene(input){
    const cleanups=[],t={after:(callback)=>cleanups.push(callback)},events=[];let n,session,front,wire,request,owner,effects,lease;const issued=[];
    const dispose=()=>{front?.dispose();lease?.detach();wire?.dispose();session?.dispose();for(const cleanup of cleanups)cleanup();}; // 짧은 등록/Session부터 반납해 장기 저장소 검사를 통과한다.
    try{
        const base=editorCheckpointScene(t,'new',({game})=>{
            n=nativeEditorClientScene(t,game);const c=n.context;c.local.state().current[0]=7;c.subscribers.handle().fill(0x55);c.gameplay.world.missionPost=false;c.storage.ownerMode.battle=true;c.storage.links.battle=true;c.coreData.select(c.gameplay.player,0,1,1);
            c.missionOptions.fill(0);c.missionOptions[7]=1;request={handle:'General',reconnect:false,zone:new Uint8Array(0),storedZone:false,zoneToken:0,consumed:false,starting:{zonePending:0,gameTicks:0,sourceType:0}};
            const extension=makeGeneralBattleWorldInstall(request);return{worldInstall:extension,adoptPreparedWorld:true,adoptInitializedPlayers:true,localLogin:{},missionFortImage:undefined,missionFortFileSelect:()=>{throw new Error('미선택 Fort 읽기');},gameplayGlobals:c.gameplay,surfaceStorage:c.storage,localStateGlobals:c.local,subscriberGlobals:c.subscribers,playerRecords:c.players,coreDataGlobals:c.coreData,randomGlobals:c.random,spGlobals:c.spGlobals,processKernel:c.kernel,templateStorage:c.templates,missionOptions:c.missionOptions,kencloudGlobals:c.kencloud,connectionRegistry:c.connections,connectionActivityGlobals:c.activity};
        });
        session=base.session;owner=base.owner;const c=n.context,local=c.local,b=local.state();owner.globals.mySubscriber=1;owner.core.processState.server=false;owner.state.assetState.writeBoss(false);for(let ally=0;ally<9;ally++)c.players.alliances()[ally*9+ally]=1; // 실제 Client 초기화의 자기 동맹 입력을 명시하며 이후 몸체는 이 물리를 그대로 사용한다.
        wire=new LocalMissionTransport(owner.players,()=>owner.core.processState.server,{now:()=>{throw new Error('미선택 수신 시각');},record:()=>{throw new Error('미선택 수신 기록');},terminate:()=>{throw new Error('미선택 종료');},close:()=>{},release:()=>{}},c.connections);
        lease=wire.dispatch.registrations.bindSession(session);const transport=bindInternalCampaignTransport(wire);transport.detachSession=()=>lease.detach();transport.callbacksActive=()=>wire.dispatch.registrations.connectionCallbackActive();
        const event=(name,value)=>{events.push(name+(value===undefined?'':':'+value));if(input.failure===name)throw new Error('hook:'+name);}; // 외부 실패는 앞선 실제 쓰기를 보존한다.
        effects={transport,configInt:(name,fallback)=>{event('config',name);return name==='gameServerPort'?(input.change===34?0xffffffff:6801):fallback;},wallSeconds:()=>{event('wall');return 100.25;},initializeRenderer:()=>{event('renderer');if(input.change===33)owner.core.processState.server=true;},uiMode:(mode)=>{event('ui',mode);if(input.change===39)b.current[33]=1;},selectReconnectFort:()=>{event('reconnect');if(input.change===40)b.current[33]=0;},progress:(kind,value)=>event('progress',kind+':'+value),battlePalette:()=>event('palette')};
        transport.listen=(port)=>event('listen',port);transport.serve=(port)=>{event('serve',port);if(input.change===32)b.current[32]=issued[1];if(input.change===43)b.current[32]=999;};
        owner.services.ai.participation.clearChat=(mask)=>event('clear'+mask);front=new RawCampaignSessionLoginFront(owner,effects,session);front.bindServer(()=>{throw new Error('미선택 월드 설치');});front.bindClient();front.registerReceivers();
        const packet=makeLocalMissionZone().bytes().slice(); // 원문 패킷 작성기와 같은 실제86BYTE를 명시 입력으로 사용한다.
        request.storedZone=input.stored;request.starting.zonePending=input.zone===0?0:1;if(input.zone===1){if(input.stored){issued.push(local.zonePackets().adopt(packet));if([32,41,43].includes(input.change))issued.push(local.zonePackets().adopt(Uint8Array.of(1,2,3)));request.zoneToken=input.change===41?issued[1]:issued[0];b.current[32]=issued[0];}else request.zone=packet;}
        local.simulconnect().value=input.simul;local.savedGame().value=false;b.current[33]=Number(input.reconnect);b.next[32]=77;b.immediate[32]=88;b.immediate[0]=input.id===42?9:0;
        if(input.id===8)request.consumed=true;if(input.id===9)request.starting=null;if(input.id===10)b.current[0]=8;if(input.id===11)effects.transport=null;if(input.id===12)owner.globals.missionPost=true;if(input.id===13)owner.objectState.mission=true;if(input.id===14)b.current[32]=999;if(input.id===35)request.zone=request.zone.subarray(0,4);if(input.id===36)request.storedZone=true;if(input.id===37)request.zone=packet;if(input.id===38)c.missionOptions[7]=4;
        if(input.missing==='listen')front.transport.listen=undefined;for(const [label,key] of [['renderer','initializeRenderer'],['ui','uiMode'],['wall','wallSeconds'],['progress','progress'],['palette','battlePalette'],['reconnect','selectReconnectFort']])if(input.missing===label)effects[key]=undefined; // 미선택 경계는 미리 요구하지 않는다.
        if(input.missing==='clearChat')owner.services.ai.participation.clearChat=undefined;
        local.clockSynchronization().connection=0x12345678;local.clockSynchronization().replyMode=7;local.clockSamples().sent=11;local.clockSamples().received=12;local.clockSamples().latencyMilliseconds=13;local.clockSamples().next=14.25;local.clockSamples().samples[3].fill(0xa5);
        c.random.crt.setState(0x10203040);c.random.game.setState(0x11223344);events.length=0;
        const snapshot=()=>{const aux=c.gameplay.gameAux(),clock=local.clockSamples();return{state:local.blocks().map(hex).join(''),players:hex(owner.players),alliances:hex(c.players.alliances()),handle:hex(owner.handle),core:hex(c.coreData.current),coreRecords:hex(c.coreData.records()),coreCache:hex(c.coreData.cached()),known:owner.playerState.playerKnown,owner:owner.playerState.battleOwner,templateOwner:owner.playerState.templateOwner,server:owner.core.processState.server,boss:owner.state.assetState.readBoss(),saved:local.savedGame().value,activityEnd:local.activityEnd().value,captureEnd:local.captureEnd().value,zone:hex(local.zoneWords()),active:[c.activity.activeStamp().value,c.activity.activeZoneWord().value],random:[c.random.crt.state,c.random.game.state],density:[aux.archipelagoMinimum,aux.archipelagoMaximum,aux.archipelagoPercent],options:hex(owner.battleOptions),clock:[local.clockSynchronization().connection,local.clockSynchronization().replyMode,clock.latencyMilliseconds,clock.sent,clock.received,clock.next],samples:clock.samples.map(hex).join(''),registered5:Boolean(front.transport.dispatch.registration(5).receive||front.transport.dispatch.registration(5).directReceive),ui:front.uiMode,request:{consumed:request.consumed,storedZone:request.storedZone,zoneToken:request.zoneToken,zone:hex(request.zone),starting:request.starting},copies:issued.map((token)=>{try{return{token,bytes:hex(local.zonePackets().acquire(token))};}catch{return{token,bytes:null};}})};}; // 실패에서도 전체 실제 물리와 남은 소유 할당을 기록한다.
        return{owner,front,effects,request,context:c,events,session,input,snapshot,run:()=>beginGeneralBattleLogin(front,owner,effects,request,input.parent),dispose};
    }catch(error){dispose();throw error;}
}

// 명시 CPP 사례와 같은 실제 입력을 실행하고 부분 실패 종류/전체 결과를 반환한다.
export function runGeneralBattleBegin(id){const s=generalBattleBeginScene(generalBattleBeginInput(id));try{const input=s.snapshot();let error='none';try{s.run();}catch(failure){error=failure.message.startsWith('hook:')?failure.message:failure instanceof RangeError?'range':failure instanceof TypeError?'argument':'logic';}return{input,result:s.snapshot(),error,events:s.events};}finally{s.dispose();}}
