// CPP가 실행한 명시 입력을 같은 실제 Session/Template/Player와 LocalFort에 공급한다.
import fs from 'node:fs';
import {generalBattleBeginInput,generalBattleCompletionScene} from './general-battle-completion-scene.mjs';
import {loadGeneralBattleLocalFort} from '../src/network/general-battle-local-fort.js';
import {samePointer} from '../../webpj/www/core/raw-player-core-data.js';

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

// 완료 본문의 모든35섹션·스펠/현재 시각과 실제 공개 전역을 함께 보존한다.
function snapshot(s){const o=s.owner,aux=o.gameplayGlobals.gameAux(),fullTemplates=[];for(let slot=1;slot<=2;slot++)if(number(o.headers,slot*20))fullTemplates.push({slot,sections:o.templateStorage.template(slot).sections.map(hex)});return{...baseSnapshot(s),spells:[aux.savedGeyserCount,aux.spellDeadline,o.core.processState.now],fullTemplates};}
// 같은 실제 Session/Front의 완료 호출을 구성한다. time은 C++ 현재 double과 대응하는 명시 외부 시계 입력이다.
export function generalCompletionCase(id){
    if(!Number.isInteger(id)||id<0||id>=24)throw new RangeError('일반 완료 실제 사례 번호');
    const events=[],time={value:20.5};let s,statusCalls=0;
    const effects={status:(kind,owner,parameter)=>{statusCalls++;events.push('status:'+kind+':'+owner+':'+parameter);if(id===7||(id===19&&statusCalls===1))throw new Error('hook:status');if(id===15){s.owner.core.processState.server=true;s.owner.playerState.templateOwner=2;s.owner.playerState.battleOwner=3;}},queueAlliance:(value)=>{events.push('alliance:'+value);if(id===11)throw new Error('hook:alliance');}};
    s=generalBattleCompletionScene(generalBattleBeginInput(0),{},effects);const o=s.owner,c=s.context;
    try{
        c.client.resetGameClock();c.coreData.cached().set([5,0,20,0,2,9,8,7,6,5]);o.services.fortTechnologyUi=()=>{};o.services.ai.assertion=(expression)=>events.push('assert:'+expression);o.services.production.allocationBytes=(bytes)=>bytes.fill(0);
        c.storage.bindDisplayDiagnostics({value:null},(expression)=>events.push('display:'+expression));
        const reload=(slot)=>o.templateStorage.loadFile(slot,{},'TEST01.fort',{read:()=>new Uint8Array(original),readOnly:()=>true,sameName:(a,b)=>a.toLowerCase()===b.toLowerCase(),wrongName:()=>{},typeCount:()=>o.core.types.length,rejectFile:()=>{throw new Error('hook:reject');},currentSlot:()=>o.playerState.templateOwner,refreshTitle:()=>{}});
        for(let owner=0;owner<9;owner++)o.sp.set(owner,0x45800000+owner);c.random.crt.setState(0x10203040);c.random.game.setState(0x11223344);c.random.fortCoreSeed=0x89abcdef;
        for(let owner=0;owner<9;owner++)o.core.bookkeeping.ownerFactories[owner].storage().fill(0xa5a50000+owner); // 실제 비활성 장부 입력도 CPP와 같다.
        o.core.processState.server=false;o.state.assetState.writeBoss(false);loadGeneralBattleLocalFort(o,1,reload);s.front.transport.serve(6799); // 실제 내부 listener만 열며 접속/성공 flag/수신은 만들지 않는다.
        const put=(owner,at,value)=>new DataView(o.players.buffer,o.players.byteOffset+owner*180+at,4).setUint32(0,value,true);
        for(let owner=1;owner<9;owner++){put(owner,0x2c,100+owner);put(owner,0x50,owner<=3?1:0);put(owner,0x60,owner===4||owner===6?0:1);put(owner,0x54,0);o.battleOptions[0x46+owner]=owner<=3?1:2;o.battleOptions[0x3e+owner]=0;} // 현재 참가/예측·팀의 명시 입력만 공급한다.
        o.core.processState.server=[1,2,10,11,16,18,23].includes(id);o.state.assetState.writeBoss(o.core.processState.server);o.battleOptions[8]=Number([2,3,12,17,22,23].includes(id));const aux=c.gameplay.gameAux();aux.savedGeyserCount=0xabcdef01;aux.spellDeadline=9.25;o.core.processState.bindNow(()=>time.value);
        const core=c.coreData.current;core[0]=10;core[1]=0;if(id===4){core[0]=0xbc;core[1]=0x7f;}if(id===5)core[0]=core[1]=255;if(id===6)o.templateStorage.clear(1);if(id===21)o.playerState.templateOwner=9;if(id===22)o.core.ownerMode.battle=false;if(id===23)o.battleOptions[0x3e+2]=1;
        o.services.ai.assertion=(expression)=>{events.push('assert:'+expression);if(id===14)throw new Error('hook:assert');if(id===13){c.coreData.current=c.coreData.cached();o.core.ownerMode.challenge=false;}};
        if(id===13||id===14){o.core.ownerMode.challenge=true;c.coreData.cached()[0]=0x40;c.coreData.cached()[1]=0x9c;}
        const write=o.writeCurrentFortCore;o.writeCurrentFortCore=(slot)=>{events.push('write:'+slot);if(id===8)throw new Error('hook:write-before');write(slot);if(id===9)throw new Error('hook:write-after');};
        o.services.player.log=(kind,text)=>{events.push('log:'+kind+':'+Buffer.from(text).toString('hex'));if(id===12)throw new Error('hook:log');if(id===17){time.value=500.25;o.core.ownerMode.battle=false;}};
        const trace=(target,bytes)=>{events.push('packet:'+target+':'+hex(bytes));if(id===10)throw new Error('hook:packet');if(id===16&&target===1)o.players[3*180+0x50]=0;if(id===18)for(let owner=1;owner<9;owner++)put(owner,0x60,1);}; // 실제 송신 앞의 요청과 뒤의 현재 접속/예측 재조회를 관측한다.
        const transport=s.front.transport,send=transport.send,mutable=transport.sendMutable;transport.send=(target,bytes)=>{trace(target,bytes);return send(target,bytes);};transport.sendMutable=(target,bytes)=>{trace(target,bytes);return mutable(target,bytes);};
        const rows=[];
        for(let pass=0;pass<([19,20].includes(id)?2:1);pass++){events.length=0;const input=snapshot(s);let error='none';try{s.front.timer.hooks.initializeGeneral();}catch(failure){error=failure.message.startsWith('hook:')?failure.message:failure instanceof RangeError?'range':failure instanceof TypeError?'argument':'logic';}rows.push({id,pass,input,result:snapshot(s),error,events:events.slice()});} // 반복/재시도도 같은 실제 owner의 앞선 부분 효과에서 계속한다.
        return rows;
    }finally{s.dispose();}
}
