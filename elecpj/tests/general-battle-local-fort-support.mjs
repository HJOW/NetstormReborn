// CPP가 실행한 명시 입력을 같은 실제 Session/Template/Player와 LocalFort에 공급한다.
import fs from 'node:fs';
import {generalBattleBeginInput,generalBattleBeginScene} from './general-battle-login-begin-support.mjs';
import {loadGeneralBattleLocalFort} from '../src/network/general-battle-local-fort.js';
import {samePointer} from '../../webpj/www/core/raw-player-core-data.js';

// 보호 원본은 읽기만 하며 각 호출이 사용할 데이터는 별도 byte 입력으로 복사한다.
const original=fs.readFileSync(new URL('../../assets/original-maps/d/TEST01.fort',import.meta.url));
// 실제 BYTE/Word 배열을 전체 little-endian hex로 읽는다.
const hex=(view)=>Buffer.from(new Uint8Array(view.buffer,view.byteOffset,view.byteLength)).toString('hex'),words=(value)=>hex(ArrayBuffer.isView(value)?value:Uint32Array.from(value)),narrow=(value)=>String.fromCharCode(...Buffer.from(value,'hex')),nameHex=(value)=>Buffer.from(value,'latin1').toString('hex');
// 정렬 가정 없이 같은 실제 헤더/Player의 DWORD만 읽는다.
const number=(bytes,at)=>new DataView(bytes.buffer,bytes.byteOffset,bytes.byteLength).getUint32(at,true);
// C++와 같은 물리 alias를 값으로 기록하며 호스트 주소를 만들지 않는다.
function alias(o){const current=o.coreDataGlobals.current,players=o.players;if(samePointer(current,o.coreDataGlobals.cached()))return'cache';return current.buffer===players.buffer&&current.byteOffset>=players.byteOffset&&current.byteOffset-players.byteOffset<players.byteLength?'player:'+(current.byteOffset-players.byteOffset):'foreign';}
// 이미 할당한 SID·Deck과 선택된 Template만 읽는다. 관측 때문에 새 Player/Deck을 만들지 않는다.
function snapshot(s){
    const o=s.owner,c=s.context,pool=o.core.pool,book=o.core.bookkeeping,storage=o.templateStorage,slots=[],templates=[];
    for(let id=0;id<pool.capacity;id++){const bytes=pool.slot(id);if(id<5||!(bytes[11]&1))slots.push([id,hex(bytes)]);} // 예약/비free 슬롯의50BYTE를 모두 보존한다.
    for(let slot=0;slot<9;slot++){const token=number(o.headers,slot*20);if(!token)continue;const current=storage.currentSection(slot);let stream=null;if(current)storage.accessSection(storage.currentWriteStream(slot),(fields,memory)=>{const data=number(fields,0);stream={fields:hex(fields),bytes:data?hex(memory.buffer(data)):''};});templates.push({slot,manager:hex(storage.managerBytes(token)),name:nameHex(storage.name(slot)),current,order:storage.sectionOrder(slot),stream});} // 관측은 다른 섹션을 선택하지 않는다.
    const conversion=o.fortTypeConversion.current().value;
    return{...s.snapshot(),coreActive:o.coreDataGlobals.active,coreAlias:alias(o),headers:hex(o.headers),badges:hex(o.services.fortBadges.records()),fortSeed:c.random.fortCoreSeed,fullDeck:o.fullDeck,depth:o.objectState.loadingDepth,patch:c.gameplay.patchDiagnostic().value,loaded:o.loaded,pool:[pool.capacity,pool.freeCount,pool.predictableCursor,pool.firstFree(false),pool.firstFree(true),pool.tail(false),pool.tail(true)],slots,counts:[words(book.localCounts()),words(book.localSecondaryCounts()),words(book.globalCounts())],book:[book.totalCost,book.productionDirty,book.depth],factories:book.ownerFactories.map((list)=>({count:list.readCount(),capacity:list.capacity(),bytes:words(list.storage())})),decks:Array.from({length:9},(_,owner)=>{const token=number(o.players,owner*180+0x68);return{token,bytes:token?hex(o.productionDeck.bytes(token)):''};}),globalLists:[book.providers,book.factories].map((list)=>({count:list.readCount(),capacity:list.capacity(),bytes:words(list.storage())})),bookFlags:[Boolean(book.suppressed),Boolean(book.graphsEnabled),Boolean(book.pendingPlacement),book.localOwner,book.invalidGraph],mode:[o.globals.editor,Boolean(o.globals.missionPost),Boolean(o.core.ownerMode.fort),Boolean(o.core.ownerMode.battle),Boolean(o.core.ownerMode.challenge),Boolean(o.playerState.fortMode)],conversion:{token:conversion,bytes:conversion?hex(o.fortTypeConversion.bytes(conversion)):''},templates,serialization:[storage.serializationVersion,storage.loadingDepth,storage.ownedImages()],sp:Array.from({length:9},(_,owner)=>o.sp.get(owner))};
}

