// 실제 CPP 지연 관측과 같은 입력을 실행하고 고정 F/최초 세대/난수·주소·FIFO 수명을 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {PacketConnection} from '../../webpj/www/core/raw-packet-dispatch.js';
import {PacketExecutionLedger,PacketExecutionMark} from '../src/network/packet-execution-ledger.js';
import {SocketPacketDispatch} from '../src/network/socket-packet-dispatch.js';
import {PacketDelayGlobals,RawPacketDelayQueue,preparePacketDelay} from '../src/network/raw-packet-delay.js';
// 시계/난수는 명시 검사 입력이며 제품 큐는 실제 선택된 장치만 소비한다.
function scene() { const state={wall:0,draws:0,walls:0},globals=new PacketDelayGlobals(),ledger=new PacketExecutionLedger(),connection=new PacketConnection({sender:2,execution:new PacketExecutionMark(ledger,ledger.open(7,'game',true,true))}),dispatch=new SocketPacketDispatch({now:()=>1,record:()=>{},terminate:()=>{},close:()=>{},release:()=>{},execution:ledger});connection.address[0]=42;globals.wall=()=>{state.walls++;return state.wall;};globals.random=()=>{state.draws++;return 0;};preparePacketDelay(connection,globals);return{state,globals,ledger,connection,dispatch}; }
// 실제 BYTE 헤더와 선택 payload 번호를 명시 검사 입력으로 만든다.
function packet(value=null) { return value===null?Uint8Array.of(1,0x27,4,0):Uint8Array.of(1,0x27,6,0,value&255,value>>>8); }

// 실제 상태 완료만 외부에서 지연하고 FIFO 확정/주소/깊이는 제품 몸체가 실행한다.
function deferred() { let resolve,reject;const promise=new Promise((yes,no)=>{resolve=yes;reject=no;});return{promise,resolve,reject}; }

// 집합 안의 세 실제 수신기는 한 지연을 공유하며 빈 heartbeat의0도 뒤 예약에 전달된다.
test('집합 프레임은 첫 지연을 공유하고 같은 strict 기한에 세 고정 F를 FIFO로 배송한다',()=>{
    for(const heartbeat of [false,true]) { // 수신기가 있는 첫 패킷과 NULL 수신기 선행의 두 원문 경로다.
        const s=scene(),seen=[],directions=[],random=[0,37,5,8];let next=0;
        s.globals.random=()=>{s.state.draws++;assert.ok(next<random.length);return random[next++];};
        s.dispatch.registerCanonicalDirect(0x27,0x49cb50,(_sender,_node,bytes)=>seen.push(bytes[4]));
        s.dispatch.observePacket(0x27,(_bytes,sending)=>directions.push(sending));
        const packets=[...(heartbeat?[Uint8Array.of(0,6,4,0)]:[]),packet(1),packet(2),packet(3)],length=4+packets.reduce((size,bytes)=>size+bytes.length,0),frame=new Uint8Array(length); // 실제 외부4헤더와 연속 내부 선언 길이를 작성한다.
        frame.set([1,4,length&255,length>>>8]);let at=4;
        for(const bytes of packets){frame.set(bytes,at);at+=bytes.length;} // 현재 내부 순서와 mutable frame을 보존한다.
        assert.equal(s.dispatch.dispatchFrame(s.connection,frame),true);
        assert.equal(s.state.draws,heartbeat?3:4);assert.equal(s.connection.delayQueue.pending(),3);assert.deepEqual(seen,[]);
        assert.deepEqual(directions,[0,1,0,1,0,1]);s.state.wall=heartbeat?0:0.037;
        assert.equal(s.connection.delayQueue.pump(s.connection),0);s.state.wall+=0.001;
        assert.equal(s.connection.delayQueue.pump(s.connection),3);assert.deepEqual(seen,[1,2,3]);assert.equal(s.connection.delayQueue.pending(),0);
    }
});

