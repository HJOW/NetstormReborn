// 실제 별도 TCP/MOD 제어와 명단·시작 ACK/drain·오류·반납을 게임 성공 비트 없이 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {lobbyScene,rawLobbyPeer,chooseLobbyPort,untilLobby,cycleLobby,joinedLobbyPair,knownLobbyMods} from './lan-battle-lobby-support.mjs';
import {freezeModLanSnapshot} from '../src/network/mod-lan-snapshot.js';
import {encodeLobbyEnvelope,putLobbyWord,copyLobbyText} from '../src/network/lan-lobby-wire.js';
// 시작/합의는 현재 제어 연결과 실제 송신 drain 뒤에만 얻는다.
async function startPair(pair){pair.a.owner.start();let host=null,client=null;await untilLobby(()=>{cycleLobby(pair.a,pair.b);host??=pair.a.owner.takeBattle();client??=pair.b.owner.takeBattle();return host&&client;});return{host,client};}

test('대기실 생성은 소켓/Player/장부를 변경하지 않고 이름/포트 실패 뒤 같은 새 owner로 시작할 수 있다',async(t)=>{
    const s=lobbyScene(t),before=s.players.slice();assert.equal(s.owner.isHost(),false);assert.equal(s.owner.starting(),false);assert.equal(s.owner.failed(),false);assert.equal(s.owner.error(),'');assert.deepEqual(s.owner.participants(),[]);assert.equal(s.owner.takeBattle(),null);assert.equal(s.execution.read().count,0);await assert.rejects(s.owner.host(1,'A'.repeat(32),1,2,0),TypeError);await assert.rejects(s.owner.host(1,'A',6801,6801,0),TypeError);assert.equal(s.execution.read().count,0);assert.throws(()=>s.owner.start(),/정상 host/u);assert.deepEqual(s.players,before);
    await s.owner.host(1234,'Solo',await chooseLobbyPort(),6801,0x11223344);s.owner.start();assert.equal(s.owner.takeBattle(),null);s.owner.poll();const battle=s.owner.takeBattle();assert.ok(battle);assert.equal(battle.host,true);assert.equal(battle.gamePort,6801);assert.equal(battle.battleId,0x11223344);assert.deepEqual(battle.zone.subarray(0,15),Uint8Array.of(1,26,86,0,18,1,0,184,0,0,68,51,34,17,1));assert.deepEqual(battle.routes.entries(),[{subscriber:1234,port:6801}]);assert.equal(s.owner.takeBattle(),null);assert.deepEqual(s.players,before);
});

for(const mode of ['native','emptyMods','enabledMods']){ // MOD 없음과 명시 빈 구성 선언을 각각 실제 전송에서 검사한다.
    test('실제 두 대기실 '+mode+'는 명단/광고 포트·ACK/drain 뒤 한 번만 인계하고 Player/Native 값을 보존한다',async(t)=>{
        const mods=mode==='emptyMods'?freezeModLanSnapshot([],{}):mode==='enabledMods'?knownLobbyMods():null,pair=await joinedLobbyPair(t,{mods,zoneId:mode==='emptyMods'?0:0x11223344}),beforeA=pair.a.players.slice(),beforeB=pair.b.players.slice();assert.deepEqual(pair.a.owner.participants(),pair.b.owner.participants());assert.equal(pair.a.owner.takeBattle(),null);assert.equal(pair.b.owner.takeBattle(),null);assert.throws(()=>{pair.a.owner.participants()[0].name='Changed';},TypeError);
        const {host,client}=await startPair(pair);assert.equal(host.host,true);assert.equal(client.host,false);assert.equal(host.gamePort,6801);assert.equal(client.gamePort,6801);assert.equal(host.battleId,mode==='emptyMods'?0:0x11223344);assert.equal(client.battleId,host.battleId);assert.equal(client.zone.length,0);assert.deepEqual(client.serverAddress.subarray(4,8),Uint8Array.of(127,0,0,1));assert.equal((client.serverAddress[2]<<8)|client.serverAddress[3],pair.port);assert.deepEqual(host.routes.entries(),[{subscriber:1234,port:6801},{subscriber:5678,port:6802}]);assert.deepEqual(client.routes.entries(),host.routes.entries());assert.equal(host.mods,mods);assert.equal(client.mods,mods);assert.equal(pair.a.owner.takeBattle(),null);assert.equal(pair.b.owner.takeBattle(),null);assert.deepEqual(pair.a.players,beforeA);assert.deepEqual(pair.b.players,beforeB);
        for(const s of [pair.a,pair.b]){const execution=s.execution.read();assert.equal(execution.count,1);assert.equal(execution.nodes[0].channel,'lobby');assert.equal(execution.nodes[0].nativeConnect,1n);assert.ok(execution.nodes[0].dispatchedByType[0x87]>0n);assert.equal(execution.guestCreateEntered,0n);assert.equal(execution.guestStartEntered,0n);} // 계수는 실제 연결/수신기에서만 증가하고 guest/Game 성공을 합성하지 않는다.
    });
}

