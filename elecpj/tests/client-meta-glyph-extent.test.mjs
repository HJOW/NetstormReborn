// 실제 cpppj 존 글리프 크기와 진단 경계를 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {metaSceneGlyphExtent} from '../src/network/client-meta-glyph-extent.js';
// 원문 SHP 프레임 헤더의 signed 폭과 높이를 바꿔 CPP 8개 결과를 비교한다.
test('메타 존 글리프 크기는 CPP 부호 절삭과 같다',()=>{const rows=fs.readFileSync(new URL('./fixtures/meta-glyph-extent-cpp-20261217.tsv',import.meta.url),'utf8').trim().split(/\r?\n/u),frame={width:0,height:0},storage={types:[{flags1:0,maxHitPoints:0}],shapes:[{loaded:true,frameCount:1,frames:[frame]}]};/* 관측한 여덟 헤더를 같은 순서로 비교한다. */for(const row of rows){const [w,h,expected]=row.split('\t').map(Number);frame.width=w;frame.height=h;assert.equal(metaSceneGlyphExtent(storage,0),expected);}});
// 선택 TYPE 밖과 진단 뒤 물리 프레임 부재는 정상 크기로 만들지 않는다.
test('메타 존은 TYPE 범위 및 진단 뒤 현재 SHP 부재를 거부한다',()=>{const calls=[],storage={types:[{flags1:0,maxHitPoints:0}],shapes:[{loaded:false,frameCount:1,frames:[]}],recordDisplayFrameError:(...a)=>calls.push(a),assertDisplay:(...a)=>calls.push(a)};assert.throws(()=>metaSceneGlyphExtent(storage,1),/범위/u);assert.throws(()=>metaSceneGlyphExtent(storage,0),/물리/u);assert.equal(calls.length,1);});
// 실제 Client의 현재 TYPE/SHP도 같은 계산기를 사용한다.
test('메타 존 글리프는 실제 Client SHP 헤더를 읽는다',async t=>{
 const {multiplayerFortScene,acceptPlayerName}=await import('./netstorm-multiplayer-connect-support.mjs');const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client();
 try{app._gameData.set('lastMultiplayerFort','MetaGlyph');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail(),app);scene.poll();acceptPlayerName(app,'Owner');const type=client.challengeGlobals().battleType,storage=app._surfaceStorage,frame=storage.shapes[type].frames[0];assert.equal(metaSceneGlyphExtent(storage,type),Math.max(Math.trunc(frame.width/16)|0,Math.trunc(frame.height/11)|0));}finally{await scene.finish();}
});
// 진단 callback이 현재 SHP를 바꾸면 포인터 사본 대신 바뀐 물리를 읽는다.
test('메타 존 글리프는 진단 뒤 현재 SHP를 다시 읽는다',()=>{const storage={types:[{flags1:0,maxHitPoints:0}],shapes:[{loaded:false,frameCount:1,frames:[]}],recordDisplayFrameError:()=>assert.fail(),assertDisplay:()=>{storage.shapes[0]={loaded:true,frameCount:1,frames:[{width:32,height:11}]};}};assert.equal(metaSceneGlyphExtent(storage,0),2);});
