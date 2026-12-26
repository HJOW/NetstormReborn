// CPP가 실행한 명시 입력을 같은 실제 Session/Template/Player와 LocalFort에 공급한다.
import fs from 'node:fs';
import {GameFiles} from '../../webpj/www/assets/game-files.js';
import {TaffArchive} from '../../webpj/www/assets/taff.js';
import {generalBattleBeginInput,generalBattleIslandScene} from './general-battle-island-scene.mjs';
import {loadGeneralBattleLocalFort} from '../src/network/general-battle-local-fort.js';
import {loadGeneralBattleSurroundedCentral} from '../src/network/general-battle-surrounded-central.js';
import {samePointer} from '../../webpj/www/core/raw-player-core-data.js';

// CPP와 같은 보호 원본 아카이브를 실제 VFS에 등록한다. checkpoint 전용 거부 장치는 사용하지 않는다.
const files=new GameFiles({archives:[new TaffArchive(fs.readFileSync(new URL('../../assets/game-data/netstorm.tarc',import.meta.url)))]});
// 보호 원본은 읽기만 하며 각 호출이 사용할 데이터는 별도 byte 입력으로 복사한다.
const original=fs.readFileSync(new URL('../../assets/original-maps/d/TEST01.fort',import.meta.url));
// 실제 BYTE/Word 배열을 전체 little-endian hex로 읽는다.
const hex=(view)=>Buffer.from(new Uint8Array(view.buffer,view.byteOffset,view.byteLength)).toString('hex'),words=(value)=>hex(ArrayBuffer.isView(value)?value:Uint32Array.from(value)),nameHex=(value)=>Buffer.from(value,'latin1').toString('hex');
// 정렬 가정 없이 같은 실제 헤더/Player의 DWORD만 읽는다.
const number=(bytes,at)=>new DataView(bytes.buffer,bytes.byteOffset,bytes.byteLength).getUint32(at,true);
// C++와 같은 물리 alias를 값으로 기록하며 호스트 주소를 만들지 않는다.
function alias(o){const current=o.coreDataGlobals.current,players=o.players;if(samePointer(current,o.coreDataGlobals.cached()))return'cache';return current.buffer===players.buffer&&current.byteOffset>=players.byteOffset&&current.byteOffset-players.byteOffset<players.byteLength?'player:'+(current.byteOffset-players.byteOffset):'foreign';}
// 이미 할당한 SID·Deck과 선택된 Template만 읽는다. 관측 때문에 새 Player/Deck을 만들지 않는다.
function baseSnapshot(s){
    const o=s.owner,c=s.context,pool=o.core.pool,book=o.core.bookkeeping,storage=o.templateStorage,slots=[],templates=[];
    for(let id=0;id<pool.capacity;id++){const bytes=pool.slot(id);if(id<5||!(bytes[11]&1))slots.push([id,hex(bytes)]);} // 예약/비free 슬롯의50BYTE를 모두 보존한다.
    for(let slot=0;slot<9;slot++){const token=number(o.headers,slot*20);if(!token)continue;const current=storage.currentSection(slot);let stream=null;if(current)storage.accessSection(storage.currentWriteStream(slot),(fields,memory)=>{const data=number(fields,0);stream={fields:hex(fields),bytes:data?hex(memory.buffer(data)):''};});templates.push({slot,manager:hex(storage.managerBytes(token)),name:nameHex(storage.name(slot)),current,order:storage.sectionOrder(slot),stream});} // 관측은 다른 섹션을 선택하지 않는다.
    const conversion=o.fortTypeConversion.current().value;
    return{...s.snapshot(),coreActive:o.coreDataGlobals.active,coreAlias:alias(o),headers:hex(o.headers),badges:hex(o.services.fortBadges.records()),fortSeed:c.random.fortCoreSeed,fullDeck:o.fullDeck,depth:o.objectState.loadingDepth,patch:c.gameplay.patchDiagnostic().value,loaded:o.loaded,pool:[pool.capacity,pool.freeCount,pool.predictableCursor,pool.firstFree(false),pool.firstFree(true),pool.tail(false),pool.tail(true)],slots,counts:[words(book.localCounts()),words(book.localSecondaryCounts()),words(book.globalCounts())],book:[book.totalCost,book.productionDirty,book.depth],factories:book.ownerFactories.map((list)=>({count:list.readCount(),capacity:list.capacity(),bytes:words(list.storage())})),decks:Array.from({length:9},(_,owner)=>{const token=number(o.players,owner*180+0x68);return{token,bytes:token?hex(o.productionDeck.bytes(token)):''};}),globalLists:[book.currentProviders(),book.currentFactories()].map((list)=>({count:list.readCount(),capacity:list.capacity(),bytes:words(list.storage())})),bookFlags:[Boolean(book.suppressed),Boolean(book.graphsEnabled),Boolean(book.pendingPlacement),book.localOwner,book.invalidGraph],mode:[o.globals.editor,Boolean(o.globals.missionPost),Boolean(o.core.ownerMode.fort),Boolean(o.core.ownerMode.battle),Boolean(o.core.ownerMode.challenge),Boolean(o.playerState.fortMode)],conversion:{token:conversion,bytes:conversion?hex(o.fortTypeConversion.bytes(conversion)):''},templates,serialization:[storage.serializationVersion,storage.loadingDepth,storage.ownedImages()],sp:Array.from({length:9},(_,owner)=>o.sp.get(owner))};
}

