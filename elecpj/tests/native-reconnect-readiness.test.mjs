// CPP1526의 시작 완료 전 저장 차단을 실제 Native Client/전체 Session과 사용자 FILE에서 검증한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import {createRequire} from 'node:module';
import {contentReplicationScene} from './content-replication-support.mjs';
import {writeGeneralBattleReconnect} from '../src/network/general-battle-reconnect-write.js';
import {makeSavedStateFileWriteHooks} from '../src/network/saved-state-file-writer.js';
import {GeneralBattleSessionLoginFront} from '../src/network/general-battle-session-login-front.js';
import {RawFileName} from '../../webpj/www/core/raw-file-name.js';
import {savedStateImage} from './saved-state-read-support.mjs';
// 실제 메인의 고정 FILE 장치를 창 없이 사용한다.
const {SavedStateFile}=createRequire(import.meta.url)('../main/saved-state-file.js');
// 같은 실제 Native owner와 자기 임시 파일·원문 writer 장치를 만든다. 게임 성공 플래그는 주입하지 않는다.
function scene(t){
    const s=contentReplicationScene(t,true),parent=path.resolve(os.tmpdir()),root=fs.mkdtempSync(path.join(parent,'netstorm-checkpoint-ready-')),file=new SavedStateFile(root),names=new RawFileName(),events=[];
    t.after(()=>{file.dispose();assert.equal(path.dirname(root),parent);assert.ok(path.basename(root).startsWith('netstorm-checkpoint-ready-'));fs.rmSync(root,{recursive:true});});
    const hooks={...makeSavedStateFileWriteHooks(names,file,()=>new TextEncoder().encode('ReadyBattle\0')),wallSeconds:()=>100};
    return{...s,file,names,hooks,events,write:()=>writeGeneralBattleReconnect(s.owner,hooks)};
}
// 현재 파일 유무에 관계없이 부분 적재/메타의 먼저 도달한 저장은 열기/현재 복구 전역보다 앞에서 유예해야 한다.
for(const present of [false,true])test(`Native 시작 전 저장은 ${present?'기존':'부재'} 파일을 보존한다`,(t)=>{
    const s=scene(t),before=present?Buffer.from(savedStateImage()):null;if(before){fs.mkdirSync(path.dirname(s.file.path()),{recursive:true});fs.writeFileSync(s.file.path(),before);}
    s.owner.priestState.regen.patch.remaining=2;s.owner.gameplayGlobals.patchDiagnostic().value=0x12345678;s.app._clientCoreData.current.set([11,0,7,0,1,0,0,4,0,0]); // 이전 비영 통계와 SP 진단의 시작 입력이다.
    const restore=s.owner.localStateGlobals.restoreOwner().value,core=s.app._clientCoreData.current.slice();s.write();
    assert.equal(s.owner.priestState.regen.patch.remaining,2);assert.equal(s.owner.gameplayGlobals.patchDiagnostic().value,0x12345678);
    assert.equal(s.names.index,0);assert.equal(s.owner.localStateGlobals.restoreOwner().value,restore);assert.deepEqual(s.app._clientCoreData.current,core);
    if(present)assert.deepEqual(fs.readFileSync(s.file.path()),before);else assert.equal(fs.existsSync(s.file.path()),false);
});