test('동일 Fort ID 입장은 실제 거부 사유를 받은 client만 실패시키고 host는 정상 명단을 유지한다',async(t)=>{
    const a=lobbyScene(t),b=lobbyScene(t),port=await chooseLobbyPort();await a.owner.host(1234,'Host',port,6801,7);await b.owner.join(1234,'Duplicate','127.0.0.1',port,6802);await untilLobby(()=>{cycleLobby(a,b);return b.owner.failed();});assert.match(b.owner.error(),/동일한 Fort ID/u);assert.equal(a.owner.failed(),false);assert.equal(a.owner.participants().length,1);assert.equal(a.owner.takeBattle(),null);assert.equal(b.owner.takeBattle(),null);
});

test('대기 중 이탈은 명단만 갱신하고 시작 ACK 전 이탈은 실제 실패로 남긴다',async(t)=>{
    const waiting=await joinedLobbyPair(t);waiting.b.owner.close();await untilLobby(()=>{waiting.a.owner.poll();return waiting.a.owner.participants().length===1;});assert.equal(waiting.a.owner.failed(),false);
    const starting=await joinedLobbyPair(t);starting.a.owner.start();starting.b.owner.close();await untilLobby(()=>{starting.a.owner.poll();return starting.a.owner.failed();});assert.match(starting.a.owner.error(),/시작 확인 전에/u);assert.equal(starting.a.owner.takeBattle(),null);
});

test('미가입 pending30초·client30초·시작20초는 원문 현재 벽시각으로만 만료한다',async(t)=>{
    const a=lobbyScene(t),raw=rawLobbyPeer(t),port=await chooseLobbyPort();await a.owner.host(1234,'Host',port,6801,7);await raw.owner.connect('127.0.0.1',port);await untilLobby(()=>{cycleLobby(a,raw);return raw.owner.status(9)===1;});for(let index=0;index<5;index++){cycleLobby(a,raw);await new Promise((resolve)=>setTimeout(resolve,3));} // 실제 최초 accept/관측을0초 입력에서 마친다.
    a.clock.value=30;await untilLobby(()=>{cycleLobby(a,raw);return !raw.owner.isOpen(9);});assert.equal(a.owner.failed(),false);assert.equal(a.owner.participants().length,1);
    const client=lobbyScene(t);await client.owner.join(5678,'Unanswered','127.0.0.1',port,6802);client.clock.value=30;client.owner.poll();assert.equal(client.owner.failed(),true);assert.match(client.owner.error(),/시간이 초과/u);assert.equal(client.owner.takeBattle(),null);
    const pair=await joinedLobbyPair(t);pair.a.owner.start();pair.a.clock.value=20;pair.a.owner.poll();assert.equal(pair.a.owner.failed(),true);assert.match(pair.a.owner.error(),/시간이 초과/u);assert.equal(pair.a.owner.takeBattle(),null);
});

test('잘못된 원격 Join은 실제 해당 TCP만 닫고 다른 host/Player를 성공으로 바꾸지 않는다',async(t)=>{
    const a=lobbyScene(t),raw=rawLobbyPeer(t),port=await chooseLobbyPort(),before=a.players.slice();await a.owner.host(1234,'Host',port,6801,7);await raw.owner.connect('127.0.0.1',port);await untilLobby(()=>{cycleLobby(a,raw);return raw.owner.status(9)===1;});const payload=new Uint8Array(36);putLobbyWord(payload,0,5678);payload[4]=31;raw.owner.send(9,encodeLobbyEnvelope(1,6802,payload));raw.owner.flush();await untilLobby(()=>{cycleLobby(a,raw);return !raw.owner.isOpen(9);});assert.equal(a.owner.failed(),false);assert.equal(a.owner.participants().length,1);assert.deepEqual(a.players,before);
});

