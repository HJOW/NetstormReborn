// CPP가 기록한 명시 Client 입력을 같은 실제 JS 외곽 생성자에 재생한다. 기대 결과를 JS에서 합성하지 않는다.
import {nativeEditorClientScene} from './editor-native-client-support.mjs';
import {editorCheckpointScene} from './editor-session-support.mjs';
import {RawCampaignSession} from '../../webpj/www/core/raw-campaign-session.js';
import {makeGeneralBattleWorldInstall} from '../src/network/general-battle-world-install.js';
import {samePointer} from '../../webpj/www/core/raw-player-core-data.js';
// 현재 뷰의 실제 BYTE/폭만 hex로 기록한다.
const hex=(view)=>view?Buffer.from(new Uint8Array(view.buffer,view.byteOffset,view.byteLength)).toString('hex'):'',bytes=(value)=>Uint8Array.from(Buffer.from(value,'hex'));
// 같은 물리 뷰에 입력 BYTE를 복사하고 길이 불일치를 숨기지 않는다.
function copy(view,value){const input=bytes(value),target=new Uint8Array(view.buffer,view.byteOffset,view.byteLength);if(input.length!==target.length)throw new Error('CPP 입력 물리 폭 불일치');target.set(input);}
// 실제 현재 Core의 alias만 기록하며 호스트 주소나 새 token을 만들지 않는다.
function coreTag(c){const selected=c.coreData.current,players=c.players.records();if(selected===null)return'null';if(samePointer(selected,c.coreData.cached()))return'cache';return selected.buffer===players.buffer&&selected.byteOffset>=players.byteOffset&&selected.byteOffset-players.byteOffset<players.length?'player:'+(selected.byteOffset-players.byteOffset):'foreign';}
// CPP와 같은 모든 공개 BYTE/현재 모드·난수·SP/물리 대여를 읽는다.
function snapshot(c){const g=c.gameplay,s=c.storage,r=c.random,local=c.local;return{state:local.blocks().map((block)=>hex(block)).join(''),players:hex(c.players.records()),alliances:hex(c.players.alliances()),handle:hex(c.subscribers.handle()),headers:hex(c.templates.headers()),coreTag:coreTag(c),core:hex(c.coreData.current),records:hex(c.coreData.records()),cache:hex(c.coreData.cached()),active:c.coreData.active,random:[r.crt.state,r.game.state,r.gameMode,r.fortCoreSeed],mode:[Number(s.ownerMode.fort),Number(s.ownerMode.battle),Number(s.ownerMode.challenge),Number(s.links.battle),Number(s.links.mission),g.world.editor,Number(g.world.missionPost),Number(g.server().value),Number(g.boss().value),g.player.playerKnown,g.player.battleOwner,g.player.templateOwner],pool:[s.pool.capacity,s.pool.freeCount],generation:s.generation,borrowed:[Number(s.borrowed),Number(g.borrowed())],sp:Array.from({length:9},(_,owner)=>c.sp.get(owner))};}