test('실제 일반 Login 타이머 완료만 저장을 허용하고 소비된 Begin0에서도 주기 저장을 유지한다',(t)=>{
    const s=scene(t),front=new GeneralBattleSessionLoginFront(s.owner,{reconnectFile:s.hooks,wallSeconds:()=>100,clock:()=>12,configInt:()=>30,log:(text)=>s.events.push(text),closeTimerProgress:()=>s.events.push('closed')},s.session,{handle:'ReadyBattle'});t.after(()=>front.dispose());
    front.pollReconnectSave();assert.equal(fs.existsSync(s.file.path()),false);assert.equal(s.owner.reconnectCheckpointReady,false);
    // 저장된 전투의 기존 타이머 완료 분기를 입력으로 선택한다. 완료 표시와 FILE 결과는 원문 타이머가 계산한다.
    s.owner.localStateGlobals.savedGame().value=true;front.timer.state.begin=1;front.timer.state.end=100;front.timer.run(false);
    assert.equal(s.owner.reconnectCheckpointReady,true);assert.equal(front.timer.state.begin,0);assert.equal(front.timer.state.end,0);assert.equal(fs.statSync(s.file.path()).size,976);
    s.owner.localStateGlobals.reconnectSaveEnd().value=0;front.pollReconnectSave();const image=fs.readFileSync(s.file.path());assert.equal(image.length,976);assert.equal(image.readUInt32LE(972),0);assert.equal(s.owner.reconnectCheckpointReady,true);
});

// 실제 같은 Session으로 일반 Front를 만든다. 시간/출력 로그만 외부 입력이며 게임 모듈은 원래 owner를 빌린다.
function login(t,s){const front=new GeneralBattleSessionLoginFront(s.owner,{reconnectFile:s.hooks,wallSeconds:()=>100,clock:()=>12,configInt:()=>30,log:(text)=>s.events.push(text),closeTimerProgress:()=>s.events.push('closed')},s.session,{handle:'ReadyBattle'});t.after(()=>front.dispose());return front;}
// 기존 savedGame 타이머 분기를 선택하고 실제 사제 갱신/Begin 소비/저장/진행창 정리를 실행한다.
function finish(s,front){s.owner.localStateGlobals.savedGame().value=true;front.timer.state.begin=1;front.timer.state.end=100;front.timer.run(false);}

// phase 7·14와 Begin 값의 조합마다 저장 시작이 완료되기 전에는 게시되지 않는지 검사한다.
for(const phase of [7,14])for(const begin of [0,1])test(`phase${phase} Begin${begin}만으로 게시를 허용하지 않는다`,(t)=>{
    const s=scene(t);s.owner.localStateGlobals.state().current[0]=phase;s.owner.localStateGlobals.begin().value=begin;
    s.write();assert.equal(s.owner.reconnectCheckpointReady,false);assert.equal(s.names.index,0);assert.equal(fs.existsSync(s.file.path()),false);
});

test('사제 갱신의 실제 선행 예외는 게시를 열지 않고 정상 재시도 완료 뒤에만 저장한다',(t)=>{
    const s=scene(t),front=login(t,s),refresh=front.timer.hooks.priestRefresh;let failed=true;
    front.timer.hooks.priestRefresh=(owner)=>{refresh(owner);if(failed&&owner===2)throw new Error('사제 갱신 외부 중단');};
    assert.throws(()=>finish(s,front),/사제 갱신 외부 중단/u);assert.equal(s.owner.reconnectCheckpointReady,false);assert.equal(fs.existsSync(s.file.path()),false);s.write();assert.equal(s.names.index,0);
    failed=false;front.timer.run(true);front.timer.run(false);assert.equal(s.owner.reconnectCheckpointReady,true);assert.equal(fs.statSync(s.file.path()).size,976);
});

test('완료된 Session도 현재 battle이 아니면 Native 파일을 다시 쓰지 않는다',(t)=>{
    const s=scene(t),front=login(t,s);finish(s,front);const before=fs.readFileSync(s.file.path()),names=s.names.index;
    s.owner.core.ownerMode.battle=false;s.write();assert.deepEqual(fs.readFileSync(s.file.path()),before);assert.equal(s.names.index,names);
});

test('반납된 타이머 callback은 완료 표시와 파일을 바꾸기 전에 원래 수명 오류를 낸다',(t)=>{
    const s=scene(t),front=login(t,s),save=front.timer.hooks.saveReconnect;front.dispose();assert.throws(save,/반납한 일반 Login/u);assert.equal(s.owner.reconnectCheckpointReady,false);assert.equal(fs.existsSync(s.file.path()),false);
});
