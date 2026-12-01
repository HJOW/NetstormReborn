// 명시 호스트의 작은 논리 해상도와 현재 미션을 유지하는 즉시 적용을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { Netstorm, computeLayout } from '../www/netstorm.js';
import { buildOptionsItems } from '../www/ui/option-menus.js';

test('고정 논리 크기는 창/DPR/최대화와 분리하고 웹의 자동 선택은 유지한다', () => {
    for (const [width,height] of [[640,480],[800,600],[1280,720],[1280,800],[1280,960],[1280,1024]]) {
        const layout=computeLayout(1920,1080,2,'auto',16777216,{width,height}); // 같은 컨테이너에서도 논리 좌표를 바꾼다.
        assert.equal(layout.logicalWidth,width); assert.equal(layout.logicalHeight,height); assert.equal(layout.cssWidth/layout.cssHeight,width/height);
    }
    assert.equal(computeLayout(640,480).logicalWidth,1024);
    assert.throws(()=>computeLayout(1024,768,1,'auto',16777216,{width:1920,height:1080}),/논리 화면/);
});

test('실제 제공자 SETSIZE는 World/Session을 교체하거나 종료하지 않고 즉시 배치하며 옛 확정과 미지원 크기는 소비한다', () => {
    const calls=[], app=new Netstorm({platform:{capabilities:{hasDisplayModes:true},extensions:{'display.supportsSize':(width,height)=>width===800&&height===600,'display.applySize':(width,height)=>calls.push(['apply',width,height])}}});
    const world={session:{}}, menu={}; app._campaignWorld=world; app._mainMenu=menu; app._resetAllArmed=true;
    app._closeCampaignPopups=()=>calls.push('close'); app._applyLayout=()=>calls.push('layout'); app.quit=()=>{throw new Error('must not quit');};
    assert.equal(app._openTell('SETSIZE(800,600)'),true); assert.equal(app._resetAllArmed,false); assert.deepEqual(calls,[['apply',800,600],'close','layout']); assert.equal(app._campaignWorld,world); assert.equal(app._mainMenu,menu);
    app._openTell('SetSize2(800,600)'); app._openTell('SETSIZE(1920,1080)'); assert.equal(calls.length,3);
    const web=new Netstorm(); assert.deepEqual(web._displayResolutions(),[]); assert.equal(web._openTell('SETSIZE(800,600)'),false);
});

test('웹 기본 Options에는 해상도가 없고 주입된 목록만 현재 체크/원문 명령으로 노출한다', () => {
    const settings={get:()=>0}, defaults=buildOptionsItems(settings); assert.equal(defaults.some((item)=>item.label==='Resolution'),false);
    const native=buildOptionsItems(settings,{resolutions:[{width:800,height:600,label:'800 by 600',checked:true}]});
    assert.deepEqual(native[0].items[0],{kind:'check',label:'800 by 600',checked:true,command:{name:'Tell',argument:'SETSIZE(800,600)'}});
});

test('해상도 저장/창 변경 실패는 현재 미션을 유지하며 재배치/종료 없이 안내한다', (t) => {
    const calls=[], world={}, app=new Netstorm({platform:{capabilities:{hasDisplayModes:true},extensions:{'display.applySize':()=>{throw new Error('disk');},'presentation.displayFailure':()=> '저장 실패'}}}); // 실제 제공자 실패를 주입한다.
    app._campaignWorld=world;app._root={ownerDocument:{defaultView:{alert:(message)=>calls.push(message)}}};
    app._applyLayout=()=>{throw new Error('must not resize');};app.quit=()=>{throw new Error('must not quit');};t.mock.method(console,'error',()=>{});
    app._applyDisplaySize(800,600);assert.equal(app._campaignWorld,world);assert.deepEqual(calls,['저장 실패']);
});
