// CPP가 실행한 명시 입력을 같은 실제 Session/Template/Player와 LocalFort에 공급한다.
import fs from 'node:fs';
import {generalBattleBeginInput,generalBattleBeginScene} from './general-battle-login-begin-support.mjs';
import {openGeneralBattleRemoteFort,readGeneralBattleRemoteFort} from '../src/network/general-battle-remote-fort.js';
import os from 'node:os';
import path from 'node:path';
import {fileURLToPath} from 'node:url';
import {createRequire} from 'node:module';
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
function worldSnapshot(s){
    const o=s.owner,c=s.context,pool=o.core.pool,book=o.core.bookkeeping,storage=o.templateStorage,slots=[],templates=[];
    for(let id=0;id<pool.capacity;id++){const bytes=pool.slot(id);if(id<5||!(bytes[11]&1))slots.push([id,hex(bytes)]);} // 예약/비free 슬롯의50BYTE를 모두 보존한다.
    for(let slot=0;slot<9;slot++){const token=number(o.headers,slot*20);if(!token)continue;const current=storage.currentSection(slot);let stream=null;if(current)storage.accessSection(storage.currentWriteStream(slot),(fields,memory)=>{const data=number(fields,0);stream={fields:hex(fields),bytes:data?hex(memory.buffer(data)):''};});templates.push({slot,manager:hex(storage.managerBytes(token)),name:nameHex(storage.name(slot)),current,order:storage.sectionOrder(slot),stream});} // 관측은 다른 섹션을 선택하지 않는다.
    const conversion=o.fortTypeConversion.current().value;
    return{...s.snapshot(),coreActive:o.coreDataGlobals.active,coreAlias:alias(o),headers:hex(o.headers),badges:hex(o.services.fortBadges.records()),fortSeed:c.random.fortCoreSeed,fullDeck:o.fullDeck,depth:o.objectState.loadingDepth,patch:c.gameplay.patchDiagnostic().value,loaded:o.loaded,pool:[pool.capacity,pool.freeCount,pool.predictableCursor,pool.firstFree(false),pool.firstFree(true),pool.tail(false),pool.tail(true)],slots,counts:[words(book.localCounts()),words(book.localSecondaryCounts()),words(book.globalCounts())],book:[book.totalCost,book.productionDirty,book.depth],factories:book.ownerFactories.map((list)=>({count:list.readCount(),capacity:list.capacity(),bytes:words(list.storage())})),decks:Array.from({length:9},(_,owner)=>{const token=number(o.players,owner*180+0x68);return{token,bytes:token?hex(o.productionDeck.bytes(token)):''};}),globalLists:[book.providers,book.factories].map((list)=>({count:list.readCount(),capacity:list.capacity(),bytes:words(list.storage())})),bookFlags:[Boolean(book.suppressed),Boolean(book.graphsEnabled),Boolean(book.pendingPlacement),book.localOwner,book.invalidGraph],mode:[o.globals.editor,Boolean(o.globals.missionPost),Boolean(o.core.ownerMode.fort),Boolean(o.core.ownerMode.battle),Boolean(o.core.ownerMode.challenge),Boolean(o.playerState.fortMode)],conversion:{token:conversion,bytes:conversion?hex(o.fortTypeConversion.bytes(conversion)):''},templates,serialization:[storage.serializationVersion,storage.loadingDepth,storage.ownedImages()],sp:Array.from({length:9},(_,owner)=>o.sp.get(owner))};
}