test('비동기 FIFO는 실제 Run 완료 전 다음 F를 막고 같은 주소/depth·선두를 유지한다',async()=>{
    const s=scene(),task=deferred(),seen=[];let pending=null;
    s.dispatch.registerCanonicalDirect(0x27,0x49cb50,(_sender,node,bytes)=>{seen.push(bytes[4]);if(bytes[4]===1)pending=task.promise;assert.equal(node.depth,1);});
    s.dispatch.deliverReceiver(0x27,s.connection,packet(1),0);s.connection.address[0]=99;s.dispatch.deliverReceiver(0x27,s.connection,packet(2),0);s.connection.address[0]=111;s.state.wall=1;
    const pumping=s.connection.delayQueue.pumpAsync(s.connection,()=>pending,()=>{});
    assert.deepEqual(seen,[1]);assert.equal(s.connection.address[0],42);assert.equal(s.connection.depth,1);assert.equal(s.connection.delayQueue.pending(),2);
    assert.throws(()=>s.connection.delayQueue.pump(s.connection),/진행 중/u);assert.throws(()=>s.connection.delayQueue.dispose(),/복귀 전/u);
    pending=null;task.resolve();assert.equal(await pumping,2);assert.deepEqual(seen,[1,2]);assert.equal(s.connection.depth,0);assert.equal(s.connection.address[0],111);assert.equal(s.connection.delayQueue.pending(),0);
});

test('비동기 FIFO의 거절/owner 교체는 선두 재시도와 주소/depth 복구를 보존한다',async()=>{
    // 실패의 원인이 실제 부모 또는 현재 owner인지 각각 구분한다.
    for(const ownerFailure of [false,true]) {
        const s=scene(),task=deferred(),stop=new Error('실제 배송 실패');let pending=task.promise,live=true,calls=0;
        s.dispatch.registerCanonicalDirect(0x27,0x49cb50,()=>{calls++;});s.dispatch.deliverReceiver(0x27,s.connection,packet(),0);s.connection.address[0]=99;s.state.wall=1;
        const pumping=s.connection.delayQueue.pumpAsync(s.connection,()=>pending,()=>{if(!live)throw stop;});
        if(ownerFailure){live=false;task.resolve();}else task.reject(stop);
        await assert.rejects(pumping,(error)=>error===stop);assert.equal(s.connection.depth,0);assert.equal(s.connection.address[0],99);assert.equal(s.connection.delayQueue.pending(),1);
        live=true;pending=null;assert.equal(await s.connection.delayQueue.pumpAsync(s.connection,()=>null,()=>{}),1);assert.equal(calls,2);
    }
});

test('비동기 배송 owner 검사 자체의 Promise는 물리/난수/선두 접근 전에 거부한다',async()=>{
    const s=scene(),before=[s.state.draws,s.state.walls,s.connection.depth];
    await assert.rejects(s.connection.delayQueue.pumpAsync(s.connection,()=>null,async()=>{}),/동기/u);
    assert.deepEqual([s.state.draws,s.state.walls,s.connection.depth],before);assert.equal(s.connection.delayQueue.pump(s.connection),0);
});