// Graph255행의 세 WORD를 실제 little-endian6BYTE로 기록한다. 누락을0으로 보충하지 않는다.
function graphBytes(records){const result=new Uint8Array(records.length*6),view=new DataView(result.buffer);records.forEach((record,index)=>{for(const[field,offset]of[['surfaces',0],['inUse',2],['reserved',4]]){const value=record[field];if(!Number.isInteger(value)||value< -32768||value>65535)throw new Error('Graph 실제16비트 기록 누락');view.setUint16(index*6+offset,value&65535,true);}});return result;}
// Chunk256행을 원문12BYTE 필드 순서로 전부 기록한다. 지도 밖 항목도 보존한다.
function chunkBytes(chunks){const result=new Uint8Array(256*12),view=new DataView(result.buffer);chunks.entries.forEach((entry,index)=>{const side=typeof entry.side==='string'?(entry.side?entry.side.charCodeAt(0):0):entry.side;if(entry.record.length!==6||!Number.isInteger(entry.ordinal)||!Number.isInteger(side)||side<0||side>255)throw new Error('Chunk 실제12BYTE 입력 범위');result[index*12]=entry.island;result[index*12+1]=side;result.set(entry.record,index*12+2);view.setInt32(index*12+8,entry.ordinal,true);});return result;}
// 같은 원문 Pool 전체/공간·섬·Graph와 실제 부모 존재를 기록한다. 비활성 물리도 생략하지 않는다.
function snapshot(s){const o=s.owner,c=o.core;return{...baseSnapshot(s),wholePool:hex(c.pool.bytes()),spots:hex(c.spots),hashes:Array.from({length:4},(_,level)=>hex(c.hash.entries(level))),islandBytes:hex(o.islands.bytes),chunks:[o.chunks.mode,o.chunks.xLength,o.chunks.yLength,hex(chunkBytes(o.chunks))],graphRecords:hex(graphBytes(c.graph.records())),graphStack:hex(c.graph.floodStack()),redraw:[o.worldRedraw.value,o.revision],parents:[Boolean(o.runtime),Boolean(o.construction),Boolean(o.normal)],central:[hex(o.gameplayGlobals.gameAux().centralPosition()),o.gameplayGlobals.gameAux().terrainEnabled,o.gameplayGlobals.gameAux().archipelago,o.finishState.invalidRegion,Boolean(o.finish)]};}
// 실제 파일/Player 준비 뒤 CPP와 같은 섬 부모만 실행하며 완료 flag를 만들지 않는다.
export function replayGeneralBattleSurroundedCentral(id){
    if(!Number.isInteger(id)||id<0||id>=16)throw new RangeError('전투 섬 실제 사례 번호');
    const events=[],s=generalBattleIslandScene(generalBattleBeginInput(0),{sound:{wallSeconds:()=>0,playOnceAt:(x,y,sound,first,second)=>{events.push('sound:'+x+':'+y+':'+sound+':'+first+':'+second);return sound;},playLoopAt:()=>{throw new Error('미선택 반복 소리');},play:()=>{throw new Error('미선택 소리 재생');},stop:()=>{throw new Error('미선택 소리 정지');},isPlaying:()=>{throw new Error('미선택 소리 상태');}},ownership:{refreshProduction:()=>events.push('production'),themeMode:()=>0},construction:{refresh:()=>events.push('construction')},player:{log:(level)=>events.push('log:'+level)},assets:{postPop:{playImpactSound:(sound)=>events.push('impact:'+sound)},queueCommand:(command,first,second)=>events.push('queue:'+command+':'+first+':'+second)}}),o=s.owner,c=s.context,parents={runtime:o.runtime,construction:o.construction,normal:o.normal,finish:o.finish};
    try{
        o.assets.files=files;c.client.resetGameClock();c.coreData.cached().set([5,0,20,0,2,9,8,7,6,5]);const event=(kind,detail='')=>events.push(kind+detail); // 실제 선택 효과만 관측한다.
        o.services.ai.assertion=(expression)=>{event('assert:',expression);};
        c.storage.bindDisplayDiagnostics({value:null},(expression)=>event('display:',expression));o.services.player.log=(level)=>event('log',':'+level);
        o.services.production.allocationBytes=(bytes)=>{event('production',':'+bytes.length);bytes.fill(0);};let rank=0;o.services.fortTechnologyUi=()=>event('rank',String(++rank));
        const reload=(slot)=>{event('file',':'+nameHex('TEST01.fort'));o.templateStorage.loadFile(slot,{},'TEST01.fort',{read:()=>{event('read');return new Uint8Array(original);},readOnly:()=>{event('readOnly');return true;},sameName:(a,b)=>a.toLowerCase()===b.toLowerCase(),wrongName:()=>event('wrong'),typeCount:()=>o.core.types.length,rejectFile:()=>{event('reject');throw new Error('hook:reject');},currentSlot:()=>o.playerState.templateOwner,refreshTitle:()=>event('title')});};
        for(let owner=0;owner<9;owner++)o.sp.set(owner,0x45800000+owner); // 분산 SP의 명시 입력 뒤 같은 두 RNG를 복원한다.
        c.random.crt.setState(0x10203040);c.random.game.setState(0x11223344);c.random.fortCoreSeed=0x89abcdef;
        for(let owner=0;owner<9;owner++)o.core.bookkeeping.ownerFactories[owner].storage().fill(0xa5a50000+owner); // 미정 비활성 꼬리에도 같은 실제 입력을 쓴다.
        loadGeneralBattleLocalFort(o,1,reload);o.connectGameplayPlacement(); // 동일한 실제 파일/Player 준비이며 월드 생성은 하지 않는다.
        o.battleOptions[5]=2;const aux=o.gameplayGlobals.gameAux(); // 고정 SURROUNDED 자산과 CPP와 같은 현재 모드/부모 입력이다.
        o.state.assetState.writeBoss([1,2,14].includes(id));o.core.processState.server=[2,15].includes(id);
        if(id===4)o.normal=null;if(id===5)o.runtime=null;if(id===6)o.piece=9999;
        o.services.missionFortLoad={readOnly:()=>{event('specialReadOnly');if(id===7)throw new Error('hook:readOnly');if(id===10)o.playerState.templateOwner=0;return id!==8;},rejectFile:()=>{event('reject');throw new Error('hook:reject');}};
        if(id===9)delete o.services.missionFortLoad.readOnly;if(id===11)o.noRegion=5;if(id===12)o.objectState.loadingDepth=2;
        if(id===13){aux.archipelago=0xffffffff;aux.archipelagoPercent=100;}if(id===14)aux.terrainEnabled=0;
        events.length=0;const input=snapshot(s);let error='none';try{loadGeneralBattleSurroundedCentral(o,(selected)=>s.front.fortFileHooks(selected));if(id===3)loadGeneralBattleSurroundedCentral(o,(selected)=>s.front.fortFileHooks(selected));}catch(failure){error=failure.message.startsWith('hook:')?failure.message:failure instanceof RangeError?'range':failure instanceof TypeError?'argument':'logic';}
        return{id,input,result:snapshot(s),error,events};
    }finally{Object.assign(o,parents);s.dispose();}
}
