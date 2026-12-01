// 원본 커서 RGBA의 실제 픽셀 전달·핫스폿·DPI 표시·포커스·반납과 상태 복사본을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { createSoftwareCursorExtensions } from '../src/platform/software-cursor.js';
import { createScreenModeExtensions } from '../src/platform/screen-mode.js';

test('소프트웨어 커서는 RGBA를 보존해 최종 층에 한 번 올리고 이동/포커스/반납을 적용한다', () => {
    const draws=[],layers=[];let focus=true;
    const root={style:{cursor:'default'},ownerDocument:{hasFocus:()=>focus,createElement:()=>({style:{},dataset:{},isConnected:true,setAttribute(){},remove(){this.isConnected=false;},getContext:()=>({createImageData:(width,height)=>({data:new Uint8ClampedArray(width*height*4)}),putImageData:(pixels)=>draws.push([...pixels.data])})})},appendChild:(layer)=>layers.push(layer)};
    const target={style:{}},cursor={width:2,height:1,hotspotX:1,hotspotY:0,rgba:Uint8ClampedArray.of(255,255,255,255,0,0,0,0)},pointer={clientX:200,clientY:100},layout={scale:1.5},extension=createSoftwareCursorExtensions();
    const present=(enabled=true)=>extension['presentation.cursor']({root,target,cursor,layout,pointer,enabled});
    assert.equal(present(),true);assert.deepEqual(draws,[[255,255,255,255,0,0,0,0]]);assert.equal(layers[0].style.left,'198px');assert.equal(layers[0].style.width,'4px');assert.equal(target.style.cursor,'none');assert.equal(root.style.cursor,'none');
    pointer.clientX=300;present();assert.equal(layers[0].style.left,'298px');assert.equal(draws.length,1);focus=false;present();assert.equal(layers[0].style.visibility,'hidden');
    assert.equal(present(false),false);assert.equal(layers[0].isConnected,false);assert.equal(root.style.cursor,'default');extension['presentation.disposeCursor']();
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
