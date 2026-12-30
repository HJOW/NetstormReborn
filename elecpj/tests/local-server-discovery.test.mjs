// 같은 C++ 검색 몸체의 실제 출력과 JS 부분 쓰기/장치 호출을 비교한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {CrtRandom} from '../../webpj/www/core/random.js';
import {ClientLocalStateGlobals} from '../../webpj/www/core/client-local-state-globals.js';
import {makeLocalServerDiscoveryPacket,announceLocalServer,beginLocalServerDiscovery,startLocalServerSearch,continueLocalServerSearch,startLocalServerSearchAsync,continueLocalServerSearchAsync,receiveLocalServerDiscovery,localServerDiscoveryGlobals} from '../src/network/local-server-discovery.js';
import {localServerPeerAddress,installClientLocalServerDiscovery} from '../src/network/client-local-server-discovery.js';
import {SocketPacketDispatch} from '../src/network/socket-packet-dispatch.js'; // NULL canonical 직접 호출도 같은 제품 분배기로 검사한다.
// 실제 저장소의 IEEE double 비트와 BYTE 순서를 관측한다.
const hex=(bytes)=>Buffer.from(bytes).toString('hex'),bits=(value)=>{const bytes=Buffer.alloc(8);bytes.writeDoubleBE(value);return hex(bytes);};
// 독립 입력 ID는 C++ 관측 도구와 같고 기대 결과는 실행한 TSV에서만 읽는다.
function replay(id) {
    const state=Object.fromEntries(['old','phase','immediate','current','next'].map((name,b)=>[name,Uint32Array.from({length:36},(_,i)=>0x11110000+b*256+i)])),globals={token:0x87654321,searchEnd:101,retryEnd:102},random=new CrtRandom(0xabcdef01),trace=[];let event=0,wall=0,error=0; // 부분 변경을 그대로 출력할 물리다.
    const fail=id>=20&&id<=27?id-20:id>=40&&id<=46?id-39:0,seeds=[12.345,-1.25,0,NaN,Infinity,9223372036854775808/1000,-9223372036854775808/1000,4294967.297]; // ftol 경계와 선택 장치 실패 입력이다.
    // 실제 callback 진입 직전 값을 기록하고 지정한 호출만 실패시킨다.
    const mark=(name,packet=new Uint8Array())=>{trace.push([name,globals.token,random.state,bits(globals.searchEnd),bits(globals.retryEnd),state.current[0],state.immediate[0],state.next[0],hex(packet)].join(':'));if(++event===fail)throw Object.assign(new Error('관측 장치 실패'),{probe:1});};
    const hooks={wall:()=>{mark('wall');return id>=10&&id<=17?seeds[id-10]:100+0.25*wall++;},open:()=>mark('open'),broadcast:(packet)=>{mark('broadcast',packet);if(id===36){globals.token=99;globals.searchEnd=0;globals.retryEnd=0;}},progress:()=>mark('progress'),palette:()=>mark('palette'),serverWindowExists:()=>{mark('exists');return id===33||id===35||id>=40;}}; // 미선택 장치는 호출하지 않는다.
    try {
        if(id<=2)trace.push(hex(makeLocalServerDiscoveryPacket(id===2?0xffffffff:id,id===2?0xffffffff:12345)));
        else if(id===3)announceLocalServer(12345,(packet)=>{mark('announce',packet);packet[8]++;});
        else if(id>=10&&id<=17)beginLocalServerDiscovery(globals,random,hooks);
        else if(id>=20&&id<=27)startLocalServerSearch(state,globals,random,hooks);
        else if(id>=30&&id<=37||id>=40&&id<=46){const mode=id>=40?5:id-30;globals.searchEnd=mode<=1||mode===7?0:99;globals.retryEnd=mode===0||mode===2||mode===3?102:98;continueLocalServerSearch(state,globals,random,hooks);}
        else {const which=id-50;let packet=makeLocalServerDiscoveryPacket(which<4||which===14?0:1,which===0?0x80000000:which===1?0x87654321:which===2?0xffffffff:which===3?0x7fffffff:12345);if(which===8)packet=packet.subarray(0,7);if(which===9)packet=packet.subarray(0,8);if(which===10){const bytes=new Uint8Array(state.current.buffer);bytes.set(packet);packet=bytes.subarray(0,12);}const receive={wall:hooks.wall,peerAddress:(sender)=>{mark('peer'+sender);if(which===11)throw Object.assign(new Error('peer 실패'),{probe:1});return which===5?'A'.repeat(135):which===6?'A'.repeat(136):which===7?'a\0b':'127.0.0.1:45678';},processState:()=>{mark('run');if(which===12)throw Object.assign(new Error('Run 실패'),{probe:1});}};if(which===15)receive.processState=null;receiveLocalServerDiscovery(state,globals,0xffffffff,packet,receive);}
    }catch(cause){error=cause.probe??(cause instanceof RangeError?2:3);}
    return[id,error,globals.token,random.state,bits(globals.searchEnd),bits(globals.retryEnd),hex(new Uint8Array(state.current.buffer)),hex(new Uint8Array(state.immediate.buffer)),hex(new Uint8Array(state.next.buffer)),wall,trace.join(';')].join('\t');
}

