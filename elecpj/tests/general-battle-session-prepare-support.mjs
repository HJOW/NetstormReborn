// CPP 공개 Session 전송 대여/실제 준비를 같은 전체 Client/Session과 실제 내부 복합 전송으로 재생한다.
import {generalBattleBeginScene,generalBattleBeginInput} from './general-battle-login-begin-support.mjs';
import {ElectronCompositeMissionTransport} from '../src/network/composite-mission-transport.js';
import {RawConnectionRegistry} from '../../webpj/www/core/raw-connection-registry.js';
import {LocalMissionProgress} from '../../webpj/www/core/raw-local-mission-state.js';
import {samePointer} from '../../webpj/www/core/raw-player-core-data.js';
// 현재 뷰의 실제 BYTE/폭만 hex로 기록한다.
const hex=(view)=>view?Buffer.from(new Uint8Array(view.buffer,view.byteOffset,view.byteLength)).toString('hex'):'',bytes=(value)=>Uint8Array.from(Buffer.from(value,'hex'));
// 같은 물리 뷰에 입력 BYTE를 복사하고 길이 불일치를 숨기지 않는다.
function copy(view,value){const input=bytes(value),target=new Uint8Array(view.buffer,view.byteOffset,view.byteLength);if(input.length!==target.length)throw new Error('CPP 입력 물리 폭 불일치');target.set(input);}
// 실제 현재 Core의 alias만 기록하며 호스트 주소나 새 token을 만들지 않는다.
function coreTag(c){const selected=c.coreData.current,players=c.players.records();if(selected===null)return'null';if(samePointer(selected,c.coreData.cached()))return'cache';return selected.buffer===players.buffer&&selected.byteOffset>=players.byteOffset&&selected.byteOffset-players.byteOffset<players.length?'player:'+(selected.byteOffset-players.byteOffset):'foreign';}
// CPP와 같은 모든 공개 BYTE/현재 모드·난수·SP/물리 대여를 읽는다.
function baseSnapshot(c){const g=c.gameplay,s=c.storage,r=c.random,local=c.local;return{state:local.blocks().map((block)=>hex(block)).join(''),players:hex(c.players.records()),alliances:hex(c.players.alliances()),handle:hex(c.subscribers.handle()),headers:hex(c.templates.headers()),coreTag:coreTag(c),core:hex(c.coreData.current),records:hex(c.coreData.records()),cache:hex(c.coreData.cached()),active:c.coreData.active,random:[r.crt.state,r.game.state,r.gameMode,r.fortCoreSeed],mode:[Number(s.ownerMode.fort),Number(s.ownerMode.battle),Number(s.ownerMode.challenge),Number(s.links.battle),Number(s.links.mission),g.world.editor,Number(g.world.missionPost),Number(g.server().value),Number(g.boss().value),g.player.playerKnown,g.player.battleOwner,g.player.templateOwner],pool:[s.pool.capacity,s.pool.freeCount],generation:s.generation,borrowed:[Number(s.borrowed),Number(g.borrowed())],sp:Array.from({length:9},(_,owner)=>c.sp.get(owner))};}

