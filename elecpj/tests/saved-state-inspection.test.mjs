// CPP1527의 안내 조회 출력 분리를 실제 Native 디스크/이미지 reader와 비영 Client 통계로 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import {createRequire} from 'node:module';
import {ClientLocalStateGlobals} from '../../webpj/www/core/client-local-state-globals.js';
import {ClientCoreDataGlobals} from '../../webpj/www/core/client-core-data-globals.js';
import {ClientPlayerRecords} from '../../webpj/www/core/client-player-records.js';
import {ClientGameplayGlobals} from '../../webpj/www/core/client-gameplay-globals.js';
import {ClientFortGlobals} from '../../webpj/www/core/client-fort-globals.js';
import {RawFileName} from '../../webpj/www/core/raw-file-name.js';
import {makeClientSavedStateReader} from '../src/editor/client-saved-state-reader.js';
import {savedStateImage,putSavedDword} from './saved-state-read-support.mjs';
// 실제 메인 FILE 장치를 창 없이 사용한다.
const {SavedStateFile}=createRequire(import.meta.url)('../main/saved-state-file.js');
// 현재 뷰의 독립 BYTE 관측이다. 객체 주소/포인터를 새 값으로 바꾸지 않는다.
const bytes=(view)=>Array.from(view),dword=(view,at)=>new DataView(view.buffer,view.byteOffset,view.byteLength).getUint32(at,true);
// 자기 임시 파일과 실제 Client 출력 소유자를 구성한다. 이미 있는 비영 통계가 조회로 바뀌면 실패한다.
function scene(t,io=fs){
    const parent=path.resolve(os.tmpdir()),root=fs.mkdtempSync(path.join(parent,'netstorm-state-inspect-')),device=new SavedStateFile(root,{io}),file=path.join(root,'Saves','!state.dat');
    t.after(()=>{device.dispose();assert.equal(path.dirname(root),parent);assert.ok(path.basename(root).startsWith('netstorm-state-inspect-'));fs.rmSync(root,{recursive:true});});
    const local=new ClientLocalStateGlobals(),coreData=new ClientCoreDataGlobals(),players=new ClientPlayerRecords(),gameplay=new ClientGameplayGlobals(),fort=new ClientFortGlobals(),fileNames=new RawFileName();players.bindCoreData(coreData);players.initialize(()=>{});
    players.records().fill(0x31);for(let owner=0;owner<9;owner++){players.records().set(new TextEncoder().encode('Before'+owner+'\0'),owner*180+12);} // 각 이전 이름에 실제 NUL을 둔다.
    coreData.records().fill(0x72);coreData.cached().fill(0x83);coreData.current=players.records().subarray(180+0x6c,180+0x76);coreData.active=7;
    local.restoreOwner().value=7;local.restoreSubscriber().value=0x12345678;local.previousHandle().fill(0x45);local.sourceType().value=0xaabbccdd;local.gameTicks().value=0x22334455;gameplay.gameAux().savedGeyserCount=0x55667788;
    fort.currentBytes().fill(0);fort.currentBytes().set(new TextEncoder().encode('CurrentFort'));fort.pendingBytes().fill(0);fort.pendingBytes().set(new TextEncoder().encode('PendingFort'));
    const input={local,coreData,players,gameplay,fort,fileNames,device},reader=makeClientSavedStateReader(input);
    // 경로 고리는 I/O의 원래 효과이므로 보존 대상 게임 출력과 구별해 따로 검사한다.
    const snapshot=()=>({players:bytes(players.records()),alliances:bytes(players.alliances()),metadata:bytes(coreData.records()),cache:bytes(coreData.cached()),current:bytes(coreData.current),active:coreData.active,fort:bytes(fort.currentBytes()),pending:bytes(fort.pendingBytes()),restore:[local.restoreOwner().value,local.restoreSubscriber().value],previous:bytes(local.previousHandle()),tail:[gameplay.gameAux().savedGeyserCount,local.sourceType().value,local.gameTicks().value],state:local.blocks().map(bytes)});
    return{...input,reader,root,file,snapshot,write:(image)=>{fs.mkdirSync(path.dirname(file),{recursive:true});fs.writeFileSync(file,image);}};
}
// 파일/이미지·정상/참가자 부족/종료 표시를 교차하고 실제 Apply의 기존 부분 효과까지 이어 확인한다.
for(const source of ['disk','image'])for(const participants of [1,2])for(const ended of [0,1]){
    test(`독립 조회 ${source} 참가자${participants} 종료${ended}는 현재 Fort를 보존한다`,(t)=>{
        const s=scene(t),image=savedStateImage(0,participants,ended,0x80000000),before=s.snapshot(),current=s.coreData.current;
        if(source==='disk')s.write(image);
        const stamp=source==='disk'?s.reader.inspect():s.reader.inspectImage(image);
        assert.equal(stamp,participants>=2&&!ended?-2147483648:0);assert.deepEqual(s.snapshot(),before);assert.equal(s.coreData.current,current);assert.equal(s.fileNames.index,2);
        if(source==='disk')assert.deepEqual(Uint8Array.from(fs.readFileSync(s.file)),image);else assert.equal(fs.existsSync(path.join(s.root,'Saves')),false);
        assert.equal(source==='disk'?s.reader.read():s.reader.readImage(image),stamp);assert.equal(s.local.restoreOwner().value,1);assert.equal(s.local.restoreSubscriber().value,100);assert.equal(s.fort.pending(),'SavedBattle');assert.equal(dword(s.players.records(),180+44),100);assert.equal(dword(s.coreData.records(),16),100);assert.equal(s.coreData.current,current);assert.equal(s.fileNames.index,4);assert.equal(s.local.gameTicks().value,0x99aabbcc);
    });
}