test('복원 C++ 실측51행의 시드·현재144BYTE·별도 두 기한·선택 실패 순서와 일치한다',()=>{
    const raw=fs.readFileSync(new URL('./fixtures/local-discovery-cpp-20261204.tsv',import.meta.url)),meta=JSON.parse(fs.readFileSync(new URL('./fixtures/local-discovery-cpp-20261204.tsv.json',import.meta.url),'utf8')),rows=raw.toString('utf8').trimEnd().split('\n');assert.equal(createHash('sha256').update(raw).digest('hex'),meta.sha256);assert.equal(rows.length,51);for(const row of rows)assert.equal(replay(Number(row.split('\t')[0])),row); // 원문 결과를 행마다 독립 대조한다.
});

test('현재 Client 토큰/두 타이머만 빌리며 검색 전역이나 State를 새로 초기화하지 않는다',()=>{
    const local=new ClientLocalStateGlobals(),g=localServerDiscoveryGlobals(local);g.token=0xffffffff;g.searchEnd=-0;g.retryEnd=1.25;assert.equal(local.localServerToken().value,0xffffffff);assert.ok(Object.is(local.localServerSearchEnd().value,-0));assert.equal(local.localServerRetryEnd().value,1.25);local.localServerToken().value=37;assert.equal(g.token,37);assert.throws(()=>localServerDiscoveryGlobals({}),/실제/u);
});

test('현재20BYTE 주소의 wildcard·IPv4·원본 source port를 유지하며 SPX만 거부한다',()=>{
    const address=new Uint8Array(20);address[0]=2;address[2]=0xab;address[3]=0xcd;assert.equal(localServerPeerAddress(address),'*:43981');address.set([192,168,0,94],4);assert.equal(localServerPeerAddress(address),'192.168.0.94:43981');address[0]=6;assert.throws(()=>localServerPeerAddress(address),/SPX/u);assert.throws(()=>localServerPeerAddress(address.subarray(1)),/20BYTE/u);
});

test('66h NULL canonical은 경쟁 분기에 주소/UI를 요구하지 않고 공지에서 현재36 뒤 실제 주소만 선택한다',()=>{
    const local=new ClientLocalStateGlobals(),dispatch=new SocketPacketDispatch({now:()=>0,record:()=>{},terminate:()=>{},close:()=>{},release:()=>{}}),client={localStateGlobals:()=>local,wallSeconds:()=>17,connectionGlobals:()=>{throw new Error('현재 주소 장치 미연결');},menu:()=>{throw new Error('미선택 UI 조회');}};installClientLocalServerDiscovery(client,dispatch);dispatch.invokeDirect(0x66,0xffffffff,null,makeLocalServerDiscoveryPacket(0,0x80000000));assert.equal(local.localServerSearchEnd().value,29);assert.equal(local.state().current[0],0);assert.throws(()=>dispatch.invokeDirect(0x66,0xffffffff,null,makeLocalServerDiscoveryPacket(1,12345)),/현재 주소 장치 미연결/u);assert.equal(local.state().current[0],36);assert.equal(local.state().current[12],0);
});

test('비동기 검색은 open과 송신 완료마다 현재 수명을 검사하고 완료 전 즉시35를 쓰지 않는다',async()=>{
    const state={immediate:new Uint32Array(36),next:new Uint32Array(36)},globals={token:0,searchEnd:0,retryEnd:0},random=new CrtRandom(1),events=[];let open,send;
    const opening=new Promise((resolve)=>{open=resolve;}),sending=new Promise((resolve)=>{send=resolve;}),hooks={progress:()=>events.push('progress'),open:()=>{events.push('open');return opening;},wall:()=>100,broadcast:(packet)=>{events.push('broadcast');assert.deepEqual(packet,makeLocalServerDiscoveryPacket(0,globals.token));return sending;},palette:()=>events.push('palette')};
    const pending=startLocalServerSearchAsync(state,globals,random,hooks,()=>events.push('current'));assert.deepEqual(events,['progress','open']);assert.equal(state.immediate[0],0);
    open();await new Promise(setImmediate);assert.deepEqual(events,['progress','open','current','broadcast']);assert.equal(state.immediate[0],0);
    send();await pending;assert.deepEqual(events,['progress','open','current','broadcast','current','palette']);assert.equal(state.immediate[0],35);assert.equal(globals.searchEnd,105);assert.ok(globals.retryEnd>=100.5&&globals.retryEnd<100.6);
});

