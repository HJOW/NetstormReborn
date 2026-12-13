// 기록된 OS 결과만 공급하고 실제 TCP/MOD 본문이 연결 완료 시점을 판단하는지 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {MessageChannel} from 'node:worker_threads';
import {fileURLToPath} from 'node:url';
import {readCppLanSocketInput} from '../tools/cpp-lan-socket-input.mjs';
import {CppSocketTapeSource} from '../tools/cpp-socket-tape-source.mjs';
import {CppSocketReplayDevices} from '../tools/cpp-socket-replay-devices.mjs';
import {parseCppTimeTape} from '../tools/cpp-time-tape.mjs';
import {LanSocketPort} from '../src/network/lan-socket-port.js';
import {LocalTcpTransport} from '../src/network/local-tcp-transport.js';
import {PacketExecutionLedger} from '../src/network/packet-execution-ledger.js';
import {makeModLanConfig} from '../src/network/mod-lan-config.js';

// 이전 Canonical과 구분한 실제 세 창의 독립 입력이다.
const input=readCppLanSocketInput(fileURLToPath(new URL('./fixtures/cpp-lan-socket-input-e2226/',import.meta.url)));

// 전체 앱 프레임을 건너뛴 재생이 아니라 지정 TCP 함수 구간의 실제 조회 인수만 읽는다.
function timeEvents(bytes){
    let end=0;const segments=parseCppTimeTape(bytes).segments.map(row=>{const start=end+1;end+=row.count*(row.second?2:1);return{...row,start,end};}); // 압축된 수억 호출을 펼치지 않는다.
    return offset=>{let low=0,high=segments.length-1;while(low<=high){const middle=(low+high)>>>1,row=segments[middle];if(offset<row.start)high=middle-1;else if(offset>row.end)low=middle+1;else return(offset-row.start)%2?row.second:row.first;}throw new Error('관측한 TCP 함수의 시각 위치 범위');}; // 지정 실제 위치의 원문 값만 읽는다.
}

test('실제 Host TCP 본문은 준비0을 보존하고854 수락 뒤 두 시각과 미완료 MOD 노드를 유지한다',async t=>{
    const client=input.clients[0],first=client.socketTable.rows[0],accepted=client.socketTable.rows.find(row=>row.op==='accept'),welcome=client.socketTable.rows.find(row=>row.op==='send'&&row.data.startsWith('fffe4e534d4c010002')),battleId=new DataView(welcome.parsed.bytes.buffer,welcome.parsed.bytes.byteOffset).getUint32(16,true),where={frame:first.frame,phase:first.phase,offset:first.offset},eventAt=timeEvents(client.timeTape),source=new CppSocketTapeSource(client.socketTable,()=>where),replay=new CppSocketReplayDevices(source),{port1,port2}=new MessageChannel(),channel=replay.bind(new LanSocketPort(port2)),ledger=new PacketExecutionLedger(),players=new Uint8Array(1620);
    const now=()=>{const event=eventAt(where.offset+1);assert.equal(event.kind,1);where.offset++;return Math.trunc(event.value/1000)>>>0;}; // 현재 TCP 함수/호스트 기한 구간의 기록된 조회만 실행한다.
    const owner=new LocalTcpTransport(players,true,{now,record:()=>{},terminate:()=>{},close:()=>{},release:()=>{},execution:ledger},channel);
    t.after(async()=>{replay.abort();await owner.dispose();channel.dispose();port1.close();}); // 미소비 후반은 완료로 세지 않고 실제 MessagePort만 반납한다.
    owner.setModAdmission({rules:{verifyBattle:false,verifySeed:false,sendEmptyProfile:true},offer:()=>({config:makeModLanConfig([]),battleId,seed:0}),milliseconds:()=>replay.milliseconds()});await owner.listen(input.result.ports[0]);
    for(let frame=71;frame<=accepted.frame;frame++){ // 같은 실행의 최초 실제 수락까지 각 TCP 함수 구간만 독립 대조한다.
        const capture=client.frameTable.rows.find(row=>row.frame===frame&&row.phase===0);Object.assign(where,{frame,phase:0,offset:capture.offset});await owner.pollIoAsync(()=>null,()=>{});now();const beforeInput=client.frameTable.rows.find(row=>row.frame===frame&&row.phase===2);assert.equal(where.offset,beforeInput.offset-1);
        assert.equal(owner.hasConnection(-1),frame===accepted.frame);
    }
    assert.equal(accepted.frame,854);assert.equal(owner.registry.cleanup().pendingCount.value,1);assert.equal(ledger.read().nodes[0].nativeConnect,0n);assert.equal(owner.modAdmissionReady(-1),false);assert.deepEqual(owner.connection(-1).address.subarray(0,16),accepted.parsed.bytes);assert.ok(players.every(value=>value===0));assert.throws(()=>replay.assertComplete(),/미소비/u);
});

