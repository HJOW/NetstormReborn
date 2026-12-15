// 실제 설정 변경이 Client 시간 감시·자동 재시작 전역을 갱신하는지 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {Netstorm} from '../www/netstorm.js';
import {ARCHIVE_PATH,GameData,SETUP_PATH} from '../www/assets/game-data.js';
import {readData} from './helpers.mjs';

// Config 쓰기는 실제 해석을 다시 실행하고 기한/초기화 비트는 건드리지 않는다.
test('시간 감시 설정은 장기 옵션과 자동 재시작에 반영된다',()=>{
    const app=new Netstorm();app._initializeClientRuntime(false);
    const data=GameData.build({files:new Map([[ARCHIVE_PATH,readData(ARCHIVE_PATH)],[SETUP_PATH,readData(SETUP_PATH)]]),language:'english',onChange:(key,value)=>app._onConfigWrite(key,value)});
    app._gameData=data;const state=app._clientLocal.monitorTime(),restart=app._clientConnectionActivity.autoRestart();state.initialized=4;state.deadline=123.5;
    assert.equal(restart.value,6);data.setInt('monitor',-1);data.setInt('alert',2);
    assert.deepEqual([state.monitor,state.alert,restart.value,state.initialized,state.deadline],[-1,2,1,4,123.5]);
    restart.value=9;data.set('unrelated','x');assert.equal(restart.value,1);
});

// 자산 이전과 설정 누락은 실제 옵션 값을 보존한다.
test('시간 감시 설정의 미준비와 누락 키를 구분한다',()=>{
    const app=new Netstorm();assert.doesNotThrow(()=>app._syncClientMonitorOptions());app._initializeClientRuntime(false);
    const state=app._clientLocal.monitorTime();state.monitor=-4;state.alert=7;state.initialized=8;state.deadline=50;
    app._gameData={readInt:(_key,current)=>({changed:false,value:current})};app._syncClientMonitorOptions();
    assert.deepEqual([state.monitor,state.alert,state.initialized,state.deadline,app._clientConnectionActivity.autoRestart().value],[-4,7,8,50,1]);
});