test('비동기 검색의 소유자 교체와 실패는 나중 상태 쓰기를 거부한다',async()=>{
    const state={immediate:new Uint32Array(36),next:new Uint32Array(36)},globals={token:7,searchEnd:0,retryEnd:0},random=new CrtRandom(1);let release;
    const wait=new Promise((resolve)=>{release=resolve;}),pending=startLocalServerSearchAsync(state,globals,random,{progress:()=>{},open:()=>wait},()=>{throw new Error('현재 교체');});release();await assert.rejects(pending,/현재 교체/u);assert.equal(globals.token,7);assert.equal(state.immediate[0],0);
    globals.searchEnd=1;globals.retryEnd=10;await assert.rejects(continueLocalServerSearchAsync(state,globals,random,{wall:()=>5,serverWindowExists:async()=>{throw new Error('실제 조회 실패');}},()=>{}),/실제 조회 실패/u);assert.equal(globals.searchEnd,0);assert.equal(state.immediate[0],0);assert.equal(state.next[0],0);
});

test('비동기 만료 조회는 실제 응답에 따라 다음35와 즉시37을 결정한다',async()=>{
    for(const exists of [false,true]){ // 서버 존재의 두 결과 모두 같은 기한/상태 물리를 검사한다.
        const state={immediate:new Uint32Array(36),next:new Uint32Array(36)},globals={token:7,searchEnd:1,retryEnd:10},random=new CrtRandom(1),events=[];
        await continueLocalServerSearchAsync(state,globals,random,{wall:()=>5,serverWindowExists:async()=>exists},()=>events.push('current'));assert.deepEqual(events,['current']);assert.equal(state.next[0],35);assert.equal(state.immediate[0],exists?0:37);assert.equal(globals.searchEnd,exists?9:0);
    }
});

// 60프레임/초의 가짜 벽 시계로 검색34/35를 끝까지 돌려 재송신 횟수·간격·만료를 직접 센다. (2026-12-22 EL-9-35: 재송신 횟수의 직접 계수)
function runSearchFrames({serverWindow=false,seconds=14}={}){
    const state=Object.fromEntries(['old','phase','immediate','current','next'].map((name)=>[name,new Uint32Array(36)])),globals={token:0,searchEnd:0,retryEnd:0},random=new CrtRandom(0xabcdef01);
    let wall=1000,broadcasts=[],expiries=[],windowChecks=0;
    const hooks={wall:()=>wall,open:()=>{},progress:()=>{},palette:()=>{},broadcast:(packet)=>broadcasts.push({at:wall,hex:hex(packet)}),serverWindowExists:()=>{windowChecks++;return serverWindow;}};
    startLocalServerSearch(state,globals,random,hooks);
    // 60fps로 지정 초만큼 서버 검색을 진행하며 State 37(만료)이 되면 시각을 기록하고 멈춘다.
    for(let frame=0;frame<seconds*60;frame++){wall+=1/60;state.immediate[0]=0;continueLocalServerSearch(state,globals,random,hooks);if(state.immediate[0]===37){expiries.push(wall);break;}}
    return{broadcasts,expiries,windowChecks,searchEnd:globals.searchEnd,start:1000};
}

test('서버가 없으면 첫 송신 뒤 0.5~0.6초 간격으로 재송신하고 5초에 State37로 만료한다',()=>{
    const result=runSearchFrames();
    assert.equal(result.expiries.length,1);assert.ok(Math.abs(result.expiries[0]-(result.start+5))<=1/60+1e-9,'만료는 시작 5초(한 프레임 이내)');
    assert.ok(result.broadcasts.length>=9&&result.broadcasts.length<=11,'5초 동안 첫 송신 포함 약 9~11회: '+result.broadcasts.length);
    assert.equal(new Set(result.broadcasts.map(row=>row.hex)).size,1); // 같은 토큰의 같은 패킷만 반복한다.
    // 연속한 송신 사이의 간격이 0.5~0.6초(프레임 오차 포함)인지 확인한다.
    for(let index=1;index<result.broadcasts.length;index++){const gap=result.broadcasts[index].at-result.broadcasts[index-1].at;assert.ok(gap>=0.5-1e-9&&gap<=0.6+1/60+1e-9,'재송신 간격 '+gap);}
    assert.equal(result.windowChecks,1);
});

test('서버 창이 이미 있으면 만료 때 37로 가지 않고 4초 더 검색한다',()=>{
    const result=runSearchFrames({serverWindow:true,seconds:5.5});
    assert.equal(result.expiries.length,0);assert.equal(result.windowChecks,1);assert.ok(result.searchEnd>result.start+5,'검색 기한 4초 연장');
    assert.ok(result.broadcasts.length>=10,'만료 뒤에도 재송신은 계속');
});
