// 실제 CS의 전투 master와 로그인 번역 순서를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
// CPP가 출력한 메타 master 관측 행들이다.
const rows=fs.readFileSync(new URL('./fixtures/meta-master-cpp-20261217.tsv',import.meta.url),'utf8').trim().split(/\r?\n/u);
import {ClientChallengeGlobals} from '../src/network/client-challenge-globals.js';
import {findMetaBattleMaster,metaLoginReason} from '../src/network/native-meta-master.js';

// 다른 active 플래그 없이 bit4의 첫 참가자만 선택한다.
test('master는 같은 전투에서 첫 bit4 참가자다',()=>{const cs=new ClientChallengeGlobals();cs.prepare(()=>{});const put=(bytes,at,v)=>new DataView(bytes.buffer,bytes.byteOffset,bytes.byteLength).setUint32(at,v,true),owner=cs.participant(2),battle=cs.battle(1);assert.equal(String(findMetaBattleMaster(cs,2)),rows[0]);put(owner,0xa4,1);put(battle,0x38,3);put(battle,0x3c,4);cs.participant(4)[0x64]=4;assert.equal(String(findMetaBattleMaster(cs,2)),rows[1]);cs.participant(3)[0x64]=4;assert.equal(String(findMetaBattleMaster(cs,2)),rows[2]);put(battle,0x38,0);assert.equal(String(findMetaBattleMaster(cs,2)),rows[3]);cs.participant(4)[0x64]=1;assert.equal(String(findMetaBattleMaster(cs,2)),rows[4]);cs.dispose();});
// 범위 밖은 Unknown 번역 결과를 재번역하며 범위 안은 원문 사유를 번역한다.
test('로그인 사유는 원문 두 번역을 유지한다',()=>{for(const [code,reason] of [[-1,'<Unknown error>'],[0,'Unspecified reason'],[1,'Login successful'],[2,'Initial info sent'],[3,'Player already logged in'],[4,'Name length is bad'],[5,'The server is full'],[6,'<Unknown error>']]){const calls=[],result=metaLoginReason(code,x=>{calls.push(x);return `<${x}>`;});assert.deepEqual(calls,['Unknown error',reason]);assert.equal(result,`<${reason}>`);assert.equal(`${code}\t${calls.join(';')};\t${result}`,rows[code+6]);}});
