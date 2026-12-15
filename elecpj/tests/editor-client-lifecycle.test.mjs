// 실제 Editor/Client의 최종 정리 순서와 같은 앱 재사용 경계를 검사한다. 창은 열지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {createRequire} from 'node:module';
import {editorFileIpcScene} from './editor-files-ipc-support.mjs';
import {netstormEditorClientScene} from './netstorm-editor-client-support.mjs';
import {createElectronPlatform} from '../src/platform/game-platform.js';
import {ModManager} from '../../webpj/www/modding/mod-manager.js';
import {ModGameHost} from '../../webpj/www/modding/mod-game-host.js';
import {ModStore} from '../../webpj/www/modding/mod-store.js';
import {readModPackage} from '../../webpj/www/modding/mod-package.js';

// 사용자 파일은 기존 main 장치를 사용하며 테스트 임시 폴더에만 쓴다.
const {SavedStateFile}=createRequire(import.meta.url)('../main/saved-state-file.js');

// 같은 실제 Editor/Player/연결표를 준비한다. DOM 버튼의 외부 부착만 대체한다.
function scene(t) {
    const io=editorFileIpcScene(t),savedState=new SavedStateFile(io.metadataRoot),platform={...createElectronPlatform({...io.host,savedState,display:{read:()=>({width:1024,height:768})},screenMode:undefined}),createColorMapFiles:undefined},native=netstormEditorClientScene(t,{platform}),{app}=native; // OS 화면 전환/색표 FILE은 범위 밖이며 기존 장면의 고정 크기·메모리 색표를 쓴다.
    t.after(()=>savedState.dispose());app._root.clientWidth=1280;Object.assign(app._layout,{left:0,top:0,cssWidth:1280,cssHeight:720});
    app._root.ownerDocument.createElement=()=>({style:{},setAttribute:()=>{},addEventListener:()=>{},removeEventListener:()=>{},getBoundingClientRect:()=>({width:70}),remove:()=>{}});app._root.appendChild=()=>{};
    app._gameData.set('startupStateCheck',0);app._gameData.set('registeredSubId',12345);app._gameData.set('newFort','Default');app._clientLocal.state().phase[0]=3;
    const invoke=(key,...args)=>app.platform.extensions.invoke(key,()=>null,app,...args);invoke('client.ready');
    return{...io,...native,invoke};
}

// 같은 실제 Native State1/4 분배로 TEST01 전체 World를 설치한다.
function enter(s) { s.invoke('editor.command',{name:'ReadFort',argument:'TEST01'});s.invoke('state.poll');s.invoke('state.poll');s.app._runCampaignInputFrame();assert.equal(s.app._campaignWorld.session().loaded,true); }

test('Client 최종 정리는 CPP 순서로 Native 연결표 뒤 편집 World/State/입력 소비자를 반납한다',async(t)=>{
    const s=scene(t);try{const cursor=s.app._clientGameplay.cursor;assert.equal(cursor.recorder,1);enter(s);const registry=s.app._clientConnections,world=s.app._campaignWorld,events=[],shutdown=registry.shutdownDevices.bind(registry),disposeWorld=world.dispose.bind(world),mods=new ModManager({host:new ModGameHost(s.app),source:s.app._modTimeSource,store:new ModStore({storage:s.app.platform.storage,validatePackage:readModPackage}),forcedOff:true}),end=mods.end.bind(mods);s.app._mods=mods; // 실제 반납/모드 종료 호출만 관찰한다. VM 실행은 이 순서 검사의 범위 밖이다.
        mods.end=(reason)=>{events.push('mods:'+reason);return end(reason);};registry.shutdownDevices=()=>{events.push('native');return shutdown();};world.dispose=()=>{events.push('world');return disposeWorld();};await s.invoke('client.dispose');assert.equal(cursor.recorder,0);assert.equal(events[0],'mods:destroy');assert.ok(events.includes('native')&&events.includes('world'));assert.ok(events.indexOf('native')<events.indexOf('world'));assert.equal(s.app._campaignWorld,null);assert.equal(registry.bindings.size,0);assert.equal(s.invoke('state.poll'),false);assert.equal(s.invoke('input.dialog'),0);
    }finally{if(s.app._campaignWorld)s.app._releaseCampaignWorld();await s.invoke('client.dispose');await s.app._mods?.dispose();s.app._mods=null;}
});

test('Native 장치 callback 안의 최종 정리는 편집 World와 현재 연결표를 건드리지 않는다',async(t)=>{
    const s=scene(t);try{enter(s);const world=s.app._campaignWorld,registry=s.app._clientConnections,tokens=[...registry.bindings.keys()];registry.runDeviceScope(()=>{assert.throws(()=>s.invoke('client.dispose'),/callback|Native|배송/u);assert.equal(s.app._campaignWorld,world);assert.deepEqual([...registry.bindings.keys()],tokens);});assert.equal(s.invoke('state.poll'),false);await s.invoke('client.dispose');assert.equal(s.app._campaignWorld,null);}finally{if(s.app._campaignWorld)s.app._releaseCampaignWorld();await s.invoke('client.dispose');}
});

test('Client 최종 정리는 열린 신규 맵 이름 모달을 같은 Root에서 닫고 이후 입력을 남기지 않는다',async(t)=>{
    const s=scene(t);try{s.invoke('input.command',{code:0x02000079,x:0,y:0})();assert.ok(s.invoke('input.dialog'));const root=s.app._clientGump;await s.invoke('client.dispose');root.lifetime().cleanup();assert.equal(s.invoke('input.dialog'),0);assert.equal(s.app._mainMenu.dialog,null);assert.equal(root.lifetimeState().currentDialog,0);assert.equal(s.invoke('state.poll'),false);}finally{await s.invoke('client.dispose');}
});
