// 실제 설정과 Client 장기 소유자의 최초 Chat 초기화 수명을 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {Netstorm} from '../www/netstorm.js';
import {ARCHIVE_PATH,GameData,SETUP_PATH} from '../www/assets/game-data.js';
import {readData} from './helpers.mjs';

// 자산 준비 전은 거부하고 같은 장기 Client에서 한 번만 초기화한다.
test('최초 Chat 초기화는 실제 설정과 장기 manager·명령표를 사용한다',()=>{
    const app=new Netstorm();app._initializeClientRuntime(false);
    assert.throws(()=>app._ensureClientChatInitialized(),/설정 수명 누락/u);
    app._gameData=GameData.build({files:new Map([[ARCHIVE_PATH,readData(ARCHIVE_PATH)],[SETUP_PATH,readData(SETUP_PATH)]]),language:'english'});
    const manager=app._clientChatManager,commands=app._clientDotCommands,before=commands.bytes().slice();
    assert.equal(manager.current().value,0);app._ensureClientChatInitialized();const token=manager.current().value;
    assert.notEqual(token,0);assert.notDeepEqual(commands.bytes(),before);assert.equal(app._clientChatInitialized,true);
    const snapshot=commands.bytes().slice(),memory=manager.bytes(token).slice();app._ensureClientChatInitialized();
    assert.equal(manager.current().value,token);assert.deepEqual(commands.bytes(),snapshot);assert.deepEqual(manager.bytes(token),memory);
});