test('CPP8관측: signed bucket·두 난수·strict deadline/FIFO·F/주소/세대·예외 재시도·감긴 callback Grow가 같다',async()=>{
    // 같은 CPP8행을 동기/비동기 두 공개 진입점으로 각각 재생한다.
    for(const asynchronous of [false,true]) {
    const pump=async(queue,connection)=>asynchronous?queue.pumpAsync(connection,()=>null,()=>{}):queue.pump(connection);
    const raw=fs.readFileSync(new URL('./fixtures/packet-delay-cpp-20261204.tsv',import.meta.url)),metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/packet-delay-cpp-20261204.tsv.json',import.meta.url),'utf8')),rows=raw.toString('utf8').trimEnd().split(/\r?\n/u).map((line)=>line.split('\t'));assert.equal(rows.length,8);assert.equal(createHash('sha256').update(raw).digest('hex'),metadata.sha256);
    for(let lag=0;lag<4;lag++){const s=scene(),values=[0,1,4,5,15,16,27,28,0x80000000,0xffffffff],delays=[];s.globals.selectLag(lag);const queue=new RawPacketDelayQueue(s.globals);let index=0;s.globals.random=()=>s.state.draws++%2?137:values[index++];s.dispatch.registerCanonicalDirect(0x27,0x49cb50,()=>{});for(const value of values){void value;delays.push(queue.enqueue(s.connection,s.dispatch.snapshotReceiver(0x27),s.dispatch,packet(),-1,0x27));}assert.deepEqual(['lag',String(lag),delays.join(',')+',',String(s.state.draws),String(s.state.walls)],rows[lag]);} // 각 원문 분포의 양수 경계/음수 signed 입력을 같은 순서로 소비한다.
    {
        const s=scene(),seen=[];let observers=0;s.dispatch.registerCanonicalDirect(0x27,0x49cb50,(sender,node,bytes)=>seen.push(`${sender}:${bytes[1]}:${node.address[0]}:${node.depth};`));s.dispatch.observePacket(0x27,(bytes,sending)=>{assert.equal(sending,1);observers++;bytes[1]=0x63;if(observers===1){s.connection.sender=8;s.connection.address[0]=99;s.connection.execution=new PacketExecutionMark(s.ledger,s.ledger.open(8));}});s.state.wall=1;const a=s.dispatch.deliverReceiver(0x27,s.connection,packet(),500),b=s.dispatch.deliverReceiver(0x27,s.connection,packet(),0);s.connection.address[0]=111;s.connection.sender=9;s.dispatch.registerCanonicalDirect(0x27,0x49d000,()=>{throw new Error('wrong G');});s.state.wall=1.5;const equal=(await pump(s.connection.delayQueue,s.connection));s.state.wall=1.5001;const after=(await pump(s.connection.delayQueue,s.connection)),nodes=s.ledger.read().nodes;assert.deepEqual(['flow',[a,b,equal,after].join(','),seen.join(''),[s.connection.address[0],s.connection.depth,s.state.draws,s.state.walls,observers].join(','),[nodes[0].queued,nodes[0].dispatched,nodes[1].queued,nodes[1].dispatched].join(',')],rows[4]);assert.equal(nodes[0].queuedByType[0x27],1n);assert.equal(nodes[0].dispatchedByType[0x63],0n);assert.equal(nodes[0].lastDispatchedEntry,0x49cb50);assert.equal(s.connection.delayQueue.pending(),0);
    }
    {
        const s=scene();let calls=0;s.dispatch.registerCanonicalDirect(0x27,0x49cb50,(sender,node)=>{assert.equal(node.address[0],42);assert.equal(node.depth,1);if(++calls===1)throw new Error('first');});const delay=s.dispatch.deliverReceiver(0x27,s.connection,packet());s.connection.address[0]=99;s.state.wall=1;await assert.rejects(()=>pump(s.connection.delayQueue,s.connection),/first/u);const depth=s.connection.depth,address=s.connection.address[0];assert.equal(s.connection.delayQueue.pending(),1);const result=(await pump(s.connection.delayQueue,s.connection)),node=s.ledger.read().nodes[0];assert.deepEqual(['retry',[delay,1,result,calls].join(','),[address,depth,s.connection.address[0],s.connection.depth].join(','),[s.state.draws,s.state.walls,node.queued,node.dispatched].join(',')],rows[5]);
    }
    {
        const s=scene(),seen=[];let expanded=false;const enqueue=(value)=>s.dispatch.deliverReceiver(0x27,s.connection,packet(value),0);s.dispatch.registerCanonicalDirect(0x27,0x49cb50,(sender,node,bytes)=>{const value=bytes[4]|bytes[5]<<8;seen.push(value);if(value===59)node.flags|=0x40;if(value===60&&!expanded){expanded=true;for(let next=90;next<240;next++)enqueue(next);}});for(let value=0;value<90;value++)enqueue(value);s.state.wall=1;const first=(await pump(s.connection.delayQueue,s.connection));s.connection.flags&=~0x40;const second=(await pump(s.connection.delayQueue,s.connection));s.state.wall=2;const third=(await pump(s.connection.delayQueue,s.connection));assert.deepEqual(['grow',[first,second,third].join(','),[s.state.draws,s.state.walls,s.connection.depth].join(','),seen.join(',')+','],rows[6]);assert.deepEqual(seen,Array.from({length:240},(value,index)=>index)); // callback에서 게시한150개의 전체 순서도 검증한다.
    }
    {
        const s=scene();let size=99;s.dispatch.registerCanonicalDirect(0x27,0x49cb50,(sender,node,bytes)=>{size=bytes.length;});const delay=s.dispatch.deliverReceiver(0x27,s.connection,Uint8Array.of(1,0x27,2,0),0);s.state.wall=1;const result=(await pump(s.connection.delayQueue,s.connection));assert.deepEqual(['short',[delay,result,size].join(','),[s.state.draws,s.state.walls].join(',')],rows[7]);
    }
    }
});