test('OS listen 준비 중 최종 반납은 늦은 listener까지 닫고 같은 채널/포트를 다음 owner에 돌려준다',async(t)=>{
    const s=lobbyScene(t),port=await chooseLobbyPort(),opening=s.owner.host(1234,'Pending',port,6801,7),rejected=assert.rejects(opening,/반납\/취소/u),disposing=s.owner.dispose();await Promise.all([rejected,disposing]);assert.throws(()=>s.owner.poll(),/반납/u);assert.equal(s.owner.dispose(),disposing);
    const {LanBattleLobby}=await import('../src/network/lan-battle-lobby.js'),next=new LanBattleLobby(s.players,s.lifetime,()=>0,s.channel);try{await next.host(1234,'Next',port,6801,7);assert.equal(next.isHost(),true);assert.equal(next.failed(),false);}finally{await next.dispose();}
});

// MOD 불일치는 Native2/게임 단계 이전 제어 합의에서만 거부하고 host의 정상 대기를 유지한다.
test('실제 MOD 버전 불일치는 client만 거부하고 같은 host는 다음 일치 구성을 받아 장부를 이어 쓴다',async(t)=>{
    const mods=knownLobbyMods(),a=lobbyScene(t,{mods}),bad=lobbyScene(t,{mods:knownLobbyMods('9.9.9')}),port=await chooseLobbyPort();await a.owner.host(1234,'Host',port,6801,0x55667788);await bad.owner.join(5678,'Mismatch','127.0.0.1',port,6802);await untilLobby(()=>{cycleLobby(a,bad);return bad.owner.failed();});assert.match(bad.owner.error(),/^modVersionMismatch:/u);assert.equal(a.owner.failed(),false);assert.equal(a.owner.participants().length,1);assert.equal(a.owner.takeBattle(),null);assert.equal(bad.owner.takeBattle(),null);assert.equal(bad.execution.read().nodes[0].nativeConnect,0n);assert.equal(bad.execution.read().nodes[0].rejected,true);
    const good=lobbyScene(t,{mods});await good.owner.join(9012,'Matched','127.0.0.1',port,6803);await untilLobby(()=>{cycleLobby(a,good);return a.owner.participants().length===2&&good.owner.participants().length===2;});assert.equal(a.owner.error(),'');const {host,client}=await startPair({a,b:good});assert.equal(host.battleId,0x55667788);assert.equal(client.battleId,host.battleId);assert.equal(host.mods,mods);assert.equal(a.execution.read().count,2);assert.equal(a.execution.read().nodes[0].rejected,true);assert.equal(a.execution.read().nodes[1].admissionReady,true);assert.equal(a.execution.read().guestCreateEntered,0n);assert.equal(good.execution.read().guestStartEntered,0n);
});

test('최대8명은583BYTE Zone을 잘라내지 않고 실제 모든 ACK 뒤 인계하며9번째만 거부한다',async(t)=>{
    const a=lobbyScene(t),port=await chooseLobbyPort(),clients=[];await a.owner.host(2000,'HostEight',port,6801,0x87654321);
    for(let index=1;index<=7;index++){const client=lobbyScene(t);clients.push(client);await client.owner.join(2000+index,'Peer'+index,'127.0.0.1',port,6801+index);await untilLobby(()=>{cycleLobby(a,...clients);return a.owner.participants().length===index+1&&client.owner.participants().length===index+1;});} // 각 실제 가입/명단을 확인한 뒤 다음 연결을 연다.
    await untilLobby(()=>{cycleLobby(a,...clients);return clients.every((client)=>client.owner.participants().length===8);});const overflow=lobbyScene(t);await overflow.owner.join(9000,'Overflow','127.0.0.1',port,6810);await untilLobby(()=>{cycleLobby(a,...clients,overflow);return overflow.owner.failed();});assert.match(overflow.owner.error(),/가득 찼거나/u);assert.equal(a.owner.participants().length,8);assert.equal(a.owner.failed(),false);
    a.owner.start();let host=null;const battles=new Array(7).fill(null);await untilLobby(()=>{cycleLobby(a,...clients);host??=a.owner.takeBattle();for(let index=0;index<clients.length;index++)battles[index]??=clients[index].owner.takeBattle();return host&&battles.every(Boolean);});assert.equal(host.zone.length,583);assert.equal(host.zone[14],8);assert.equal(host.zone[2]|host.zone[3]<<8,583);assert.equal(host.routes.entries().length,8);
    for(const battle of battles){assert.equal(battle.gamePort,6801);assert.equal(battle.battleId,0x87654321);assert.deepEqual(battle.routes.entries(),host.routes.entries());} // 각 client의 자기 포트와 무관한 같은 host 대상/경로를 확인한다.
    for(const scene of [a,...clients])assert.ok(scene.players.every((value)=>value===0)); // 실제 제어는 Native Player flags/내용을 쓰지 않는다.
});