// 두 manager 이하를 발급하는 같은 명시 입력의1~4번을 조회해 헤더에서 사라진 할당/반납도 기록한다.
function snapshot(s){
    const result=worldSnapshot(s),managerSlots=[],allSections=[],storage=s.owner.templateStorage; // 같은 실제 저장소만 빌린다.
    for(let token=1;token<=4;token++){try{managerSlots.push(hex(storage.managerBytes(token)));}catch{managerSlots.push(null);}} // 반납/미발급과 살아 있는 manager를 구별한다.
    for(let slot=0;slot<9;slot++){if(!number(storage.headers(),slot*20))continue;const current=storage.currentSection(slot),sections=[];
        for(const name of storage.sectionOrder(slot)){const stream=storage.findSection(slot,name);storage.accessSection(stream,(fields,memory)=>{const pointer=number(fields,0);sections.push({name,node:stream.section,generation:stream.generation,fields:hex(fields),bytes:pointer?hex(memory.buffer(pointer)):''});});} // 비활성 용량도 생략하지 않는다.
        storage.findSection(slot,current||'__관측_누락__');allSections.push({slot,sections});
    }return{...result,managerSlots,allSections};
}
// 실제 main 파일 장치는 콘솔 재생에서만 직접 구성한다. renderer 모듈은 Node를 가져오지 않는다.
const require=createRequire(import.meta.url),{EditorFiles}=require('../main/editor-files.js');
// 재귀 정리는 자기 임시 루트의 절대 부모/접두를 확인한 뒤에만 실행한다.
function removeReplayRoot(root,parent){if(path.dirname(root)!==parent||!path.basename(root).startsWith('netstorm-remote-oracle-'))throw new Error('자기 임시 관측 루트 경계 불일치');fs.rmSync(root,{recursive:true});}
// 각 사례의 독립 실제 파일 namespace와 전체 Session/장기 물리를 함께 소유한다.
export function replayGeneralBattleRemoteFort(id){
    const s=generalBattleBeginScene(generalBattleBeginInput(0)),o=s.owner,c=s.context,events=[],parent=path.resolve(os.tmpdir()),root=fs.mkdtempSync(path.join(parent,'netstorm-remote-oracle-')),files=new EditorFiles(root,{protectedRoots:[fileURLToPath(new URL('../../originals',import.meta.url))]}),name=id===9?'../escape.fort':'d/한글 Remote.fort',tracked='d/한글 Remote.fort';
    try{
        c.client.resetGameClock();c.coreData.cached().set([5,0,20,0,2,9,8,7,6,5]);o.services.remoteFortFiles=files;
        o.services.remoteFortPath=(slot,local)=>{events.push('path:'+slot+':'+local);if(id===12)throw new Error('hook:path');if(id===14)o.playerState.battleOwner=2;return name;};
        o.services.ai.assertion=(expression)=>{events.push('assert:'+expression);if(id!==8&&id!==10)throw new Error('hook:assert:'+expression);};
        for(let owner=0;owner<9;owner++)o.sp.set(owner,0x45800000+owner); // 실제 분산 SP에 같은 명시 입력을 공급한 뒤 난수를 복원한다.
        c.random.crt.setState(0x10203040);c.random.game.setState(0x11223344);c.random.fortCoreSeed=0x89abcdef;
        for(let owner=0;owner<9;owner++)o.core.bookkeeping.ownerFactories[owner].storage().fill(0xa5a50000+owner); // 실제 비활성 꼬리도 같은 입력 BYTE를 사용한다.
        if(id===1)files.prepare(tracked,original);if(id===11)o.state.assetState.inBattle=false;
        const fileState=()=>{const bytes=files.tryRead(tracked);return bytes?hex(bytes):null;}; // 존재와 전체 실제 내용을 읽는다.
        const input=snapshot(s),inputFile=fileState();events.length=0;let error='none';
        try{if(id!==3)openGeneralBattleRemoteFort(o,id===15?9:2);if(id===4||id===10)openGeneralBattleRemoteFort(o,2);if(id===5||id===13)files.prepare(tracked,original);if(id===13)o.services.remoteFortFiles=null;let image=new Uint8Array(original);if([5,8,13].includes(id))image[0]^=1;if(id===6)image=new Uint8Array(0);if(id===7)image=image.slice(0,1);if(id!==2&&id!==15)readGeneralBattleRemoteFort(o,2,image);}catch(failure){error=failure.message.startsWith('hook:')?failure.message:failure instanceof RangeError?'range':failure instanceof TypeError||failure.message==='편집 파일 경로가 작업 루트 밖이거나 허용하지 않은 이름입니다.'?'argument':failure.code?'device':'logic';}
        // C++ invalid_argument와 JS 보호 namespace의 동일한 잘못된 경로 거부를 argument로 분류한다. 실제 상태/파일 BYTE와 진단 순서는 그대로 비교한다.
        return{id,input,inputFile,result:snapshot(s),resultFile:fileState(),error,events};
    }finally{s.dispose();removeReplayRoot(root,parent);}
}