test('설치 당시 분포는 lag 변경/기본 복원/장치 인계 뒤에도 유지되고 빈 분포는 새 큐만 막는다',()=>{
    const s=scene(),original=s.connection.delayQueue;s.dispatch.registerCanonicalDirect(0x27,0x49cb50,()=>{});s.globals.random=()=>{s.state.draws++;return s.state.draws%2?1:7;};s.globals.selectLag(1);assert.equal(original.enqueue(s.connection,s.dispatch.snapshotReceiver(0x27),s.dispatch,packet()),7);const later=new RawPacketDelayQueue(s.globals);assert.equal(later.enqueue(s.connection,s.dispatch.snapshotReceiver(0x27),s.dispatch,packet()),107);s.globals.selectLag(99);assert.equal(new RawPacketDelayQueue(s.globals).enqueue(s.connection,s.dispatch.snapshotReceiver(0x27),s.dispatch,packet()),107);s.globals.resetDefault();assert.equal(new RawPacketDelayQueue(s.globals).enqueue(s.connection,s.dispatch.snapshotReceiver(0x27),s.dispatch,packet()),7);assert.equal(later.enqueue(s.connection,s.dispatch.snapshotReceiver(0x27),s.dispatch,packet()),107);s.globals.distribution=[];preparePacketDelay(s.connection,s.globals);assert.equal(s.connection.delayQueue,original);const fresh=new PacketConnection();preparePacketDelay(fresh,s.globals);assert.equal(fresh.delayed,false);assert.equal(fresh.delayQueue,undefined);
});

test('NULL F/합계0/observer·길이 실패는 원문까지 소비한 난수만 남기고 게시/시각/진입을 만들지 않는다',()=>{
    const s=scene(),queue=s.connection.delayQueue;assert.equal(queue.enqueue(s.connection,null,null,null),0);assert.equal(s.state.draws,0);s.dispatch.registerCanonicalDirect(0x27,0x49cb50,()=>{});s.globals.distribution=[0,-1];const zero=new RawPacketDelayQueue(s.globals);assert.throws(()=>zero.enqueue(s.connection,s.dispatch.snapshotReceiver(0x27),s.dispatch,packet()),/합계0/u);assert.equal(s.state.draws,0);s.dispatch.observePacket(0x27,()=>{throw new Error('observer fault');});assert.throws(()=>s.dispatch.deliverReceiver(0x27,s.connection,packet()),/observer fault/u);assert.equal(s.state.draws,2);assert.equal(s.state.walls,0);assert.equal(queue.pending(),0);s.dispatch.observePacket(0x27,(bytes)=>{bytes[2]=9;});assert.throws(()=>s.dispatch.deliverReceiver(0x27,s.connection,packet()),/물리 초과/u);assert.equal(s.state.draws,4);assert.equal(s.state.walls,0);assert.equal(s.ledger.read().nodes[0].queued,0n);s.dispatch.observePacket(0x27,null);s.dispatch.register(0x27,()=>{});assert.throws(()=>s.dispatch.deliverReceiver(0x27,s.connection,packet()),/고정본문/u);assert.equal(s.state.draws,4);queue.dispose();assert.equal(queue.pending(),0);assert.equal(s.state.walls,0);
});
