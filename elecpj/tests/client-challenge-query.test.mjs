// 실제 CPP 관측45사례의 전체 물리·뷰·진단 순서를 비교한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {clientChallengeQueryCase,viewPosition} from './client-challenge-query-support.mjs';
import {ClientChallengeGlobals} from '../src/network/client-challenge-globals.js';

// 저장된 유한 float32의 실제 비트만 관측하며 기대값을 계산하지 않는다.
function bits(value) { const view=new DataView(new ArrayBuffer(4));view.setFloat32(0,value,true);return view.getUint32(0,true); }
// 빈 입력/미선택 뷰를 실제 BYTE와 구별한다.
function hex(bytes) { return bytes?.length?Buffer.from(bytes).toString('hex'):'-'; }

test('CPP CS 조회45사례의 전체 현재/이전 기록·주소 packet·이름 뷰·진단·투영 저장 비트가 같다',()=>{
    const bytes=fs.readFileSync(new URL('./fixtures/client-challenge-query-cpp-20261205.tsv',import.meta.url)),metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/client-challenge-query-cpp-20261205.tsv.json',import.meta.url),'utf8'));assert.equal(createHash('sha256').update(bytes).digest('hex'),metadata.sha256);let current,name,cases=0;
    try {
        for(const line of bytes.toString('utf8').trimEnd().split('\n')) { // CPP가 작성한 행 순서와 선택된 부분 상태를 그대로 재생한다.
            const row=line.split('\t');
            if(row[0]==='case'){current?.owner.dispose();name=row[1];current=clientChallengeQueryCase(name);cases++;assert.deepEqual([Number(current.failed),current.owner.current,current.result,current.trace?Buffer.from(current.trace).toString('hex'):'-'],[Number(row[2]),Number(row[3]),row[4],row[5]],name);}
            else if(row[0]==='scalars')assert.deepEqual([current.owner.geometryMode,current.owner.zoneGlyphType,current.owner.participantType,current.owner.battleType],row.slice(1).map(Number),name);
            else if(row[0]==='projection'){const p=current.owner.projection(),camera=p.camera;assert.deepEqual([bits(camera.sine),bits(camera.cosine),bits(camera.height),camera.animating,p.calibrated,bits(p.referenceHeight),bits(p.referenceScale)],row.slice(1).map(Number),name);}
            else if(row[0]==='view'){assert.equal(hex(current.view),row[1],name);assert.equal(viewPosition(current.view,current.first,current.other),row[2],name);}
            else assert.equal(hex(row[0]==='bytes'?current.first:current[row[0]]),row[1],name+' '+row[0]);
        }
        assert.equal(cases,45);
    }finally{current?.owner.dispose();}
});

test('현재 투영/스칼라는 CS 재생성·Reset에서도 같은 물리를 유지하고 각 DWORD/float32 폭을 지킨다',()=>{
    const owner=new ClientChallengeGlobals(),projection=owner.projection(),camera=projection.camera;owner.geometryMode=-1;owner.zoneGlyphType=0x100000001;owner.participantType=-2;owner.battleType=19;
    camera.height=1/3;camera.animating=-1;projection.referenceHeight=1/7;projection.referenceScale=-0;projection.calibrated=0x100000002;
    owner.prepare();owner.current=0;owner.prepare();assert.equal(owner.projection(),projection);assert.equal(owner.projection().camera,camera);
    assert.deepEqual([owner.geometryMode,owner.zoneGlyphType,owner.participantType,owner.battleType],[0xffffffff,1,0xfffffffe,19]);assert.equal(camera.height,Math.fround(1/3));assert.equal(camera.animating,0xffffffff);assert.equal(projection.referenceHeight,Math.fround(1/7));assert.equal(Object.is(projection.referenceScale,-0),true);assert.equal(projection.calibrated,2);
    owner.dispose();assert.throws(()=>owner.projection(),/반납/u);assert.throws(()=>owner.geometryMode,/반납/u);
});

test('이름은 실제 원본 기록을 빌리고 비활성 NUL은 CS/owner와 독립인 같은 정적 뷰다',()=>{
    const owner=new ClientChallengeGlobals();owner.prepare();owner.participant(1)[0x64]=1;const active=owner.participantNameBytes(1);assert.equal(active.length,40);assert.equal(active.buffer,owner.bytes().buffer);owner.participant(1)[0x26+39]=77;assert.equal(active[39],77);
    owner.participant(1)[0x64]=0;const empty=owner.participantNameBytes(1);assert.deepEqual([...empty],[0]);assert.notEqual(empty.buffer,owner.bytes().buffer);owner.current=0;owner.prepare();assert.equal(owner.participantNameBytes(1),empty);owner.dispose();
});
