// 실제 입장 codec에 양방향 부분 I/O를 실행하며 Native/game/guest 성공을 주입하지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {decodeModLanConfig,encodeModLanConfig,modLanSha256} from '../src/network/mod-lan-config.js';
import {ModLanAdmission,MOD_ADMISSION_TIMEOUT} from '../src/network/mod-lan-admission.js';
// 독립 구성 벡터만 offer 입력으로 사용한다.
const vectors=JSON.parse(fs.readFileSync(new URL('../../shared/modding/lan-v1/conformance/config-vectors.json',import.meta.url),'utf8'));
// 활성/빈 프로필과 명시 전투/seed의 실제 값 사본이다.
function offer(empty=false) { return{config:decodeModLanConfig(Buffer.from(vectors.cases[empty?0:1].wireHex,'hex')),battleId:42,seed:12345}; }
// 실제 읽기 준비량/미송신량만큼만 한 번 전달하며 복사는 Sent보다 먼저 한다.
function transfer(from,to,chunk,output) { const bytes=from.outgoing(),count=Math.min(bytes.length,to.wanted(),chunk);if(!count)return false;const copy=bytes.slice(0,count);output.push(copy);from.sent(count);to.received(copy);return true; }
// 제한된 반복 안에서 양쪽의 실제 phase를 진행한다.
function pump(client,server,chunk=1) { const forward=[],backward=[];let steps=0;for(;steps<20000;steps++){const a=transfer(client,server,chunk,forward),b=transfer(server,client,chunk,backward);if((client.ready()&&server.ready())||(client.failed()&&server.failed()))break;if(!a&&!b)break;}return{forward:Buffer.concat(forward),backward:Buffer.concat(backward),steps}; } // 각 방향이 같은 실제 전송 순서를 보존한다.
// 정상 digest를 재계산한 입력으로 비교 항목 하나만 바꾼다.
function other(kind) { const value=offer();if(kind===0)return offer(true);const wire=Buffer.from(encodeModLanConfig(value.config)),target=kind===1?Buffer.from(value.config.packages[0].version):Buffer.from(kind===2?value.config.packages[0].sha256:value.config.runtimeSha256,'hex'),offset=wire.subarray(0,wire.length-32).indexOf(target);assert.ok(offset>=0);if(kind===1)wire[offset]=50;else wire.fill(0x11,offset,offset+32);Buffer.from(modLanSha256(wire.subarray(0,wire.length-32)),'hex').copy(wire,wire.length-32);value.config=decodeModLanConfig(wire);return value; }
// 합의 대기 중인 수신기에 명시 제어 프레임을 Wanted 경계로 쪼개 전달한다.
function receiveFrame(admission,bytes) { let cursor=0;while(cursor<bytes.length){const count=Math.min(admission.wanted(),bytes.length-cursor);assert.ok(count>0);admission.received(bytes.subarray(cursor,cursor+count));cursor+=count;} } // 큰 길이를 먼저 할당하지 않는다.

test('실제 부분1/3/전체 BYTE 합의는 호스트 seed를 채택하고 모든 제어 phase를 끝낸 뒤만 Ready다',()=>{
    for(const chunk of [1,3,65535]){const local=offer(),host=offer();local.seed=1;host.seed=999;const client=new ModLanAdmission(false,local),server=new ModLanAdmission(true,host);assert.equal(client.ready(),false);assert.equal(server.wanted(),2);assert.throws(()=>client.accepted(),/대기/u);local.config.sha256='changed';host.seed=77;const wire=pump(client,server,chunk);assert.equal(client.ready(),true);assert.equal(server.ready(),true);assert.equal(client.failed(),false);assert.equal(client.accepted().seed,999);assert.equal(server.accepted().seed,999);assert.equal(client.accepted().battleId,42);assert.ok(wire.forward.length>40);assert.ok(wire.backward.length>16);assert.deepEqual([...wire.forward.subarray(0,8)],[255,254,78,83,77,76,1,0]);assert.equal(client.outgoing().length,0);assert.equal(client.wanted(),0);assert.deepEqual(client.failure(),{code:'',id:''});} // caller offer 변경이 생성 시 고정한 합의에 영향 주지 않는다.
});