// Front 앞단 장면의 기존 명시 대여만 반납하고 새 공개 API가 실제 같은 Session에 전송을 연결하도록 둔다.
export function generalSessionPrepareScene(input,id=0){
    const s=generalBattleBeginScene(generalBattleBeginInput(0)),c=s.context,o=s.owner,events=[];
    s.front.dispose();s.effects.transport.detachSession();
    const state=bytes(input.state);for(const [index,block] of c.local.blocks().entries())copy(block,Buffer.from(state.subarray(index*144,(index+1)*144)).toString('hex')); // 다섯 실제 블록의 같은 입력을 복사한다.
    copy(c.players.records(),input.players);copy(c.players.alliances(),input.alliances);copy(c.subscribers.handle(),input.handle);copy(c.templates.headers(),input.headers);copy(c.coreData.records(),input.records);copy(c.coreData.cached(),input.cache);c.coreData.active=input.active;
    if(input.coreTag==='null')c.coreData.current=null;else if(input.coreTag==='cache')c.coreData.current=c.coreData.cached().subarray(0,input.core.length/2);else if(input.coreTag.startsWith('player:')){const offset=Number(input.coreTag.slice(7));c.coreData.current=c.players.records().subarray(offset,offset+input.core.length/2);}else c.coreData.current=bytes(input.core);
    const [fort,battle,challenge,linkBattle,mission,editor,post,server,boss,known,owner,templateOwner]=input.mode;Object.assign(c.storage.ownerMode,{fort:Boolean(fort),battle:Boolean(battle),challenge:Boolean(challenge)});Object.assign(c.storage.links,{battle:Boolean(linkBattle),mission:Boolean(mission)});c.gameplay.world.editor=editor;c.gameplay.world.missionPost=Boolean(post);c.gameplay.server().value=Boolean(server);c.gameplay.boss().value=Boolean(boss);Object.assign(c.gameplay.player,{playerKnown:known,battleOwner:owner,templateOwner});
    for(let owner=0;owner<9;owner++)if(c.sp.get(owner)!==input.sp[owner])c.sp.set(owner,input.sp[owner]); // 실제 분산 저장소에 명시한 시작 DWORD만 공급한다. 이후 공개 준비 API의 난수 입력은 아래 CPP 기록으로 고정한다.
    c.random.crt.setState(input.random[0]);c.random.game.setState(input.random[1]);c.random.gameMode=input.random[2];c.random.fortCoreSeed=input.random[3];

    const event=(name)=>{events.push(name);const failures=['renderer','ui:2','wall','clear64','clear128','progress:5:0'];if(id>=9&&id<=14&&name===failures[id-9])throw new Error('hook:'+name);if(id===15&&name==='palette')throw new Error('hook:palette');}; // 명시 장치 실패만 공급하고 앞선 실제 쓰기를 보존한다.
    o.services.localLogin={configInt:(name,fallback)=>{event('config:'+name);return fallback;},initializeRenderer:()=>event('renderer'),uiMode:(value)=>event('ui:'+value),wallSeconds:()=>{event('wall');return 100.25;},progress:(kind,value)=>event('progress:'+Object.values(LocalMissionProgress).indexOf(kind)+':'+value),battlePalette:()=>event('palette')};
    o.services.ai.participation.clearChat=(mask)=>event('clear'+mask);
    const registry=id===6?new RawConnectionRegistry():c.connections,unused=()=>{throw new Error('미선택 전송 효과');},transport=new ElectronCompositeMissionTransport('InternalMission',o.players,()=>o.core.processState.server,{now:unused,record:unused,terminate:unused,close:()=>{},release:()=>{}},registry,c);
    const snapshot=()=>({...baseSnapshot(c),loaded:o.loaded,login:Boolean(o.login),modules:[Boolean(o.building),Boolean(o.motion),Boolean(o.carrierDrop),Boolean(o.priestPrayer),Boolean(o.buildingMover),Boolean(o.cursor)],ready:s.session.localConnectionReady(),shared:s.session.sharedConnectionTransport()===transport,callbacks:s.session.connectionCallbackActive(),consumed:s.request.consumed,activityEnd:c.local.activityEnd().value,registered:Array.from({length:137},(_,index)=>{const r=transport.dispatch.registration(index+1);return r.receive||r.directReceive?'1':'0';}).join('')}); // 모든 지원 등록 칸과 실제 모듈·준비/성공의 구분을 원문처럼 기록한다.
    return{...s,transport,events,snapshot,dispose:async()=>{s.session.detachConnectionTransport();s.dispose();await transport.dispose();}};
}
// 같은 API 순서와 실제 Promise 완료/부분 실패를 관측한다. 기대 출력은 CPP fixture에서만 읽는다.
export async function replayGeneralSessionPrepare(row){
    const s=generalSessionPrepareScene(row.input,row.id),session=s.session,transport=s.transport,id=row.id;let error='none';
    try{
        const input=s.snapshot();if(JSON.stringify(input)!==JSON.stringify(row.input))throw new Error('CPP Session 준비 입력 불일치');
        try{
    if(id===4)session.bindConnectionTransport(null,session);
    else if(id===5)session.bindConnectionTransport(transport,null);
    else if(id===7)await session.prepareLocalConnectionForState();
    else{session.bindConnectionTransport(transport,session);if(id===3)session.bindConnectionTransport(transport,session);if(id===2)session.detachConnectionTransport();if(id===1||id===8||id>=9)await session.prepareLocalConnectionForState();if(id===8)session.bindConnectionTransport(transport,session);if(id===16)await session.prepareLocalConnectionForState();if(id===17)session.detachConnectionTransport();}
        }catch(failure){error=failure.message.startsWith('hook:')?failure.message:failure instanceof TypeError?'argument':failure instanceof RangeError?'range':'logic';}
        return{input,result:s.snapshot(),error,events:s.events};
    }finally{await s.dispose();}
}
