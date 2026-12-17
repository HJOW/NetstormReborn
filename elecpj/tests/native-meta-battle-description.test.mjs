// CPP 전투 설명의 현재 물리와 표시 효과 순서를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {ClientChallengeGlobals} from '../src/network/client-challenge-globals.js';
import {receiveNativeMetaBattleDescription} from '../src/network/native-meta-battle-description.js';
// 지정 DWORD를 낮은 바이트부터 기록한다.
function put(bytes,at,value){/* 주변을 건드리지 않고 네 바이트만 쓴다. */for(let i=0;i<4;i++)bytes[at+i]=value>>>(8*i);}
// 각 길이와 부분 실패·callback 중 번호 변경을 독립 실행한다.
test('메타 전투 설명 수신은 CPP 물리와 효과 순서를 보존한다',()=>{
 const rows=fs.readFileSync(new URL('./fixtures/meta-battle-description-cpp-20261217.tsv',import.meta.url),'utf8').trim().split(/\r?\n/u),cases=[['inactive',4,1],['empty',0,0],['one',1,0],['four',4,0],['five',5,0],['maximum',41,0],['too-long',42,0],['log-change',42,4],['refresh-change',5,5],['truncated',6,6],['bad-index',2,7]];
 /* 사례마다 기존 설명 꼬리와 현재 패킷을 새로 만든다. */for(const [index,[name,length,mode]] of cases.entries()){
 const cs=new ClientChallengeGlobals();cs.prepare(()=>{});const battle=cs.battle(2);battle[0]=mode===1?0:1;put(battle,0x20,123);battle.fill(81,0xf9,0xf9+41);battle[0xf9+40]=0;const packet=new Uint8Array(52);packet[4]=mode===7?12:2;packet[9]=length;/* 원문 입력과 같은 제어 문자 패턴이다. */for(let i=0;i<41;i++)packet[10+i]=i%3===1?10:65+i%26;let trace='',error='-';const h={log:text=>{trace+=`L${text.replaceAll('\n','|')};`;if(mode===4)packet[4]=3;},refreshObject:sid=>{trace+=`R${sid};`;if(mode===5)packet[4]=3;},updateBattle:id=>{trace+=`U${id};`;}};
 try{receiveNativeMetaBattleDescription(cs,mode===6?packet.subarray(0,14):packet,h);}catch(e){error=e instanceof RangeError?'range':e.message;}assert.equal([name,error,trace||'-',Buffer.from(battle).toString('hex'),Buffer.from(packet).toString('hex')].join('\t'),rows[index]);cs.dispose();
 }
});