test('목록/버전/본문/실행 불일치의 제한 거부는 실제 응답 송신 뒤 양쪽 실패로 종료한다',()=>{
    const codes=['modListMismatch','modVersionMismatch','modContentMismatch','modRuntimeMismatch'];for(let kind=0;kind<4;kind++){const client=new ModLanAdmission(false,other(kind),{sendEmptyProfile:true}),server=new ModLanAdmission(true,offer());pump(client,server,1);assert.equal(client.ready(),false);assert.equal(server.ready(),false);assert.equal(client.failed(),true);assert.equal(server.failed(),true);assert.equal(client.failure().code,codes[kind]);assert.equal(server.failure().code,codes[kind]);assert.equal(client.failure().id,kind===3?'':offer().config.packages[0].id);} // 구성 비교는 실제 code와 제한 ID만 남긴다.
});

test('양쪽 verifyBattle/verifySeed와 상대 flags를 적용하며 허용한 초기 seed만 호스트 값으로 채택한다',()=>{
    for(const mode of ['battle','localSeed','remoteSeed']){const local=offer(),host=offer();if(mode==='battle')local.battleId++;else local.seed++;const client=new ModLanAdmission(false,local,{verifySeed:mode==='remoteSeed'}),server=new ModLanAdmission(true,host,{verifySeed:mode==='localSeed'});pump(client,server,3);assert.equal(client.failed(),true);assert.equal(client.failure().code,mode==='battle'?'modBattleMismatch':'modSeedMismatch');} // 각 경로의 비교 관문을 별도로 선택한다.
    const local=offer(),host=offer();host.battleId=99;host.seed=7;const client=new ModLanAdmission(false,local,{verifyBattle:false}),server=new ModLanAdmission(true,host,{verifyBattle:false});pump(client,server,65535);assert.equal(client.ready(),true);assert.equal(client.accepted().battleId,99);assert.equal(client.accepted().seed,7);
});

test('빈 구성의 기존 Native2BYTE는 한 번만 돌려주고 활성 구성은 protocolRequired 거부 송신을 기다린다',()=>{
    const outgoing=new ModLanAdmission(false,offer(true));assert.equal(outgoing.ready(),true);assert.equal(outgoing.outgoing().length,0);const legacy=new ModLanAdmission(true,offer(true));legacy.received(Uint8Array.of(1));assert.equal(legacy.wanted(),1);legacy.received(Uint8Array.of(0x27));assert.equal(legacy.ready(),true);assert.deepEqual([...legacy.takeNativePrefix()],[1,0x27]);assert.equal(legacy.takeNativePrefix().length,0);const active=new ModLanAdmission(true,offer());active.received(Uint8Array.of(1,0x27));assert.equal(active.failed(),false);assert.equal(active.failure().code,'modProtocolRequired');const count=active.outgoing().length;active.sent(count-1);assert.equal(active.failed(),false);active.sent(1);assert.equal(active.failed(),true);
});

test('대기 제한은 실제 UINT64 경과의 정확한 경계에서만 실패하며 유효하지 않은 IO는 먼저 거부한다',()=>{
    const client=new ModLanAdmission(false,offer(),{},100);assert.throws(()=>client.sent(0));assert.throws(()=>client.sent(client.outgoing().length+1));assert.throws(()=>client.received(new Uint8Array(0)));client.tick(100+MOD_ADMISSION_TIMEOUT-1);assert.equal(client.failed(),false);client.tick(100+MOD_ADMISSION_TIMEOUT);assert.equal(client.failed(),true);assert.deepEqual(client.failure(),{code:'modAdmissionTimeout',id:''});assert.equal(client.outgoing().length,0);assert.equal(client.wanted(),0);const back=new ModLanAdmission(true,offer(),{},100);back.tick(99);assert.equal(back.failed(),true);assert.throws(()=>new ModLanAdmission(false,{...offer(),seed:2**32}),/DWORD/u);assert.throws(()=>new ModLanAdmission(true,offer(),{},0.5),/정수/u);
});