// 독립 실제 owner에서 같은 CPP 입력/처리/부분 실패만 기록하며 기대 결과를 합성하지 않는다.
export function replayGeneralBattleLocalFort(config){
    const s=generalBattleBeginScene(generalBattleBeginInput(0)),o=s.owner,c=s.context,events=[];let selections=0,rank=0;
    try{
        c.client.resetGameClock();o.fullDeck=config.full;o.playerState.playerKnown=config.known;o.globals.editor=config.mode===1?1:0;o.globals.missionPost=config.mode===2;
        c.coreData.cached().set(config.cacheHigh?[144,1,244,1,9,9,8,7,6,5]:[5,0,20,0,2,9,8,7,6,5]);if(config.cacheCurrent)c.coreData.current=c.coreData.cached();
        const event=(kind,detail='')=>{events.push(kind+detail);if(config.failure===kind||config.failure===kind+detail)throw new Error('hook:'+config.failure);}; // 선택된 외부 실패는 원문 앞선 쓰기를 유지한다.
        o.services.production.allocationBytes=(bytes)=>{event('production',':'+bytes.length);bytes.fill(0);};o.services.fortTechnologyUi=()=>event('rank',String(++rank));
        const reload=(slot)=>{
            if(!Number.isInteger(slot)||slot<0||slot>=9)throw new RangeError('현재 Fort의 실제9슬롯 범위');
            const name=config.change===3&&selections?'SECOND.fort':narrow(config.name);selections++;event('file',':'+nameHex(name));
            o.templateStorage.loadFile(slot,{},name,{read:()=>{event('read');if(config.empty)return new Uint8Array(0);const data=new Uint8Array(original);if(config.corrupt&&data.length)data[0]^=1;return data;},readOnly:()=>{event('readOnly');return config.readOnly!==0;},sameName:(a,b)=>a.toLowerCase()===b.toLowerCase(),wrongName:()=>event('wrong'),typeCount:()=>o.core.types.length,rejectFile:()=>{event('reject');throw new Error('hook:reject');},currentSlot:()=>o.playerState.templateOwner,refreshTitle:()=>{
                event('title');if(config.core){const bytes=[12,0,34,0,7,1,2,3,4,5];if(config.core>=2)bytes.push(0x34,0x12);if(config.core===3)bytes.push(1);o.templateStorage.writeSection(o.templateStorage.createSection(slot,'CoreData'),Uint8Array.from(bytes));}if(config.change===1)o.playerState.battleOwner=2;if(config.change===2)o.playerState.templateOwner=2;
            }});
        };
        for(let owner=0;owner<9;owner++)o.sp.set(owner,0x45800000+owner); // 실제 분산 저장소에 알려진 입력 DWORD를 공급한 뒤 같은 난수 입력을 복원한다.
        c.random.crt.setState(0x10203040);c.random.game.setState(0x11223344);c.random.fortCoreSeed=0x89abcdef;events.length=0;
        for(let owner=0;owner<9;owner++)o.core.bookkeeping.ownerFactories[owner].storage().fill(0xa5a50000+owner); // 실제 비활성 꼬리에 명시 입력을 공급하며 포인터/count/용량은 보존한다.
        const input=snapshot(s);let error='none';try{for(let call=0;call<config.calls;call++)loadGeneralBattleLocalFort(o,config.slot,reload);}catch(failure){error=failure.message.startsWith('hook:')?failure.message:failure instanceof RangeError?'range':failure instanceof TypeError?'argument':'logic';} // 같은 실제 API만 반복하며 새 성공 표식을 만들지 않는다.
        return{input,result:snapshot(s),error,events};
    }finally{s.dispose();}
}
