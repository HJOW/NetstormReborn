// 실제 CPP Session::WriteReconnect의 명시 입력과 파일 요청·SP/복구 전역을 독립 JS Session에서 재생한다.
import {generalBattleBeginScene,generalBattleBeginInput} from './general-battle-login-begin-support.mjs';
import {samePointer} from '../../webpj/www/core/raw-player-core-data.js';
import {writeGeneralBattleReconnect} from '../src/network/general-battle-reconnect-write.js';
// 현재 뷰의 실제 BYTE/폭만 hex로 기록한다.
const hex=(view)=>view?Buffer.from(new Uint8Array(view.buffer,view.byteOffset,view.byteLength)).toString('hex'):'',bytes=(value)=>Uint8Array.from(Buffer.from(value,'hex'));
// 같은 물리 뷰에 입력 BYTE를 복사하고 길이 불일치를 숨기지 않는다.
function copy(view,value){const input=bytes(value),target=new Uint8Array(view.buffer,view.byteOffset,view.byteLength);if(input.length!==target.length)throw new Error('CPP 입력 물리 폭 불일치');target.set(input);}
// 실제 현재 Core의 alias만 기록하며 호스트 주소나 새 token을 만들지 않는다.
function coreTag(c){const selected=c.coreData.current,players=c.players.records();if(selected===null)return'null';if(samePointer(selected,c.coreData.cached()))return'cache';return selected.buffer===players.buffer&&selected.byteOffset>=players.byteOffset&&selected.byteOffset-players.byteOffset<players.length?'player:'+(selected.byteOffset-players.byteOffset):'foreign';}
// CPP와 같은 모든 공개 BYTE/현재 모드·난수·SP/물리 대여를 읽는다.
function baseSnapshot(c){const g=c.gameplay,s=c.storage,r=c.random,local=c.local;return{state:local.blocks().map((block)=>hex(block)).join(''),players:hex(c.players.records()),alliances:hex(c.players.alliances()),handle:hex(c.subscribers.handle()),headers:hex(c.templates.headers()),coreTag:coreTag(c),core:hex(c.coreData.current),records:hex(c.coreData.records()),cache:hex(c.coreData.cached()),active:c.coreData.active,random:[r.crt.state,r.game.state,r.gameMode,r.fortCoreSeed],mode:[Number(s.ownerMode.fort),Number(s.ownerMode.battle),Number(s.ownerMode.challenge),Number(s.links.battle),Number(s.links.mission),g.world.editor,Number(g.world.missionPost),Number(g.server().value),Number(g.boss().value),g.player.playerKnown,g.player.battleOwner,g.player.templateOwner],pool:[s.pool.capacity,s.pool.freeCount],generation:s.generation,borrowed:[Number(s.borrowed),Number(g.borrowed())],sp:Array.from({length:9},(_,owner)=>c.sp.get(owner))};}


// double의 NaN/부호0과 정수 변환 경계를 원문64비트로 복원한다.
function double(value){const data=bytes(value);return new DataView(data.buffer,data.byteOffset,8).getFloat64(0,true);}
// 현재 double을 JSON 숫자로 정규화하지 않고 little-endian64비트로 기록한다.
function doubleBits(value){const data=new Uint8Array(8);new DataView(data.buffer).setFloat64(0,value,true);return hex(data);}