test('실제 소켓 테이프는 잘못된 API/위치/인수에서 전진하지 않고 반환 사본을 분리한다',()=>{
    const client=input.clients[1],first=client.socketTable.rows[0],where={frame:first.frame,phase:first.phase,offset:first.offset},source=new CppSocketTapeSource(client.socketTable,()=>where),before=source.progress();
    assert.throws(()=>source.take('recv'),/순서 불일치/u);assert.deepEqual(source.progress(),before);where.offset++;assert.throws(()=>source.take('socket'),/순서 불일치/u);where.offset--;
    assert.throws(()=>source.take('socket',{args:'2,1,0'}),/순서 불일치/u);assert.deepEqual(source.progress(),before);
    const peek=source.peek();peek.op='recv';const row=source.take('socket',{socket:0n,args:'2,1,6',data:'-'});assert.equal(row.op,'socket');assert.equal(source.progress().consumed,1);assert.throws(()=>source.assertComplete(),/미소비/u);
});

test('기록 장치의 명시 중단은 미소비 자료를 완료로 바꾸지 않고 새 IO/미관측 경로를 거부한다',async t=>{
    const client=input.clients[0],first=client.socketTable.rows[0],where={frame:first.frame,phase:first.phase,offset:first.offset},source=new CppSocketTapeSource(client.socketTable,()=>where),replay=new CppSocketReplayDevices(source),{port1,port2}=new MessageChannel(),channel=replay.bind(new LanSocketPort(port2));
    t.after(()=>{replay.abort();channel.dispose();port1.close();}); // 기록 소비와 별도로 실제 MessagePort만 최종 반납한다.
    const device=await channel.listenClient(input.result.ports[0],new Uint8Array(4)),progress=source.progress();assert.equal(device.isOpen(),true);assert.throws(()=>channel.resolveName('not-observed'),/관측에 없는/u);assert.deepEqual(source.progress(),progress);
    replay.abort();assert.equal(device.isOpen(),false);assert.throws(()=>replay.assertComplete(),/중단/u);assert.throws(()=>replay.milliseconds(),/중단/u);await assert.rejects(channel.listenClient(input.result.ports[0],new Uint8Array(4)),/중단/u);assert.deepEqual(source.progress(),progress);
});

for(const [role,readyFrame] of [['peer',73],['remote',72]]){ // 같은 실행의 서로 다른 실제 완료 프레임을 각각 대조한다.
test(`실제 TCP/MOD 본문은 ${role}의 미도착을 유지하고${readyFrame} 응답/ACK 뒤 Native1을 한 번 분배한다`,async t=>{
    const client=input.clients.find(value=>value.role===role),first=client.socketTable.rows[0],where={frame:first.frame,phase:first.phase,offset:first.offset},eventAt=timeEvents(client.timeTape),source=new CppSocketTapeSource(client.socketTable,()=>where),replay=new CppSocketReplayDevices(source),{port1,port2}=new MessageChannel(),channel=replay.bind(new LanSocketPort(port2)),ledger=new PacketExecutionLedger(),queries=[];
    const now=()=>{const event=eventAt(where.offset+1);assert.equal(event.kind,1,'관측된 TCP 구간의 실제 게임 밀리초 조회');where.offset++;queries.push([where.frame,where.offset]);return Math.trunc(event.value/1000)>>>0;}; // 같은 함수 구간의 실제 기록값이며 다른 앱 본문을 실행한 것으로 세지 않는다.
    const owner=new LocalTcpTransport(new Uint8Array(1620),false,{now,record:()=>{},terminate:()=>{},close:()=>{},release:()=>{},execution:ledger},channel);
    t.after(async()=>{replay.abort();await owner.dispose();channel.dispose();port1.close();}); // 접두 검사 정리는 원래 close/전체 재생 완료로 합산하지 않는다.
    owner.setModAdmission({rules:{verifyBattle:false,verifySeed:false,sendEmptyProfile:true},offer:()=>({config:makeModLanConfig([]),battleId:0,seed:0}),milliseconds:()=>replay.milliseconds()});
    assert.equal(await owner.connect('127.0.0.1',input.result.ports[0]),true);assert.equal(queries.length,2);
    for(let frame=71;frame<readyFrame;frame++){ // 실제 C++의 미완료 Poll 구간과 대기실의 두 상태 조회를 같은 위치에서 실행한다.
        const capture=client.frameTable.rows.find(row=>row.frame===frame&&row.phase===0);Object.assign(where,{frame,phase:0,offset:capture.offset});await owner.pollIoAsync(()=>null,()=>{});await owner.statusIoAsync(9,()=>{});await owner.statusIoAsync(9,()=>{});now();
        const beforeInput=client.frameTable.rows.find(row=>row.frame===frame&&row.phase===2);assert.equal(where.offset,beforeInput.offset-1);assert.equal(ledger.read().nodes[0].nativeConnect,0n);assert.equal(owner.modAdmissionReady(9),false);
    }
    const capture=client.frameTable.rows.find(row=>row.frame===readyFrame&&row.phase===0);Object.assign(where,{frame:readyFrame,phase:0,offset:capture.offset});await owner.pollIoAsync(()=>null,()=>{});
    assert.equal(owner.modAdmissionReady(9),true);assert.equal(ledger.read().nodes[0].nativeConnect,1n);assert.equal(source.peek().op,'select');assert.equal(source.peek().frame,readyFrame);assert.throws(()=>replay.assertComplete(),/미소비/u);
});

}