// 각 CPP 행은 독립 실제 Client/할당/전체 Session을 사용하며 자기 임시 파일/대여만 반납한다.
export function replayGeneralBattleWorld(row){
    const cleanups=[],t={after:(callback)=>cleanups.push(callback)},events=[];let context,session,created=null,error='none',result;
    try{
        editorCheckpointScene(t,'new',({game})=>{
            const native=nativeEditorClientScene(t,game),c=native.context,input=row.input;context=c;
            const state=bytes(input.state);for(const [index,block] of c.local.blocks().entries())copy(block,Buffer.from(state.subarray(index*144,(index+1)*144)).toString('hex')); // 다섯 실제 블록의 같은 입력을 복사한다.
            copy(c.players.records(),input.players);copy(c.players.alliances(),input.alliances);copy(c.subscribers.handle(),input.handle);copy(c.templates.headers(),input.headers);copy(c.coreData.records(),input.records);copy(c.coreData.cached(),input.cache);c.coreData.active=input.active;
            if(input.coreTag==='null')c.coreData.current=null;else if(input.coreTag==='cache')c.coreData.current=c.coreData.cached().subarray(0,input.core.length/2);else if(input.coreTag.startsWith('player:')){const offset=Number(input.coreTag.slice(7));c.coreData.current=c.players.records().subarray(offset,offset+input.core.length/2);}else c.coreData.current=bytes(input.core);
            const [fort,battle,challenge,linkBattle,mission,editor,post,server,boss,known,owner,templateOwner]=input.mode;Object.assign(c.storage.ownerMode,{fort:Boolean(fort),battle:Boolean(battle),challenge:Boolean(challenge)});Object.assign(c.storage.links,{battle:Boolean(linkBattle),mission:Boolean(mission)});c.gameplay.world.editor=editor;c.gameplay.world.missionPost=Boolean(post);c.gameplay.server().value=Boolean(server);c.gameplay.boss().value=Boolean(boss);Object.assign(c.gameplay.player,{playerKnown:known,battleOwner:owner,templateOwner});
            for(let owner=0;owner<9;owner++)if(c.sp.get(owner)!==input.sp[owner])c.sp.set(owner,input.sp[owner]); // 실제 분산 저장소에 명시한 시작 DWORD만 공급한다. 이후 생성자의 난수 입력은 아래 CPP 기록으로 고정한다.
            c.random.crt.setState(input.random[0]);c.random.game.setState(input.random[1]);c.random.gameMode=input.random[2];c.random.fortCoreSeed=input.random[3];c.missionOptions.fill(0);
            const before=snapshot(c);if(JSON.stringify(before)!==JSON.stringify(input))throw new Error('CPP 생성자 입력 재생 불일치');
            const request={handle:String.fromCharCode(...bytes(row.name)),reconnect:row.reconnect},extension=makeGeneralBattleWorldInstall(request),unused=()=>{throw new Error('선택되지 않은 실제 소리');}; // 미선택 소리/파일에 정상 반환값을 넣지 않는다.
            return{adoptPreparedWorld:true,adoptInitializedPlayers:row.id!==18,worldInstall:extension,localLogin:{},missionFortImage:row.id===21?Uint8Array.of(0x42):undefined,missionFortFileSelect:row.id===10?undefined:()=>{events.push('file');throw new Error('생성 중 파일 선택');},...(row.id===17?{soundNames:null}:{}),
                gameplayGlobals:c.gameplay,surfaceStorage:c.storage,localStateGlobals:c.local,subscriberGlobals:c.subscribers,playerRecords:c.players,coreDataGlobals:c.coreData,randomGlobals:c.random,spGlobals:c.spGlobals,processKernel:c.kernel,templateStorage:c.templates,missionOptions:c.missionOptions,kencloudGlobals:c.kencloud,connectionRegistry:c.connections,connectionActivityGlobals:c.activity,
                unixSeconds:()=>{events.push('unix');return 1700000000;},production:{allocationBytes:(data)=>{events.push('production:'+data.length);data.fill(0xa5);}},ai:{allocationBytes:(data)=>{events.push('ai:'+data.length);data.fill(0xa6);}},sound:{wallSeconds:()=>{events.push('wall');return 100.25;},playLoopAt:unused,playOnceAt:unused,play:unused,stop:unused,isPlaying:unused}};
        },(...args)=>{session=new RawCampaignSession(...args);created=snapshot(context);return session;});
    }catch(failure){error=failure instanceof TypeError?'argument':failure instanceof RangeError?'range':'logic';if(!context||failure.message==='CPP 생성자 입력 재생 불일치')throw failure;}
    finally{try{session?.dispose();if(context)result=snapshot(context);}finally{for(const cleanup of cleanups)cleanup();}} // 실제 Session 반납 뒤 공개 관측을 보관하고 장기 Client/임시 파일을 정리한다.
    return{created,result,error,events};
}