test('이미 완료한 합의는 제어 연결을 닫아도 같은 요청으로 한 번만 인계한다',async(t)=>{
    const s=lobbyScene(t);await s.owner.host(1234,'ClosedReady',await chooseLobbyPort(),6801,0);s.owner.start();s.owner.poll();s.owner.close();const battle=s.owner.takeBattle();assert.ok(battle);assert.equal(battle.battleId,0);assert.equal(s.owner.takeBattle(),null);
});

// 유효한 MOD Welcome 뒤의 실제 악성 명단/시작 상대다. 게임 성공이나 ACK는 주입하지 않는다.
for(const attack of ['wrongRoster','wrongStart','zeroPort','changedPort']){
    test('실제 MOD 상대 '+attack+'는 ACK/전투 인계 전에 현재 제어 연결만 거부한다',async(t)=>{
        const mods=knownLobbyMods(),server=rawLobbyPeer(t,true),client=lobbyScene(t,{mods}),port=await chooseLobbyPort();let token=0,acks=0;
        server.owner.setModAdmission({rules:{verifyBattle:false,verifySeed:false,sendEmptyProfile:true},offer:()=>({config:mods.config,battleId:42,seed:0})});
        const zone=(battle)=>{const bytes=new Uint8Array(157).fill(255);bytes[0]=1;bytes[1]=26;putLobbyWord(bytes,2,157,2);putLobbyWord(bytes,4,0xb8000112);putLobbyWord(bytes,8,0,2);putLobbyWord(bytes,10,battle);bytes[14]=2;for(const [index,id,label,address] of [[0,1234,'Host',''],[1,5678,'Peer','127.0.0.1:6802']]){const at=15+index*71;bytes[at]=index;putLobbyWord(bytes,at+1,id);putLobbyWord(bytes,at+5,0);copyLobbyText(bytes,at+9,32,label);copyLobbyText(bytes,at+41,30,address);}return bytes;}; // 두 참가자의 나머지 모든 필드를 유효하게 유지한다.
        const send=(command,battle,gamePort=6801)=>server.owner.registry.sendDirect(token,encodeLobbyEnvelope(command,gamePort,zone(battle))); // 실제 현재 pending token의 직접 가상 송신이다.
        server.owner.dispatch.register(0x87,(_sender,connection,packet)=>{if(packet[8]===1){token=server.owner.registry.tokenFor(connection);send(2,attack==='wrongRoster'?43:42,attack==='zeroPort'?0:6801);}else if(packet[8]===4)acks++;});
        await server.owner.listen(port);await client.owner.join(5678,'Peer','127.0.0.1',port,6802);
        if(attack==='wrongStart'||attack==='changedPort'){await untilLobby(()=>{cycleLobby(server,client);return client.owner.participants().length===2;});send(3,attack==='wrongStart'?43:42,attack==='changedPort'?6803:6801);}
        await untilLobby(()=>{cycleLobby(server,client);return client.owner.failed();});await untilLobby(()=>{server.owner.poll();return !server.owner.isOpen(-1);});assert.equal(acks,0);assert.equal(client.owner.takeBattle(),null);assert.equal(client.owner.starting(),false);assert.match(client.owner.error(),attack==='zeroPort'?/연결이 끊겼습니다/u:/명단\/제어 형식/u);assert.equal(client.execution.read().guestCreateEntered,0n);assert.ok(client.players.every((value)=>value===0));
    });
}
