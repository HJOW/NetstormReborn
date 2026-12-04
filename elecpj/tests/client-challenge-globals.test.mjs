// 실제 CPP 공개 owner가 계산한 전체 CS/좌표·포인터 재사용과 JS의 실제 물리 수명을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {ClientChallengeGlobals} from '../src/network/client-challenge-globals.js';
import {CHALLENGE_BYTES,resetChallengeState,constructChallengeState} from '../src/network/raw-challenge-state.js';

// CPP probe와 같은 독립 외곽 입력만 주며 기대 바이트/좌표는 fixture에서 읽는다.
function scene(mode) {
    const owner=new ClientChallengeGlobals(),geometry=owner.geometry();geometry.grid[0].set([1.25,-2.5]);geometry.ring[0].set([3.5,-4.75]);let calls=0,error=0,other=null;
    if(mode===2){geometry.initialized=7;geometry.width=17;geometry.height=29;geometry.radii.set([11.5,12.5]);geometry.origin.set([13.5,14.5]);}
    try {
        owner.prepare(()=>{calls++;});
        if(mode===1){owner.bytes().fill(0xa5);geometry.grid[3][1]=123.25;geometry.ring[2][0]=-77.5;owner.prepare(()=>{calls++;});}
        if(mode===3){owner.bytes().fill(0xa5);geometry.initialized=0;owner.prepare(()=>{calls++;});}
        if(mode===4){const first=owner.current;owner.current=0;owner.prepare(()=>{calls++;});other=owner.bytes();other.fill(0xa5);geometry.initialized=0;owner.prepare(()=>{calls++;owner.current=first;});}
        if(mode===5){owner.current=99;geometry.initialized=0;owner.prepare(()=>{calls++;});}
    }catch{error=1;}
    return{owner,geometry,calls,error,other};
}
// 실제 float32 저장소의 BYTE를 수치 재계산 없이 읽는다.
function bits(point,index) { return new DataView(point.buffer,point.byteOffset,point.byteLength).getUint32(index*4,true); }

test('CPP CS6사례의 current/진단·전체21328BYTE·최초/재사용 좌표가 float 저장 비트까지 같다',()=>{
    const bytes=fs.readFileSync(new URL('./fixtures/client-challenge-cpp-20261205.tsv',import.meta.url)),metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/client-challenge-cpp-20261205.tsv.json',import.meta.url),'utf8'));assert.equal(createHash('sha256').update(bytes).digest('hex'),metadata.sha256);let current,cases=0;
    for(const line of bytes.toString('utf8').trimEnd().split('\n')) { // 원문 관측 순서와 각 모드의 실제 현재 버퍼를 보존한다.
        const row=line.split('\t');
        if(row[0]==='case'){current?.owner.dispose();current=scene(Number(row[1]));cases++;assert.deepEqual([current.owner.current,current.calls,current.error,current.geometry.initialized,current.geometry.width,current.geometry.height],row.slice(2).map(Number));}
        else if(row[0]==='bytes'||row[0]==='other')assert.equal(Buffer.from(row[0]==='bytes'?current.owner.bytes():current.other).toString('hex'),row[1]);
        else {const point=row[0]==='ring'||row[0]==='grid'?current.geometry[row[0]][Number(row[1])]:current.geometry[row[0]];assert.equal(bits(point,0),Number(row[2]),line+' x');assert.equal(bits(point,1),Number(row[3]),line+' y');}
    }
    current.owner.dispose();assert.equal(cases,6);
});