test('독립 조회의 부재는 디렉터리를 만들지 않고 경로 고리만 한 칸 소비한다',(t)=>{
    const s=scene(t),before=s.snapshot();assert.equal(s.reader.inspect(),0);assert.deepEqual(s.snapshot(),before);assert.equal(s.fileNames.index,1);assert.equal(fs.existsSync(path.join(s.root,'Saves')),false);
});

test('독립 조회의 실제 부분 읽기 예외는 현재 통계/파일을 보존하고 fd를 한 번 반납한다',(t)=>{
    let reads=0,closes=0;const io={...fs,readSync:(...args)=>{if(++reads===13)throw new Error('조회 중 두 번째 Player read 실패');return fs.readSync(...args);},closeSync:(fd)=>{closes++;return fs.closeSync(fd);}},s=scene(t,io),image=savedStateImage(),before=s.snapshot();s.write(image);
    assert.throws(()=>s.reader.inspect(),/두 번째 Player/u);assert.deepEqual(s.snapshot(),before);assert.deepEqual(Uint8Array.from(fs.readFileSync(s.file)),image);assert.equal(closes,1);s.device.dispose();assert.equal(closes,1);
});

test('독립 조회도 손상 이미지의 구조 검사를 생략하지 않고 경로 효과 전에 거절한다',(t)=>{
    const s=scene(t),before=s.snapshot(),bad=savedStateImage();putSavedDword(bad,272,2);
    for(const image of [bad,new Uint8Array(972)])assert.throws(()=>s.reader.inspectImage(image),/이미지/u); // 잘못된 입력을 현재 출력에 일부 반영하지 않는다.
    assert.deepEqual(s.snapshot(),before);assert.equal(s.fileNames.index,0);
});

test('독립 조회는 현재 Player/Core/Fort/복구 전역의 getter도 빌리지 않는다',(t)=>{
    const s=scene(t),unused=new Proxy({},{get:()=>{throw new Error('조회에서 실제 게임 출력 접근');}}),reader=makeClientSavedStateReader({...s,local:unused,coreData:unused,players:unused,fort:unused,gameplay:unused});
    assert.equal(reader.inspectImage(savedStateImage()),123456789);assert.equal(s.fileNames.index,2);
});
