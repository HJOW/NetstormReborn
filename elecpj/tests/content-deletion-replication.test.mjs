// CPP1522의 삭제 억제 계약을 Electron 자체 두 Client의 실제 패킷과 Session 수신으로 검증한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {contentReplicationScene} from './content-replication-support.mjs';

// 두 Pool에서 모두 비어 있는 서버 SID를 입력으로 골라 실제 공장으로 생성한다.
function sharedFree(a,b,first=15000){
    for(let sid=first;sid<a.core.pool.capacity;sid++)if((a.core.pool.slot(sid)[11]&1)&&(b.core.pool.slot(sid)[11]&1))return sid; // 다른 초기 물리의 기존 객체를 덮어쓰지 않는다.
    throw new Error('두 Pool의 공통 빈 SID 소진');
}
// 비정렬 링크 WORD만 읽는다.
const word=(raw,at)=>raw[at]|raw[at+1]<<8;
// 부모의 실제 종속 목록을 읽으며 순환을 성공 상태로 취급하지 않는다.
function dependents(scene,parent){const result=[];let sid=word(scene.core.pool.slot(parent),6);while(sid){assert.ok(!result.includes(sid));result.push(sid);sid=word(scene.core.pool.slot(sid),4);}return result;}

// 지급 억제/부모 생존/소유자와 두 실제 송신 부모를 독립 조합한다.
for(const path of ['world','storage'])for(const paid of [0,1])for(const dead of [false,true])for(const recipient of [1,2]){
    test(`내용물 삭제 ${path} paid${paid} dead${Number(dead)} owner${recipient}`,async(t)=>{
        const a=contentReplicationScene(t,true),b=contentReplicationScene(t,false),parent=sharedFree(a,b),child=sharedFree(a,b,parent+1);
        // 전체 게임 공장의 실제 벌프·내용물 생성자를 요청한다. 소유자/kind/시작 억제만 명시 입력이다.
        for(const scene of [a,b]){scene.core.factory.take(scene.app._gameAssets.typeTable.find('bulf'),parent);scene.core.pool.allocated(parent)[34]=recipient;}
        a.core.factory.take(6,child);a.core.pool.allocated(child)[18]=154;a.core.pool.allocated(child)[20]=0x20;a.core.factory.attachForm(child,parent,0);a.storage.transmission.pop(child,0);
        const content=a.packets.find((packet)=>packet[1]===0x2d);assert.ok(content);assert.equal(content.length,18);b.session.receiveFixedGameplayPacket(0x004327b0,content);
        assert.equal(b.core.pool.slot(child)[22],0);assert.equal(word(b.core.pool.slot(child),16),parent);
        a.core.pool.allocated(child)[22]=paid;
        if(dead)for(const scene of [a,b])scene.core.pool.allocated(parent)[11]|=2; // 부모 dead는 삭제 시작 입력이며 삭제 후 결과를 바꾸지 않는다.
        const baseline=a.core.pool.freeCount,remoteBaseline=b.core.pool.freeCount,chains=[a,b].map((scene)=>dependents(scene,parent));
        a.packets.length=0;a.storage.transmission.state.deletion.sid=child;a.storage.transmission.state.deletion.token=5;
        if(path==='world')a.world.session().world().destroy(child,0x00200000);else a.storage.contentLifetime.destroy(child,0x00200000);
        const deleted=a.packets.filter((packet)=>packet[1]===0x2e);assert.equal(deleted.length,1);assert.equal(deleted[0].length,8);assert.equal(word(deleted[0],4),child);assert.equal(word(deleted[0],6),0x25|(paid?0x4000:0));
        assert.equal(a.storage.transmission.state.deletion.sid,0);b.session.receiveFixedGameplayPacket(0x00433170,deleted[0]);
        const money=1600+(!paid&&!dead?200:0);
        assert.equal(a.session.sp(recipient),money);assert.equal(b.session.sp(recipient),money);assert.equal(a.session.sp(3-recipient),1600);assert.equal(b.session.sp(3-recipient),1600);
        assert.equal(a.core.pool.slot(child)[11],3);assert.equal(b.core.pool.slot(child)[11],1);assert.equal(a.core.pool.freeCount,baseline+1);assert.equal(b.core.pool.freeCount,remoteBaseline);
        for(const [index,scene] of [a,b].entries()){if(dead)assert.equal(word(scene.core.pool.slot(parent),6),chains[index][0]);else assert.deepEqual(dependents(scene,parent),chains[index].filter((sid)=>sid!==child));} // dead 부모는 원문처럼 head를 남기고 살아 있으면 내용물만 제거한다.
        assert.deepEqual(a.sounds,!paid&&!dead?['guy.wav']:[]);assert.deepEqual(b.sounds,!paid&&!dead?['guy.wav']:[]);
    });
}
