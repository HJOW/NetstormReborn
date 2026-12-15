// 실제 공통 앱이 현재 호스트의 배치와 레이블 기록 서비스를 선택하는지 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {Netstorm} from '../../webpj/www/netstorm.js';
import {executeDeveloperDevices} from '../../webpj/www/core/raw-campaign-developer-devices.js';

// 같은 실제 앱의 생산 전 World·커서 효과 설치에 필요한 선택 장치를 제공한다.
function scene(extensions={}) {
    const app=new Netstorm({platform:{extensions}}),display={setExternal:()=>{},setText:()=>{}},cursor={display,setEffects(value){this.effects=value;}};
    const session={localConnectionReady:()=>true,cursor:()=>cursor,gumpFormHost:()=>({})};
    app._campaignWorld={session:()=>session};app._clientGump={setFormHost:()=>{}};app._resources={fonts:{},translate:x=>x};
    app._campaignUserInput={};app._clientInputPoll={};app._clientRenderer={};return{app,cursor};
}

// 실제 커서가 전달한 배치와 개발 명령 레이블을 현재 앱의 확장에 보낸다.
test('같은 앱의 커서와 개발 명령이 선택된 기록 장치에 전달된다',()=>{
    const events=[],s=scene({'cursor.recordDeveloperBuildPlacement':(app,...args)=>events.push(['record',app,...args]),'developer.recordLabel':(app,name)=>events.push(['label',app,name])});
    s.app._prepareCampaignCursor();s.cursor.effects.drop.record(1,'tower',1.25,2.5,3,4);
    assert.equal(executeDeveloperDevices('addLabel abc',{recording:1},s.app._campaignGameplayServices()),true);
    assert.deepEqual(events,[['record',s.app,1,'tower',1.25,2.5,3,4],['label',s.app,'abc']]);
});

// 웹은 기존과 같이 선택된 장치가 없음을 오류로 나타낸다.
test('웹에 선택된 기록 장치가 없으면 기존 오류를 유지한다',()=>{
    const s=scene();s.app._prepareCampaignCursor();assert.throws(()=>s.cursor.effects.drop.record(1,'tower',1,2,0,0),/커서의 실제 건설 기록 장치 미연결/u);
    assert.throws(()=>executeDeveloperDevices('al abc',{recording:1},s.app._campaignGameplayServices()),/개발자 addLabel의 실제 기록 파일 미연결/u);
});
