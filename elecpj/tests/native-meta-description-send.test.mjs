// CPP 전투 설명 송신과 확인의 실제 바이트 및 호출 순서를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {ClientChallengeGlobals} from '../src/network/client-challenge-globals.js';
import {confirmNativeMetaBattleDescription,sendNativeMetaBattleDescription} from '../src/network/native-meta-description-send.js';
// 지정 DWORD를 원문 순서로 기록한다.
function put(bytes,at,value){/* 네 바이트만 낮은 순서로 쓴다. */for(let i=0;i<4;i++)bytes[at+i]=value>>>(8*i);}
// 각 권한·길이·진단 분기와 복사 확정 결과를 독립 비교한다.
test('전투 설명 송신과 확정은 CPP 권한·바이트 순서를 따른다',()=>{
 const rows=fs.readFileSync(new URL('./fixtures/meta-description-send-cpp-20261217.tsv',import.meta.url),'utf8').trim().split(/\r?\n/u),names=['own','no-battle','not-master','other-battle','bad-battle','truncate','embedded-nul','no-text','assert-owner-change'];
 /* 매 송신 사례는 다른 CS와 권한 상태를 사용한다. */for(const [mode,name] of names.entries()){
 const cs=new ClientChallengeGlobals();cs.prepare(()=>{});const own=cs.participant(2),other=cs.participant(3);put(own,0xa4,4);own[0x64]=4;put(other,0xa4,4);other[0x64]=4;if(mode===1)put(own,0xa4,0);if(mode===2)own[0x64]=0;const globals={localOwner:2},battle=mode===3?5:mode===4||mode===8?12:-1,input=mode===5?'X'.repeat(60):mode===6?'AB\0CD':'Example',description=mode===7?null:new TextEncoder().encode(input);let trace='',error='-',sent=null;const h={assertion:(expression,file,line)=>{trace+=`A${line}:${expression}:${file};`;if(mode===8)globals.localOwner=3;},denied:()=>{trace+='D;';},send:packet=>{trace+='S;';sent=packet.slice();}};
 try{sendNativeMetaBattleDescription(cs,globals,battle,description,0x87654321,h);}catch(e){error=e instanceof RangeError?'range':e.message;}assert.equal([name,error,trace||'-',globals.localOwner,sent?Buffer.from(sent).toString('hex'):'-'].join('\t'),rows[mode]);cs.dispose();
 }
 /* 복사 확정의 첫 줄·마지막 NUL·공백은 서로 독립 입력이다. */for(const [index,name] of ['line','last-null','spaces'].entries()){
 const input=new Uint8Array(256);if(index===0)input.set(new TextEncoder().encode('Title  \nNext'));else if(index===1)input.fill(88);else input.set([32,32,0]);const value=confirmNativeMetaBattleDescription(input);assert.equal([name,'-','-','-',Buffer.from(value).toString('hex')].join('\t'),rows[index+9]);
 }
});
