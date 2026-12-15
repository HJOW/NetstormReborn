// 현재 World 이름과 별도 메뉴 사본의 반납·교체 수명을 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {Netstorm} from '../www/netstorm.js';
import {retireNetstormStateWorld} from '../www/core/netstorm-state-world.js';
import {ARCHIVE_PATH,GameData,SETUP_PATH} from '../www/assets/game-data.js';
import {readData} from './helpers.mjs';

// 현재 실제 Client의 이름 배열을 NUL 종료 원문으로 채운다.
function writeName(app, text) {
    const bytes=app._clientSubscriber.handle();bytes.fill(0);bytes.set(Buffer.from(text,'ascii'));
}

// 현재 World 반납 위치에서 같은 이름을 복사하고 이후 별도 배열로 보존한다.
test('World 이름은 반납 뒤 별도 메뉴 사본으로 유지된다',()=>{
    const app=new Netstorm();app._initializeClientRuntime(false);app._clientGump={releaseFormHost(){}};
    assert.equal(app._currentClientChatName(),'');writeName(app,'World');assert.equal(app._currentClientChatName(),'');
    let disposed=false;const session={connectionCallbackActive:()=>false,retireRecovery:()=>writeName(app,'Final')};
    app._campaignWorld={session:()=>session,dispose:()=>{disposed=true;}};
    assert.equal(app._currentClientChatName(),'World');retireNetstormStateWorld(app);
    assert.equal(disposed,true);assert.equal(app._currentClientChatName(),'Final');
    writeName(app,'Other');assert.equal(app._currentClientChatName(),'Final');
    app._campaignWorld={session:()=>session,dispose(){}};assert.equal(app._currentClientChatName(),'Other');
});

// 패킷 콜백이 끝나지 않은 World는 이름 사본을 갱신하거나 반납하지 않는다.
test('콜백 중인 World의 이름 사본은 반납 거부 시 그대로다',()=>{
    const app=new Netstorm();app._initializeClientRuntime(false);app._clientMapUserName.set(Buffer.from('Old'));
    writeName(app,'New');app._campaignWorld={session:()=>({connectionCallbackActive:()=>true})};
    assert.throws(()=>retireNetstormStateWorld(app),/World 수명 오류/u);
    assert.equal(Buffer.from(app._clientMapUserName).subarray(0,3).toString(),'Old');
});

// 활성 옵션의 최초 기한은 같은 현재 벽시각으로 예약하며 만료 전에는 송신하지 않는다.
test('활성 시간 감시는 기한 전에는 Chat을 제출하지 않는다',()=>{
    const app=new Netstorm();app._initializeClientRuntime(false);const monitor=app._clientLocal.monitorTime();monitor.monitor=1;
    let reads=0;app._gameClock={wallSeconds:()=>{reads+=1;return 100;}};app._runClientMonitorFrame();
    assert.equal(monitor.initialized,1);assert.equal(monitor.deadline,280);assert.equal(reads,2);
});

// alert만 켜도 원본 관문은 같은 180초 기한을 예약한다.
test('alert만 켠 시간 감시도 실제 기한을 예약한다',()=>{
    const app=new Netstorm();app._initializeClientRuntime(false);const monitor=app._clientLocal.monitorTime();monitor.alert=-1;
    app._gameClock={wallSeconds:()=>42};app._runClientMonitorFrame();assert.equal(monitor.deadline,222);
});

// 비활성 감시도 실제 프레임에서 guard를 켜되 시계나 Chat에 도달하지 않는다.
test('비활성 시간 감시는 첫 프레임에 guard를 초기화한다',()=>{
    const app=new Netstorm();app._initializeClientRuntime(false);
    app._gameClock={wallSeconds(){throw new Error('비활성 감시 시계 접근');}};
    app._runClientMonitorFrame();assert.equal(app._clientLocal.monitorTime().initialized,1);
    assert.equal(app._clientLocal.monitorTime().deadline,0);
});

// 실제 주변음 프레임이 공유 바람 뒤 장기 감시 초기화를 수행한다.
test('주변음 프레임은 바람을 갱신하고 감시를 초기화한다',()=>{
    const app=new Netstorm();app._initializeClientRuntime(false);let wind=0;
    app._gameClock={wallSeconds:()=>100};app._surfaceStorage={updateAmbientWind:()=>{wind+=1;}};
    app._runAmbientFrame();assert.equal(wind,1);assert.equal(app._clientLocal.monitorTime().initialized,1);
});

