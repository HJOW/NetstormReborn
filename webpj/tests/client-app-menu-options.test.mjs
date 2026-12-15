// 실제 앱과 설정 계층이 장기 메뉴 DWORD를 같은 값으로 유지하는지 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {Netstorm} from '../www/netstorm.js';
import {ARCHIVE_PATH,GameData,SETUP_PATH} from '../www/assets/game-data.js';
import {readData} from './helpers.mjs';

// 같은 설정의 최초 해석과 이후 쓰기는 현재 Client 상자에 반영한다.
test('메뉴 설정은 현재 tellTips·tipNumber·autoDemo 전역을 갱신한다',()=>{
    const app=new Netstorm();app._initializeClientRuntime(false);
    const data=GameData.build({files:new Map([[ARCHIVE_PATH,readData(ARCHIVE_PATH)],[SETUP_PATH,readData(SETUP_PATH)]]),language:'english',onChange:(key,value)=>app._onConfigWrite(key,value)});
    app._gameData=data;const local=app._clientLocal;
    data.setInt('tellTips',0);data.setInt('tipNumber',0);data.setInt('autoDemo',1);
    assert.deepEqual([local.tellTips().value,local.tipNumber().value,local.autoDemo().value],[0,0,1]);
    data.setInt('tellTips',-1);data.setInt('tipNumber',7);data.setInt('autoDemo',2);
    assert.deepEqual([local.tellTips().value,local.tipNumber().value,local.autoDemo().value],[0xffffffff,7,2]);
    data.set('tipNumber','9',{silent:true});assert.equal(local.tipNumber().value,7);data.set('irrelevant','1');assert.equal(local.tipNumber().value,9);
});

// 아직 자산이 없거나 키가 없으면 실제 저장소와 기본값을 바꾸지 않는다.
test('메뉴 설정은 미준비와 누락 키를 보존한다',()=>{
    const app=new Netstorm();assert.doesNotThrow(()=>app._syncClientMainMenuOptions());app._initializeClientRuntime(false);
    const local=app._clientLocal;local.tellTips().value=0xffffffff;local.tipNumber().value=17;local.autoDemo().value=8;
    app._gameData={readInt:(_key,current)=>({changed:false,value:current})};app._syncClientMainMenuOptions();
    assert.deepEqual([local.tellTips().value,local.tipNumber().value,local.autoDemo().value],[0xffffffff,17,8]);
});
