// 실제 CPP 설명 주소와 고리 토큰의 수명을 독립 입력으로 비교한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {ClientChallengeGlobals} from '../src/network/client-challenge-globals.js';
import {ScriptStringRing} from '../../webpj/www/ui/script-command.js';
import {encodeClientMetaDescriptionAddress,resolveClientMetaDescriptionText} from '../src/network/client-meta-description-address.js';
// NULL·고리·현재 CS 및 잘못된 주소를 각기 독립 비교한다.
test('설명 주소는 CPP의 현재 CS·문자 고리 수명을 따른다',()=>{
 const rows=fs.readFileSync(new URL('./fixtures/meta-description-address-cpp-20261217.tsv',import.meta.url),'utf8').trim().split(/\r?\n/u),names=['null','ring','stale','cs','mutate','past-end','no-nul','overflow'];
 /* 사례마다 같은 실제 CS와 80칸 고리를 새로 만든다. */for(const [mode,name] of names.entries()){
 const cs=new ClientChallengeGlobals();cs.prepare(()=>{});const strings=new ScriptStringRing();let parameter=0,result='-',error='-';try{
 if(mode===1||mode===2){parameter=strings.store('Title');if(mode===2){/* 고리 한 바퀴로 이전 토큰을 실제 무효화한다. */for(let i=0;i<80;i++)strings.store('Later');}}
 if(mode>=3&&mode<=6){const bytes=cs.bytes();bytes.set([65,66,0],0x100);parameter=encodeClientMetaDescriptionAddress(cs,mode===5?0x5350:0x100);if(mode===4)bytes[0x100]=90;if(mode===6)bytes.fill(88,0x100);}
 if(mode===7){cs.current=0x7ffffff0;parameter=encodeClientMetaDescriptionAddress(cs,32);}const text=resolveClientMetaDescriptionText(cs,strings,parameter);if(text!==null)result=Buffer.from(text,'latin1').toString('hex');
 }catch(e){error=e instanceof RangeError?(mode===7?'overflow':'range'):e.message;}assert.equal([name,error,parameter,result].join('\t'),rows[mode]);cs.dispose();
 }
});
// NULL과 고리 토큰은 선택하지 않은 CS owner를 읽지 않는다.
test('설명 NULL·고리는 선택하지 않은 CS를 조회하지 않는다',()=>{
 const challenge={get current(){return assert.fail('선택하지 않은 현재 CS');},bytes:()=>assert.fail('선택하지 않은 CS 물리')},strings=new ScriptStringRing(),token=strings.store('Title');assert.equal(resolveClientMetaDescriptionText(challenge,strings,0),null);assert.equal(resolveClientMetaDescriptionText(challenge,strings,token),'Title');
});
