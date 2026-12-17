// CPP 항해 오류의 분기와 동일한 참가자 물리·효과 순서를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {ClientChallengeGlobals} from '../src/network/client-challenge-globals.js';
import {receiveNativeMetaSailError} from '../src/network/native-meta-sail-error.js';
// 지정 DWORD만 낮은 바이트부터 기록한다.
function put(bytes,at,value){/* 네 바이트를 원문 순서로 쓴다. */for(let i=0;i<4;i++)bytes[at+i]=value>>>(8*i);}
// 각 오류 코드와 중복·NULL·효과 중 변경을 독립 실행한다.
test('항해 실패는 CPP의 첫 참가자와 안내·표시 순서를 따른다',()=>{
 const expected=fs.readFileSync(new URL('./fixtures/meta-sail-error-cpp-20261217.tsv',import.meta.url),'utf8').trim().split(/\r?\n/u);
 const cases=[['none',0,0],['kick',1,0],['battle',2,0],['slot',3,0],['begun',4,0],['pirates',5,0],['version',6,0],['diags',7,0],['unknown',255,0],['missing-note',1,1],['missing-tell',5,1],['translate-change',1,2],['note-change',1,3],['tell-change',5,4],['zero-first',1,5]];
 /* 사례마다 새 CS와 실제 중복 참가자 기록을 만든다. */for(const [i,[name,code,mode]] of cases.entries()){
 const cs=new ClientChallengeGlobals();cs.prepare(()=>{});const a=cs.participant(2),b=cs.participant(3);put(a,0,2);put(a,4,101);put(a,0xb8,11);put(b,0,3);put(b,4,101);put(b,0xb8,12);const globals={subscriber:mode===1?999:101};if(mode===5){globals.subscriber=0;put(cs.participant(0),0,8);put(cs.participant(0),0xb8,80);}const packet=new Uint8Array(8);packet[6]=code;let trace='',error='-';const h={translate:text=>{trace+=`T${text};`;if(mode===2){put(a,0,22);put(a,0xb8,33);globals.subscriber=999;}return `x:${text}`;},note:(sid,text)=>{trace+=`N${sid}:${text};`;if(mode===3)put(a,0,44);},tell:section=>{trace+=`L${section};`;if(mode===4){put(a,0,55);globals.subscriber=999;}},update:(id,flags)=>{trace+=`U${id}:${flags};`;}};
 try{receiveNativeMetaSailError(cs,packet,globals,h);}catch(e){error=e instanceof RangeError?'range':e.message;}const hex=bytes=>Buffer.from(bytes).toString('hex');assert.equal([name,error,trace||'-',globals.subscriber,[cs.participant(0),a,b].map(hex).join(':')].join('\t'),expected[i]);cs.dispose();
 }
});