// 같은 Client/전체 Session과 실제 SP 저장소를 보유한다. File 장치는 동기 요청 바이트와 명시 예외만 기록한다.
export function generalReconnectWriteScene(input,id=0){
    const s=generalBattleBeginScene(generalBattleBeginInput(0)),c=s.context,o=s.owner,events=[];s.front.dispose();s.effects.transport.detachSession();
    const state=bytes(input.state);for(const [index,block] of c.local.blocks().entries())copy(block,Buffer.from(state.subarray(index*144,(index+1)*144)).toString('hex')); // 다섯 실제 블록의 같은 입력을 복사한다.
    copy(c.players.records(),input.players);copy(c.players.alliances(),input.alliances);copy(c.subscribers.handle(),input.handle);copy(c.templates.headers(),input.headers);copy(c.coreData.records(),input.records);copy(c.coreData.cached(),input.cache);c.coreData.active=input.active;
    if(input.coreTag==='null')c.coreData.current=null;else if(input.coreTag==='cache')c.coreData.current=c.coreData.cached().subarray(0,input.core.length/2);else if(input.coreTag.startsWith('player:')){const offset=Number(input.coreTag.slice(7));c.coreData.current=c.players.records().subarray(offset,offset+input.core.length/2);}else c.coreData.current=bytes(input.core);
    const [fort,battle,challenge,linkBattle,mission,editor,post,server,boss,known,owner,templateOwner]=input.mode;Object.assign(c.storage.ownerMode,{fort:Boolean(fort),battle:Boolean(battle),challenge:Boolean(challenge)});Object.assign(c.storage.links,{battle:Boolean(linkBattle),mission:Boolean(mission)});c.gameplay.world.editor=editor;c.gameplay.world.missionPost=Boolean(post);c.gameplay.server().value=Boolean(server);c.gameplay.boss().value=Boolean(boss);Object.assign(c.gameplay.player,{playerKnown:known,battleOwner:owner,templateOwner});
    for(let owner=0;owner<9;owner++)if(c.sp.get(owner)!==input.sp[owner])c.sp.set(owner,input.sp[owner]); // 실제 분산 저장소에 명시한 시작 DWORD만 공급한다. 이후 저장 writer의 난수 입력은 아래 CPP 기록으로 고정한다.
    c.random.crt.setState(input.random[0]);c.random.game.setState(input.random[1]);c.random.gameMode=input.random[2];c.random.fortCoreSeed=input.random[3];


    const local=c.local,patch=o.priestState.regen.patch,fortName=bytes(input.fort);patch.writeSample(input.sample[0]);c.gameplay.patchDiagnostic().value=input.sample[1];patch.remaining=input.sample[2];c.sp.trackingOwner.value=input.sample[4];
    local.restoreOwner().value=input.restore[0];local.restoreSubscriber().value=input.restore[1];copy(local.previousHandle(),input.previous);local.loginEnd().value=double(input.loginBits);local.sourceType().value=input.tail[1];local.gameTicks().value=input.tail[2];c.gameplay.gameAux().savedGeyserCount=input.tail[0];o.globals.mySubscriber=input.subscriber;o.state.gunState.checking=Boolean(input.checking);
    let writes=0,fortCalls=0;const file=[],wall=double(input.wallBits),failWrite=({12:1,13:3,14:17,15:65,18:17})[id]??0,closeFailure=id===17||id===18,assertFailure=id===19||id===20; // CPP에 공급한 외부 장치 실패 위치이며 기대 결과를 만들지 않는다.
    const put=(owner,at,value)=>new DataView(o.players.buffer,o.players.byteOffset+owner*180+at,4).setUint32(0,value,true); // 현재 실제 레코드의 지정DWORD만 바꾼다.
    const hooks={currentFort:()=>{events.push('fort');fortCalls++;if(id===30)throw new Error('hook:fort');if(id===21&&fortCalls===2){fortName.fill(0xa5);fortName.set(Buffer.from('Second\0'));}return fortName;},
        open:(mode,create)=>{events.push('open:'+mode+':'+create);if(id===16)throw new Error('hook:open');},
        write:(data,offset)=>{writes++;events.push('write:'+writes+':'+offset+':'+hex(data));if(writes===failWrite)throw new Error('hook:write');file.push(...data);if(id===22&&writes===2){o.playerState.battleOwner=3;o.globals.mySubscriber=0x33334444;o.handle.fill(0x66);o.handle.set(Buffer.from('Changed\0'));}if(id===23&&writes===10){put(1,0x50,8);o.state.gunState.checking=true;}if(id===23&&writes===62){local.sourceType().value=77;local.gameTicks().value=88;local.loginEnd().value=0;}},
        close:()=>{events.push('close');if(closeFailure)throw new Error('hook:close');},wallSeconds:()=>{events.push('wall');if(id===29)throw new Error('hook:wall');return wall;},assertion:(expression,line)=>{events.push('assert:'+expression+':'+line);if(assertFailure)throw new Error('hook:assert');},
        observationBegin:()=>{events.push('observe:begin');if(id===24)throw new Error('hook:observeBegin');if(id===25)o.globals.missionPost=true;},observationEnd:(returned)=>{events.push('observe:end:'+Number(returned));if(id===24)throw new Error('hook:observeEnd');}};
    if(id===27)hooks.write=undefined;if(id===28)hooks.close=undefined;
    const snapshot=()=>({...baseSnapshot(c),restore:[local.restoreOwner().value,local.restoreSubscriber().value],previous:hex(local.previousHandle()),fort:hex(fortName),sample:[patch.readSample(),c.gameplay.patchDiagnostic().value,patch.remaining,c.sp.offset,c.sp.trackingOffset],checking:Number(o.state.gunState.checking),loginBits:doubleBits(local.loginEnd().value),wallBits:input.wallBits,tail:[c.gameplay.gameAux().savedGeyserCount,local.sourceType().value,local.gameTicks().value],subscriber:o.globals.mySubscriber,writes,fortCalls,file:hex(Uint8Array.from(file))}); // 전체 공유 물리·파일과 미작성 이전 이름 꼬리도 보존한다.
    return{...s,hooks,snapshot,events,run:()=>writeGeneralBattleReconnect(o,hooks)};
}

// CPP가 기록한 동일 입력을 먼저 대조한 뒤 실제 writer의 전체 결과/요청을 비교한다.
export function replayGeneralReconnectWrite(row){
    const s=generalReconnectWriteScene(row.input,row.id);try{const input=s.snapshot();if(JSON.stringify(input)!==JSON.stringify(row.input))throw new Error('CPP 재접속 writer 입력 불일치');let error='none';try{s.run();}catch(failure){error=failure.message.startsWith('hook:')?failure.message:failure instanceof RangeError?'range':failure instanceof TypeError?'argument':'logic';}return{input,result:s.snapshot(),error,events:s.events};}finally{s.dispose();}
}
