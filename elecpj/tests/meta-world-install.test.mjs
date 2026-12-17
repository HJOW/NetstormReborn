// 실제 Client owner와 외곽 Session에서 메타 설치의 물리 대여와 거부 경계를 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {editorCheckpointScene} from './editor-session-support.mjs';
import {nativeEditorClientScene} from './editor-native-client-support.mjs';
import {ClientChallengeGlobals} from '../src/network/client-challenge-globals.js';
import {makeMetaWorldInstall} from '../src/network/meta-world-install.js';
// 현재 메타의 Player·Core·모드만 준비하고 Session은 실제 생성자를 사용한다.
function scene(t,change=()=>{}){
 let native,extension,owner,session,before;t.after(()=>session?.dispose());
 const s=editorCheckpointScene(t,'existing',({game})=>{
  native=nativeEditorClientScene(t,game);const c=native.context;const p=c.gameplay.player;c.local.state().current[0]=19;c.storage.ownerMode.challenge=true;c.gameplay.authority().server=false;c.gameplay.authority().boss=false;c.coreData.select(p,1,1,1);change(c);before={players:c.players.records(),core:c.coreData.current,coreBytes:c.coreData.current?.slice(),headers:c.templates.headers().slice(),next:c.local.state().next.slice()};const challenge=new ClientChallengeGlobals();t.after(()=>challenge.dispose());challenge.prepare(()=>{});extension=makeMetaWorldInstall();const configure=extension.configureOwner;extension.configureOwner=x=>{owner=x;configure(x);};
  return{adoptPreparedWorld:true,adoptInitializedPlayers:true,worldInstall:extension,localLogin:undefined,missionFortImage:undefined,challengeGlobals:challenge,gameplayGlobals:c.gameplay,surfaceStorage:c.storage,localStateGlobals:c.local,subscriberGlobals:c.subscribers,playerRecords:c.players,coreDataGlobals:c.coreData,randomGlobals:c.random,spGlobals:c.spGlobals,processKernel:c.kernel,templateStorage:c.templates,missionOptions:c.missionOptions,kencloudGlobals:c.kencloud,connectionRegistry:c.connections,connectionActivityGlobals:c.activity};
 });session=s.session;return{...s,native,extension,owner,before};
}
// 같은 장기 캐시와 읽어 둔 Template을 복제하거나 다시 선택하지 않는다.
test('메타 외곽은 실제 State19의 현재 캐시와 같은 물리를 빌리고 파일·로그인을 진행하지 않는다',t=>{
 const s=scene(t),o=s.owner,c=s.native.context;assert.equal(s.extension.state.configured,true);assert.equal(s.extension.state.bound,true);assert.equal(o.loaded,false);assert.equal(o.login,null);assert.equal(o.players,s.before.players);assert.equal(c.coreData.current,s.before.core);assert.deepEqual(c.coreData.current,s.before.coreBytes);assert.deepEqual(c.templates.headers(),s.before.headers);assert.deepEqual(c.local.state().next,s.before.next);assert.deepEqual([o.core.ownerMode.fort,o.core.ownerMode.battle,o.core.ownerMode.challenge],[false,false,true]);assert.equal(o.state.assetState.inBattle,false);s.session.dispose();assert.equal(c.gameplay.borrowed(),false);assert.equal(c.storage.borrowed,false);
});
// 잘못된 준비 상태는 실제 Session을 공개하기 전에 거부하고 대여를 반납한다.
test('메타 외곽은 잘못된 State·모드·권한·Player·Core를 거부한다',t=>{
 /* 준비 조건을 하나씩 틀리게 만들어 원래 관문을 확인한다. */for(const change of [
  c=>{c.local.state().current[0]=7;},c=>{c.storage.ownerMode.challenge=false;},c=>{c.storage.ownerMode.fort=true;},c=>{c.storage.ownerMode.battle=true;},
  c=>{c.gameplay.authority().server=true;},c=>{c.gameplay.authority().boss=true;},c=>{c.gameplay.world.editor=1;},
  c=>{c.gameplay.player.battleOwner=2;},c=>{c.gameplay.player.templateOwner=2;},c=>{c.coreData.current=c.players.records().subarray(180+0x6c,180+0x6c+10);},c=>{c.coreData.current=null;},
 ])assert.throws(()=>scene(t,change),/(메타 World|준비된 World)/);
});
// 선택과 Template 준비는 같은 owner에서 한 번만 사용한다.
test('메타 설치는 다른 owner와 반복 준비를 거부한다',t=>{
 const s=scene(t);assert.throws(()=>s.extension.preparedCore({}),/같은 실제 owner/);assert.throws(()=>s.extension.prepareTemplate(s.owner),/반복 준비/);assert.throws(()=>s.extension.configureOwner(s.owner),/한 번 준비/);
});