test('과대 헤더와 임의 거부 코드/개행 ID는 제한된 invalidAdmission으로 끝내며 원문 문장을 보존하지 않는다',()=>{
    const server=new ModLanAdmission(true,offer()),header=Buffer.alloc(16);header.set([255,254,78,83,77,76,1,0]);header.writeUInt32LE(1,8);header.writeUInt32LE(4109,12);receiveFrame(server,header);assert.equal(server.failure().code,'modInvalidAdmission');assert.equal(server.outgoing().length<128,true);
    for(const [code,id] of [['arbitraryMessage','test.mod'],['modListMismatch','test.mod\n']]){const client=new ModLanAdmission(false,offer());client.sent(client.outgoing().length);const payload=Buffer.alloc(8+code.length+id.length);payload.writeUInt32LE(code.length);payload.write(code,4,'ascii');payload.writeUInt32LE(id.length,4+code.length);payload.write(id,8+code.length,'ascii');const frame=Buffer.alloc(16+payload.length);frame.set([255,254,78,83,77,76,1,0]);frame.writeUInt32LE(4,8);frame.writeUInt32LE(payload.length,12);frame.set(payload,16);receiveFrame(client,frame);assert.equal(client.failed(),true);assert.deepEqual(client.failure(),{code:'modInvalidAdmission',id:''});} // 상대의 임의 오류 문장은 통과하지 않는다.
});

test('CPP15관측: 부분 제어 wire 전체와 Ready/거부/seed/기존 접두/실제 시간 경계가 같다',()=>{
    const bytes=fs.readFileSync(new URL('./fixtures/mod-lan-admission-cpp-20261204.tsv',import.meta.url)),metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/mod-lan-admission-cpp-20261204.tsv.json',import.meta.url),'utf8')),rows=bytes.toString('utf8').trimEnd().split(/\r?\n/u).map((line)=>line.split('\t'));assert.equal(rows.length,15);assert.equal(createHash('sha256').update(bytes).digest('hex'),metadata.sha256);
    // CPP가 출력한 행을 종류별로 재현해 MOD 입장 제어의 전체 바이트와 상태를 대조한다.
    for(const row of rows){
        if(row[0]==='pair'){const name=row[1],chunk=Number(row[2]);let local=offer(),host=offer(),clientRules={},serverRules={};if(name.startsWith('success')){local.seed=1;host.seed=999;}else if(name.startsWith('mismatch')){local=other(Number(name.slice(8)));clientRules.sendEmptyProfile=true;}else if(name==='battle')local.battleId++;else if(name==='localSeed'||name==='remoteSeed'){local.seed++;if(name==='localSeed')serverRules.verifySeed=true;else clientRules.verifySeed=true;}else if(name==='relaxed'){host.battleId=99;host.seed=7;clientRules.verifyBattle=false;serverRules.verifyBattle=false;}else{assert.equal(name,'emptyExtended');local=offer(true);host=offer(true);clientRules.sendEmptyProfile=true;}const client=new ModLanAdmission(false,local,clientRules),server=new ModLanAdmission(true,host,serverRules),wire=pump(client,server,chunk),seed=(admission)=>admission.ready()?admission.accepted().seed:'-',failure=(admission)=>{const value=admission.failure();return value.code+':'+value.id;};assert.deepEqual(['pair',name,String(chunk),[Number(client.ready()),Number(client.failed()),Number(server.ready()),Number(server.failed()),seed(client),seed(server)].join(','),failure(client),failure(server),wire.forward.toString('hex'),wire.backward.toString('hex')],row,name);
        }else if(row[0]==='legacyEmpty'){const value=new ModLanAdmission(true,offer(true));value.received(Uint8Array.of(1,0x27));assert.deepEqual(['legacyEmpty',String(Number(value.ready())),Buffer.from(value.takeNativePrefix()).toString('hex'),String(value.takeNativePrefix().length)],row);
        }else if(row[0]==='legacyActive'){const value=new ModLanAdmission(true,offer());value.received(Uint8Array.of(1,0x27));const refusal=value.outgoing().slice(),before=value.failed();value.sent(refusal.length);assert.deepEqual(['legacyActive',[Number(before),Number(value.failed())].join(','),value.failure().code,Buffer.from(refusal).toString('hex')],row);
        }else{assert.equal(row[0],'timeout');const value=new ModLanAdmission(false,offer(),{},100);value.tick(15099);const before=value.failed();value.tick(15100);assert.deepEqual(['timeout',[Number(before),Number(value.failed())].join(','),value.failure().code,[value.outgoing().length,value.wanted()].join(',')],row);}
    } // 모든 관측은 실제 C++ 제어 바이트를 기대값으로 사용한다.
});