test('CS의 현재 포인터·전투/참가자 물리는 같은 버퍼이며 새 토큰/Reset/실패 뒤에도 소유권을 보존한다',()=>{
    let allocations=0;const owner=new ClientChallengeGlobals({allocate:(size)=>{allocations++;return new Uint8Array(size).fill(0xa5);}});
    assert.equal(owner.current,0);assert.equal(allocations,0);assert.throws(()=>owner.bytes(),/미등록/u);assert.throws(()=>owner.battle(10),/10기록/u);assert.throws(()=>owner.participant(40),/40기록/u);
    assert.equal(owner.prepare(),true);const first=owner.current,bytes=owner.bytes(),battle=owner.battle(9),participant=owner.participant(39),geometry=owner.geometry();
    assert.equal(bytes.length,CHALLENGE_BYTES);assert.equal(battle.byteOffset-bytes.byteOffset,8+9*292);assert.equal(participant.byteOffset-bytes.byteOffset,0xb70+39*460);assert.equal(battle.buffer,bytes.buffer);assert.equal(participant.buffer,bytes.buffer);
    participant[459]=77;assert.equal(bytes[CHALLENGE_BYTES-1],77);assert.equal(owner.prepare(),true);assert.equal(owner.current,first);assert.equal(owner.bytes(),bytes);assert.equal(participant[459],0);assert.equal(allocations,1);
    owner.current=0;assert.equal(owner.prepare(),true);assert.equal(owner.current,first+1);assert.equal(owner.geometry(),geometry);owner.current=first;assert.equal(owner.bytes(),bytes);
    geometry.initialized=0;bytes[7]=99;assert.throws(()=>owner.prepare(),/진단 장치/u);assert.equal(bytes[7],99);assert.throws(()=>owner.prepare(()=>{throw new Error('진단 실패');}),/진단 실패/u);assert.equal(bytes[7],99);
    owner.dispose();assert.throws(()=>owner.bytes(),/반납/u);assert.throws(()=>owner.current,/반납/u);owner.dispose();
});

test('CS 신규 실제 할당 실패는 현재0/좌표 BSS를 보존하고 같은 owner에서 재시도한다',()=>{
    let fail=true;const owner=new ClientChallengeGlobals({allocate:(size)=>fail?null:new Uint8Array(size)}),geometry=owner.geometry();assert.equal(owner.prepare(),false);assert.equal(owner.current,0);assert.equal(geometry.initialized,0);
    fail=false;assert.equal(owner.prepare(),true);assert.equal(owner.current,1);assert.equal(geometry.initialized,1);owner.dispose();
    const invalid=new ClientChallengeGlobals({allocate:()=>new Uint8Array(4)});assert.throws(()=>invalid.prepare(),/21328BYTE/u);assert.equal(invalid.current,0);assert.equal(invalid.geometry().initialized,0);invalid.dispose();
});

test('CS Reset의 잘못된 실제 폭은 무효과이며 뒤 좌표 장치 실패에서도 이미 지운 기록은 보존한다',()=>{
    const memory=new Uint8Array(CHALLENGE_BYTES+16).fill(0xa5),view=memory.subarray(7,7+CHALLENGE_BYTES);resetChallengeState(view);assert.ok(view.every((value)=>value===0));assert.ok(memory.subarray(0,7).every((value)=>value===0xa5));assert.ok(memory.subarray(7+CHALLENGE_BYTES).every((value)=>value===0xa5));
    const short=new Uint8Array(CHALLENGE_BYTES-1).fill(0xa5);assert.throws(()=>resetChallengeState(short),/21328BYTE/u);assert.ok(short.every((value)=>value===0xa5));view.fill(0xa5);assert.throws(()=>constructChallengeState(view,null));assert.ok(view.every((value)=>value===0));
});

test('자산/ready 전 실제 Client 초기화도 같은 CS BSS를 소유하고 최종 반납·새 세대에서 재사용하지 않는다',async()=>{
    const {Netstorm}=await import('../../webpj/www/netstorm.js'),{createNetworkClientExtensions}=await import('../src/platform/network-client.js'),unused=()=>{throw new Error('선택하지 않은 실제 IO');};
    const extensions=createNetworkClientExtensions({lan:{open:unused},rootServers:{load:unused,save:unused},packetRecord:{open:unused,write:unused,close:unused}}),app=new Netstorm({platform:{kind:'electron',extensions}});
    app._initializeClientRuntime(false);const first=app._clientChallenge;assert.ok(first instanceof ClientChallengeGlobals);assert.equal(first.current,0);assert.equal(first.geometry().initialized,0);assert.equal(app._gameData,null);
    assert.throws(()=>first.bytes(),/미등록/u);extensions['client.dispose'](app);assert.throws(()=>first.current,/반납/u);
    app._initializeClientRuntime(false);assert.notEqual(app._clientChallenge,first);assert.equal(app._clientChallenge.current,0);assert.equal(app._clientChallenge.geometry().initialized,0);extensions['client.dispose'](app);
});
