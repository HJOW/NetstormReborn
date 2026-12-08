// 일반 Fort 제품 검사가 같은 실제 보호 파일/IPC·Client·DOM 키 경계를 빌리는 장면이다.
import assert from 'node:assert/strict';
import {createRequire} from 'node:module';
import {netstormEditorClientScene} from './netstorm-editor-client-support.mjs';
import {editorFileIpcScene} from './editor-files-ipc-support.mjs';
import {createElectronPlatform} from '../src/platform/game-platform.js';
import {MemoryColorMapFiles} from '../../webpj/www/core/color-map-files.js';
// 현재 고정 사용자 저장 파일은 실제 main 장치만 빌린다.
const {SavedStateFile}=createRequire(import.meta.url)('../main/saved-state-file.js');
// 실제 파일/목록 backend와 같은 앱을 조립하며 선택하지 않은 OS/네트워크 장치는 거부한다. options는 Netstorm 생성자에 그대로 전달한다(Native 설치 검사용 nativeClientDevices 등). (2026-12-09 WB04-E1840)
export function multiplayerFortScene(t, options = {}) {
    const io=editorFileIpcScene(t),savedState=new SavedStateFile(io.metadataRoot),requests=[],results=[],unused=()=>{throw new Error('이 일반 Fort 검사에서 선택하지 않은 OS/네트워크');},host={...io.host,screenMode:undefined,savedState,editorCatalog:{list:(input)=>{requests.push({...input});const value=io.device.list(input);results.push(value);return value;},needsImport:()=>io.device.needsImport(),startImport:(input)=>io.device.startImport(input),stepImport:()=>io.device.stepImport(),cancelImport:()=>io.device.cancelImport()},storage:{getItem:unused,setItem:unused,removeItem:unused},resetAll:unused,quit:unused,display:{read:()=>({width:1280,height:720}),apply:unused},lan:{open:unused},rootServers:{load:unused,save:unused},packetRecord:{open:unused,write:unused,close:unused}},platform={...createElectronPlatform(host),createColorMapFiles:()=>new MemoryColorMapFiles()},native=netstormEditorClientScene(t,{platform,...options}),app=native.app,buttons=[];
    t.after(()=>savedState.dispose());Object.assign(app._layout,{left:0,top:0,cssWidth:1280,cssHeight:720});app._root.clientWidth=1280;app._root.ownerDocument.createElement=()=>({style:{},setAttribute:()=>{},addEventListener:()=>{},removeEventListener:()=>{},getBoundingClientRect:()=>({width:70}),remove:()=>{}});app._root.appendChild=(button)=>buttons.push(button);
    // DOM 구독/rAF 스케줄링만 제공하며 실제 게임 시계·큐·World는 앱 본문이 진행한다.
    const listeners=new Map(),view={crypto:globalThis.crypto,location:{origin:'netstorm-app://game'},addEventListener:(name,listener)=>{if(!listeners.has(name))listeners.set(name,new Set());listeners.get(name).add(listener);},removeEventListener:(name,listener)=>listeners.get(name)?.delete(listener),requestAnimationFrame:(callback)=>setImmediate(()=>callback(performance.now()))};app._root.ownerDocument.defaultView=view;
    app._gameData.set('startupStateCheck',0);app._gameData.set('registeredSubId',12345);app._gameData.set('newFort','Default');app._gameData.set('handle','StateSix');app._clientLocal.state().phase[0]=3;const network=app.platform.extensions.invoke('client.ready',()=>assert.fail('실제 Client 준비 미연결'),app);
    return{...io,...native,host,network,requests,results,listeners,poll:()=>app.platform.extensions.invoke('state.poll',()=>assert.fail('실제 State Poll 미연결'),app),finish:()=>app.platform.extensions.invoke('client.dispose',()=>{},app)};
}

// 기본 Unnamed가 예약한 실제 이름 요청을 DOM 키 경계와 같은 문자 큐로 확정한다.
export function acceptPlayerName(app,name){
    app._runCampaignInputFrame();assert.ok(app._campaignInputDialogOpen());replaceInput(app,name);assert.equal(Buffer.from(app._clientSubscriber.handle()).toString('latin1').split('\0')[0],name);
}
// 같은 실제 HTML 입력의 전체 선택 범위를 현재 키/문자 큐로 교체한다.
export function replaceInput(app,name){
    const key=(value,code,shiftKey=false)=>app._onKeyDown({key:value,code,shiftKey,repeat:false,preventDefault:()=>{}}); // 실제 앱의 가상키/문자 분배만 사용한다.
    key('Home','Home');key('End','End',true);for(const letter of name)key(letter,'Key'+letter.toUpperCase()); // 원문 선택 범위를 덮어쓰며40칸 고리 상한 안에서 입력한다.
    key('Enter','Enter');app._runCampaignInputFrame();assert.equal(app._campaignInputDialogOpen(),0);
}