// 현재 실제 Chat manager의 임시 서식을 사용하고 메뉴의 로컬 수신까지 전달한다.
test('메뉴 시간 감시는 현재 이름과 일반 Chat 제출을 사용한다',()=>{
    const app=new Netstorm();app._initializeClientRuntime(false);
    app._gameData=GameData.build({files:new Map([[ARCHIVE_PATH,readData(ARCHIVE_PATH)],[SETUP_PATH,readData(SETUP_PATH)]]),language:'english'});
    app._resources={translate:(text)=>text};app._surfaceStorage={ownerMode:{fort:false,battle:false,challenge:false}};
    app._ensureClientChatInitialized();app._clientMapUserName.set(Buffer.from('Menu Name','ascii'));
    const monitor=app._clientLocal.monitorTime();monitor.initialized=1;monitor.monitor=1;monitor.deadline=1;
    app._gameClock={wallSeconds:()=>100};const received=[];app._receiveCampaignChat=(bytes)=>received.push(bytes.slice());
    const before=app._clientChatManager.bytes(app._clientChatManager.current().value).slice(),old=console.info;console.info=()=>{};
    try {app._runClientMonitorFrame();} finally {console.info=old;}
    assert.equal(received.length,1);assert.equal(monitor.deadline,280);
    assert.deepEqual(app._clientChatManager.bytes(app._clientChatManager.current().value).subarray(20,80),before.subarray(20,80));
    assert.ok(Buffer.from(received[0]).includes(Buffer.from('Menu Name')));
});

// 활성 World는 실제 Session 송신을 호출하며 메뉴 사본이 아니라 현재 이름을 쓴다.
test('World 시간 감시는 현재 Session 송신과 이름을 사용한다',()=>{
    const app=new Netstorm();app._initializeClientRuntime(false);
    app._gameData=GameData.build({files:new Map([[ARCHIVE_PATH,readData(ARCHIVE_PATH)],[SETUP_PATH,readData(SETUP_PATH)]]),language:'english'});
    app._resources={translate:(text)=>text};app._surfaceStorage={ownerMode:{fort:false,battle:true,challenge:false}};
    app._ensureClientChatInitialized();writeName(app,'Battle Name');const sent=[];
    app._campaignWorld={session:()=>({sendMutableLocalPacket:(target,bytes)=>sent.push({target,bytes:bytes.slice()})})};
    const monitor=app._clientLocal.monitorTime();monitor.initialized=1;monitor.monitor=1;monitor.deadline=1;
    app._gameClock={wallSeconds:()=>100};app._runClientMonitorFrame();
    assert.equal(sent.length,1);assert.equal(sent[0].target,9);assert.ok(Buffer.from(sent[0].bytes).includes(Buffer.from('Battle Name')));
    assert.equal(monitor.deadline,280);
});

// 일반 송신 실패는 원본처럼 임시 서식과 기존 기한을 남기고 호출자에게 전달한다.
test('시간 감시 송신 오류는 원래 예외와 임시 서식을 보존한다',()=>{
    const app=new Netstorm();app._initializeClientRuntime(false);
    app._gameData=GameData.build({files:new Map([[ARCHIVE_PATH,readData(ARCHIVE_PATH)],[SETUP_PATH,readData(SETUP_PATH)]]),language:'english'});
    app._gameData.set('monitorFormat','Unique');app._resources={translate:(text)=>text};app._surfaceStorage={ownerMode:{fort:false,battle:true,challenge:false}};
    app._ensureClientChatInitialized();writeName(app,'Name');const failure=new Error('송신 실패');
    app._campaignWorld={session:()=>({sendMutableLocalPacket:()=>{throw failure;}})};
    const monitor=app._clientLocal.monitorTime();monitor.initialized=1;monitor.monitor=1;monitor.deadline=1;app._gameClock={wallSeconds:()=>100};
    assert.throws(()=>app._runClientMonitorFrame(),error=>error===failure);assert.equal(monitor.deadline,1);
    assert.equal(Buffer.from(app._clientChatManager.bytes(app._clientChatManager.current().value).subarray(20,26)).toString(),'Unique');
});
