// 호스트 전체화면 입력은 웹 기본값을 바꾸지 않으며 동일 World/Session을 유지하는지 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { Netstorm } from '../www/netstorm.js';
import { buildOptionsItems } from '../www/ui/option-menus.js';

test('기본 웹은 전체화면 장치를 선언하지 않고 호스트 Options에만 진입/복귀 행을 만든다', () => {
    const app = new Netstorm(), settings = {get:()=>0};
    assert.equal(app._hostScreenMode(),null); assert.equal(app._dispatchHostScreenMode({code:0x02000030,y:235}),false);
    assert.equal(buildOptionsItems(settings).some((item)=>['Window Mode','Direct Draw / Full Screen'].includes(item.label)),false);
    const windowed=buildOptionsItems(settings,{screenMode:{fullScreen:false}}), full=buildOptionsItems(settings,{screenMode:{fullScreen:true}});
    assert.deepEqual(windowed[0].command,{name:'Tell',argument:'DirectDrawManager'});assert.deepEqual(full[0].command,{name:'Tell',argument:'Patch1101.WindowMode'});
});

test('원문 화면 명령은 뗌을 거부하고 미리보기 취소/확인과 비트 반전을 구분한다', () => {
    const calls=[], current={flags:235,preview:false}, app=new Netstorm({platform:{extensions:{'display.screenMode':()=>current}}});
    app._changeHostScreenMode=(...args)=>calls.push(args);
    app._dispatchHostScreenMode({code:0x82000002,y:64});assert.deepEqual(calls,[]);
    app._dispatchHostScreenMode({code:0x02000002,y:64}); assert.deepEqual(calls.pop(),[{op:'preview',flags:171},true]);
    app._dispatchHostScreenMode({code:0x02000030,y:10});assert.deepEqual(calls.pop(),[{op:'apply',flags:10},false]);
    current.preview=true;app._dispatchHostScreenMode({code:0x02000030,y:138});assert.deepEqual(calls.pop(),[{op:'cancel'},false]);
    app._dispatchHostScreenMode({code:0x020000e4,y:1});assert.deepEqual(calls.pop(),[{op:'accept'},false]);
});

test('확정된 호스트 응답 뒤에만 재배치/확인 창을 열고 현재 미션은 유지한다', async () => {
    const calls=[], current={flags:138,preview:false,workingFullScreenFlags:235}, world={}, app=new Netstorm({platform:{extensions:{'display.screenMode':()=>current,'display.changeScreenMode':async(request)=>{calls.push(request);Object.assign(current,{flags:235,preview:true});}}}});
    app._campaignWorld=world;app._closeCampaignPopups=()=>calls.push('close');app._applyLayout=()=>calls.push('layout');app._openTell=(name)=>calls.push(name);
    assert.equal(await app._changeHostScreenMode({op:'preview',flags:235},true),true);
    assert.deepEqual(calls,[{op:'preview',flags:235},'close','layout','DirectDrawVerify(138)']);assert.equal(app._campaignWorld,world);
});

test('Alt+Enter는 모달보다 먼저 처리하고 반복/IME는 전환하지 않는다', () => {
    const calls=[],app=new Netstorm({platform:{extensions:{'display.screenMode':()=>({flags:138})}}});
    app._changeHostScreenMode=(request)=>calls.push(request);
    const event={code:'Enter',altKey:true,repeat:false,isComposing:false,preventDefault:()=>calls.push('prevent')};
    app._onKeyDown(event);assert.deepEqual(calls,['prevent',{op:'toggle'}]);
    calls.length=0;app._onKeyDown({...event,repeat:true});app._onKeyDown({...event,isComposing:true});assert.deepEqual(calls,['prevent','prevent']);
});

test('F12는 현재 전체화면의 커서 전환만 요청하고 반복/IME·모달로 새지 않는다', () => {
    const calls=[],app=new Netstorm({platform:{extensions:{'display.screenMode':()=>({flags:235,fullScreen:true})}}});
    app._changeHostScreenMode=(request)=>calls.push(request);
    const event={code:'F12',preventDefault:()=>calls.push('prevent')};app._onKeyDown(event);assert.deepEqual(calls,['prevent',{op:'cursor'}]);
    calls.length=0;app._onKeyDown({...event,repeat:true});app._onKeyDown({...event,isComposing:true});assert.deepEqual(calls,['prevent','prevent']);
});

test('호스트 모드의 현재 비트가 동일 Screen/장치 정보에 반영되고 웹에는 변경하지 않는다', () => {
    const calls=[],app=new Netstorm({platform:{extensions:{'display.screenMode':()=>({flags:235,fullScreen:true})}}});
    app._root={};app._mainMenu={dirty:false};app._clientPaletteScreen={flags:138,setMode:(flags)=>{calls.push(flags);return true;}};app._gameData={set:(key,value)=>calls.push([key,value])};app._applyCursor=()=>calls.push('cursor');
    app._syncHostScreenMode();assert.equal(calls[0],235);assert.ok(calls.some((entry)=>Array.isArray(entry)&&entry[0]==='global.ddSoftwareMouse'&&entry[1]===1));assert.equal(calls.at(-1),'cursor');
    assert.equal(app._mainMenu.dirty,true);
    const web=new Netstorm();web._root={};web._clientPaletteScreen={setMode:()=>{throw new Error('웹 모드 변경 금지');}};web._syncHostScreenMode();
});

test('전체화면 레터박스는 실제 모니터 끝에서만 논리 화면 끝으로 투영한다', () => {
    const app=new Netstorm({platform:{extensions:{'presentation.cursor':()=>true}}});app._layout={visible:true,logicalWidth:1024,logicalHeight:768};app._root={getBoundingClientRect:()=>({left:0,top:0,right:1920,bottom:1080})};app._canvas={getBoundingClientRect:()=>({left:240,top:0,right:1680,bottom:1080,width:1440,height:1080})};app._campaignDisplayActive=()=>true;app._applyCursor=()=>{};
    app._onHostPointerMove({clientX:100,clientY:400});assert.equal(app._input.pointer.inside,false);
    app._onHostPointerMove({clientX:0,clientY:400});assert.equal(app._input.pointer.x,0);assert.equal(app._input.pointer.inside,true);assert.equal(app._input.pointer.clientX,0);
    app._onHostPointerMove({clientX:1919,clientY:400});assert.equal(app._input.pointer.x,1023);assert.equal(app._input.pointer.inside,true);
});
