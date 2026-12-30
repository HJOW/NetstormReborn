// 실제 Electron 플랫폼·메뉴 키·파일 장치를 같은 Client 수명으로 통합한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import {createRequire} from 'node:module';
import {Netstorm} from '../../webpj/www/netstorm.js';
import {InputQueue} from '../../webpj/www/core/input-queue.js';
import {MemoryColorMapFiles} from '../../webpj/www/core/color-map-files.js';
import {ClientGameplayGlobals} from '../../webpj/www/core/client-gameplay-globals.js';
import {ClientSubscriberGlobals} from '../../webpj/www/core/client-subscriber-globals.js';
import {ClientTraceGlobals} from '../../webpj/www/core/client-diagnostics.js';
import {createElectronPlatform} from '../src/platform/game-platform.js';
// 기록기와 함께 시험할 실제 파일 장치 클래스이다.
const {BuildReplayFile}=createRequire(import.meta.url)('../main/build-replay-file.js');

// 파일과 키 큐는 실제 구현이고 표시·시간은 직접 제어한다.
test('World 없는 메뉴의 실제 Ctrl+F6은 파일을 열고 닫는다',(t)=>{
 const parent=fs.realpathSync(os.tmpdir()),root=fs.mkdtempSync(path.join(parent,'netstorm-menu-record-'));t.after(()=>{const actual=fs.realpathSync(root);if(path.dirname(actual)!==parent||!path.basename(actual).startsWith('netstorm-menu-record-'))throw new Error('시험 임시 루트 불일치');fs.rmSync(actual,{recursive:true,force:true});});
 const files=new BuildReplayFile(root),api={startRecord:()=>files.startRecord(),appendRecord:(token,bytes)=>files.appendRecord(token,bytes),stopRecord:token=>files.stopRecord(token)};
 const host={buildReplay:api,display:{read:()=>({width:1024,height:768}),apply:()=>({})},storage:{getItem:()=>null,setItem:()=>{},removeItem:()=>{}},resetAll:()=>{},quit:()=>{}};
 const app=new Netstorm({platform:{...createElectronPlatform(host),createColorMapFiles:()=>new MemoryColorMapFiles()}});app._state='mainMenu';app._clientInputQueue=new InputQueue();app._clientGameplay=new ClientGameplayGlobals(new ClientSubscriberGlobals());app._clientGameplay.player.special=1;
 app._clientTrace=new ClientTraceGlobals();app._gameClock={time:()=>({game:1}),paused:()=>false};app._clientGump={input:()=>({route:()=>false})};app._mainMenu={dialog:null};app._retryAudioOnGesture=()=>{};
 app.platform.extensions.invoke('client.ready',()=>{},app);const press=()=>{app._onKeyDown({code:'F6',key:'F6',ctrlKey:true,preventDefault:()=>{}});assert.equal(app.platform.extensions.invoke('input.frame',()=>false,app),true);};
 press();assert.equal(app._clientGameplay.cursor.recording,1);press();assert.equal(app._clientGameplay.cursor.recording,0);assert.equal(fs.statSync(path.join(root,'Captures','BuildRecords','d','0.rec')).size,0);
 app.platform.extensions.invoke('client.dispose',()=>{},app);assert.equal(app._clientGameplay.cursor.recorder,0);files.dispose();
});
