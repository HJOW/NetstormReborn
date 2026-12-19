// 원본 커서 RGBA의 실제 픽셀 전달·핫스폿·DPI 표시·포커스·반납과 상태 복사본을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { createSoftwareCursorExtensions } from '../src/platform/software-cursor.js';
import { createScreenModeExtensions } from '../src/platform/screen-mode.js';

test('소프트웨어 커서는 RGBA를 보존해 최종 층에 한 번 올리고 이동/포커스/반납을 적용한다', () => {
    const draws=[],layers=[];let focus=true;
    const root={style:{cursor:'default'},ownerDocument:{hasFocus:()=>focus,createElement:()=>({style:{},dataset:{},isConnected:true,setAttribute(){},remove(){this.isConnected=false;},getContext:()=>({createImageData:(width,height)=>({data:new Uint8ClampedArray(width*height*4)}),putImageData:(pixels)=>draws.push([...pixels.data])})})},appendChild:(layer)=>layers.push(layer),addEventListener(){},removeEventListener(){}};
    const target={style:{}},cursor={width:2,height:1,hotspotX:1,hotspotY:0,rgba:Uint8ClampedArray.of(255,255,255,255,0,0,0,0)},pointer={clientX:200,clientY:100},layout={scale:1.5},extension=createSoftwareCursorExtensions();
    const present=(enabled=true)=>extension['presentation.cursor']({root,target,cursor,layout,pointer,enabled});
    assert.equal(present(),true);assert.deepEqual(draws,[[255,255,255,255,0,0,0,0]]);assert.equal(layers[0].style.left,'198px');assert.equal(layers[0].style.width,'4px');assert.equal(target.style.cursor,'none');assert.equal(root.style.cursor,'none');
    pointer.clientX=300;present();assert.equal(layers[0].style.left,'298px');assert.equal(draws.length,1);focus=false;present();assert.equal(layers[0].style.visibility,'hidden');
    focus=true;extension['presentation.cursorVisible'](false);present();assert.equal(layers[0].style.visibility,'hidden');extension['presentation.cursorVisible'](true);present();assert.equal(layers[0].style.visibility,'visible');
    assert.equal(present(false),false);assert.equal(layers[0].isConnected,false);assert.equal(root.style.cursor,'default');extension['presentation.disposeCursor']();
});

// 프레임이 커서를 다시 제출하지 않는 장면(로딩·클릭하여 시작·제목)에서도 층이 포인터를 따라가는지 검사한다. (2026-12-20 WB04-E2811)
test('소프트웨어 커서는 다음 제출 없이도 포인터 사건을 따라가고 이탈·숨김·반납을 지킨다', () => {
    const listeners=new Map(),layers=[];
    const root={style:{},ownerDocument:{hasFocus:()=>true,createElement:()=>({style:{},dataset:{},isConnected:true,setAttribute(){},remove(){this.isConnected=false;},getContext:()=>({createImageData:()=>({data:new Uint8ClampedArray(4)}),putImageData(){}})})},appendChild:(layer)=>layers.push(layer),addEventListener:(type,handler)=>listeners.set(type,handler),removeEventListener:(type,handler)=>{if(listeners.get(type)===handler)listeners.delete(type);}};
    const extension=createSoftwareCursorExtensions(),cursor={width:1,height:1,hotspotX:1,hotspotY:1,rgba:Uint8ClampedArray.of(1,2,3,4)};
    extension['presentation.cursor']({root,target:{style:{}},cursor,layout:{scale:2},pointer:{},enabled:true});
    assert.equal(layers[0].style.visibility,'hidden'); // 아직 좌표를 모르면 그리지 않는다.
    listeners.get('pointermove')({clientX:50,clientY:40});assert.deepEqual([layers[0].style.left,layers[0].style.top,layers[0].style.visibility],['48px','38px','visible']);
    listeners.get('pointermove')({clientX:90,clientY:90,isPrimary:false});assert.equal(layers[0].style.left,'48px');
    listeners.get('pointerleave')({});assert.equal(layers[0].style.visibility,'hidden');
    extension['presentation.cursorVisible'](false);listeners.get('pointermove')({clientX:10,clientY:10});assert.equal(layers[0].style.visibility,'hidden'); // Native 제목의 숨김은 이동으로 풀리지 않는다.
    extension['presentation.disposeCursor']();assert.equal(listeners.size,0);
});

test('Native 제목은 하드웨어 커서도 이동 중 숨기고 표시/반납에서 이전 CSS를 복구한다', () => {
    const extension=createSoftwareCursorExtensions(),root={style:{cursor:'default'}},target={style:{cursor:'url(original),default'}},input={root,target,enabled:false}; // 소프트웨어 Canvas가 없는 실제 하드웨어 경로다.
    extension['presentation.cursorVisible'](false);assert.equal(extension['presentation.cursor'](input),true);assert.equal(root.style.cursor,'none');assert.equal(target.style.cursor,'none');
    assert.equal(extension['presentation.cursor'](input),true);extension['presentation.cursorVisible'](true);assert.equal(root.style.cursor,'default');assert.equal(target.style.cursor,'url(original),default');
    extension['presentation.cursorVisible'](false);extension['presentation.cursor'](input);extension['presentation.disposeCursor']();assert.equal(root.style.cursor,'default');assert.equal(target.style.cursor,'url(original),default');assert.equal(extension['presentation.cursor'](input),false);
});

test('화면 모드 복사본은 프레임 조회 때 IPC를 반복하지 않고 알림/전환 성공을 반영한다', async () => {
    let reads=0,changed;const extension=createScreenModeExtensions({screenMode:{read:()=>{reads++;return{flags:138};},onChanged:(callback)=>{changed=callback;},request:async()=>({flags:235})}});
    extension['display.screenMode']().flags=1;assert.equal(extension['display.screenMode']().flags,138);assert.equal(reads,1);
    changed({flags:171});assert.equal(extension['display.screenMode']().flags,171);await extension['display.changeScreenMode']({op:'toggle'});assert.equal(extension['display.screenMode']().flags,235);
});

test('호스트 전체화면 확인은 6개 언어 본문과 원문 15초 복구/확정/취소 명령을 제공한다', () => {
    const extension=createScreenModeExtensions({screenMode:{read:()=>({flags:138}),request:async()=>({flags:235})}});
    for(const language of ['english','korean','japanese','german','french','spanish']) { // 웹 번역 파일을 요구하지 않고 실제 호스트 표시 본문을 검사한다.
        const body=extension['presentation.screenMode']('original','DirectDrawVerify(138)',language);
        assert.notEqual(body,'original');assert.match(body,/\$Timeout=15,ScreenModeAbsChange,\{param\.1\}/u);assert.match(body,/AcceptScreenModeChange,1/u);assert.match(body,/ScreenModeAbsChange,\{param\.1\}/u);
        if(language==='korean')assert.match(body,/화면 모드 변경 확인/u);
    }
    assert.equal(extension['presentation.screenMode']('original','About','korean'),'original');
});
