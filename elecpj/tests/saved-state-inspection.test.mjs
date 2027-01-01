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
import {makeClientSavedStateReader} from '../../webpj/www/editor/client-saved-state-reader.js';
import {savedStateImage,putSavedDword} from './saved-state-read-support.mjs';
import {ClientLanRecovery} from '../src/network/client-lan-recovery.js';
import {RemoteLanRecovery} from '../src/network/remote-lan-recovery.js';
import {LanRecoveryHostService} from '../src/host/lan-recovery-service.js';
import {writeLanRecoveryRecord,lanRecoveryDigest} from '../src/network/lan-recovery-store.js';
import {encodeLanRecoveryCapsule} from '../src/network/mod-lan-recovery-capsule.js';
import {freezeModLanSnapshot} from '../src/network/mod-lan-snapshot.js';
import {LanBattleRoutes} from '../src/network/lan-battle-routes.js';
import {checkRecoveryStartupState,makeRecoveryReadSavedState} from '../../webpj/www/editor/startup-recovery-read.js';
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

// 실제 기록 포맷의 Ordinary/빈 MOD LAN 자료를 같은 Native 파일과 결합한다.
function recoveryRecord(s,kind,image){
    s.write(image);if(kind==='Legacy')return;
    const capsule=kind==='LanEmpty'?encodeLanRecoveryCapsule({routes:new LanBattleRoutes([[1,80]]),frozen:freezeModLanSnapshot([],{api:'trusted-api',math:'trusted-math'}),battleId:42,seed:0,faultedIds:[]}):new Uint8Array(0);
    writeLanRecoveryRecord(s.file,{kind:kind==='Ordinary'?1:2,nonce:new Uint8Array(16).fill(7),nativeBytes:976,nativeHash:lanRecoveryDigest(image),capsule});
}
// 직접 broker와 제한된 메인 값 통로를 각각 실제 Native reader에 연결한다. IPC 장치만 structuredClone으로 왕복한다.
function recovery(t,s,remote){
    if(!remote){const client=new ClientLanRecovery({nativeFile:s.file,readLegacy:s.reader.read,readImage:s.reader.readImage,inspectLegacy:s.reader.inspect,inspectImage:s.reader.inspectImage});t.after(()=>client.dispose());return client;}
    const service=new LanRecoveryHostService(s.device),api={request:(input)=>structuredClone(service.request(structuredClone(input)))},client=new RemoteLanRecovery(api,s.reader);t.after(()=>{client.dispose();service.dispose();});return client;
}
// startup 함수의 플랫폼/화면 장치만 주입한다. 검증·파일 읽기·게임 출력은 실제 broker/reader를 실행한다.
function startupApp(client){return{platform:{extensions:{invoke:()=>({hasRealLanRecovery:()=>true,lanRecovery:()=>client})}}};}
// 경과 시간에 따른 실제 질문 경계와 문자열 서식을 관측한다.
function startupHooks(tells){return{configInt:()=>1,wallSeconds:()=>1000000,translate:(key)=>key,formatButtons:(...args)=>args.join('|'),formatWarning:(pattern,minutes,buttons)=>pattern+minutes+buttons,tell:(body)=>tells.push(body),readSavedState:()=>assert.fail('실제 복구 Client가 있는데 Legacy로 우회')};}

// 질문 여부와 무관하게 현재 통계를 보존한 뒤 실제 Apply만 전체 출력을 변경해야 한다.
for(const remote of [false,true])for(const kind of ['Legacy','Ordinary','LanEmpty'])for(const age of [90,3600]){
    test(`복구 안내 ${remote?'remote':'direct'} ${kind} 경과${age}는 Inspect 후 Apply를 구분한다`,(t)=>{
        const s=scene(t),image=savedStateImage(0,2,0,1000000-age);recoveryRecord(s,kind,image);const client=recovery(t,s,remote),before=s.snapshot(),current=s.coreData.current,tells=[],app=startupApp(client);
        const original=fs.readFileSync(s.file),record=kind==='Legacy'?null:fs.readFileSync(s.file+'.lan');
        assert.equal(checkRecoveryStartupState({app,startup:startupHooks(tells)}),age===90?1:0);assert.equal(tells.length,age===90?1:0);assert.equal(client.kind,kind);assert.equal(client.rejected(),false);assert.deepEqual(s.snapshot(),before);assert.equal(s.coreData.current,current);
        // 안내용 factory 경로도 실제 같은 Inspect를 다시 선택한다. 화면을 닫기만 한 상태는 파일/출력 변경이 없다.
        assert.equal(makeRecoveryReadSavedState({app,readLegacy:()=>assert.fail('우회')})(),1000000-age);assert.deepEqual(s.snapshot(),before);assert.deepEqual(fs.readFileSync(s.file),original);if(record)assert.deepEqual(fs.readFileSync(s.file+'.lan'),record);
        assert.equal(client.readSaved(),1000000-age);assert.equal(s.local.restoreOwner().value,1);assert.equal(s.fort.pending(),'SavedBattle');assert.equal(dword(s.coreData.records(),16),100);assert.equal(s.coreData.current,current);assert.deepEqual(fs.readFileSync(s.file),original);
    });
}

test('손상 기록의 안내는 실제 메인에서 거절하고 Apply/Legacy를 우회 호출하지 않는다',(t)=>{
    const s=scene(t),image=savedStateImage();recoveryRecord(s,'Ordinary',image);const record=fs.readFileSync(s.file+'.lan');record[0]^=1;fs.writeFileSync(s.file+'.lan',record);const client=recovery(t,s,true),before=s.snapshot(),tells=[];
    assert.equal(checkRecoveryStartupState({app:startupApp(client),startup:startupHooks(tells)}),0);assert.equal(client.rejected(),true);assert.equal(s.fileNames.index,0);assert.deepEqual(s.snapshot(),before);assert.deepEqual(tells,[]);assert.deepEqual(fs.readFileSync(s.file+'.lan'),record);
});

test('출하 reader의 Inspect 누락을 Apply 이미지 읽기로 대체하지 않는다',(t)=>{
    const s=scene(t);recoveryRecord(s,'Ordinary',savedStateImage());const service=new LanRecoveryHostService(s.device),client=new RemoteLanRecovery({request:(value)=>service.request(value)},{read:()=>assert.fail('Apply Legacy 우회'),readImage:()=>assert.fail('Apply 이미지 우회')});t.after(()=>{client.dispose();service.dispose();});
    assert.equal(client.inspectSaved(),0);assert.equal(client.rejected(),true);assert.match(client.diagnostics().failure,/inspectImage/u);
});

test('직접 broker의 Inspect 누락도 Apply 장치를 호출하지 않고 거절한다',(t)=>{
    const s=scene(t);recoveryRecord(s,'Legacy',savedStateImage());const client=new ClientLanRecovery({nativeFile:s.file,readLegacy:()=>assert.fail('Apply Legacy 우회')});t.after(()=>client.dispose());assert.equal(client.inspectSaved(),0);assert.equal(client.rejected(),true);assert.match(client.diagnostics().failure,/조회 장치/u);
});
