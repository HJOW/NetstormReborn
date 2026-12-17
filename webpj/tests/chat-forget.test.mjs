// 채팅 제거는 모든 일치 기록과 ID 0의 stale 데이터를 실제 물리에서 지운다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {RawChatChannels,CHAT_RECORD_BYTES,CHAT_RECORD_STRIDE} from '../www/core/raw-chat-channels.js';

// 같은 ID의 중복·빈 행과 다른 ID를 분리하고 추가 관찰이 없는지 검사한다.
test('Forget은 0 포함 모든 일치 행만 지운다',()=>{
 const rows=fs.readFileSync(new URL('./fixtures/chat-forget-cpp-20261217.tsv',import.meta.url),'utf8').trim().split(/\r?\n/u);
 const data=new Uint8Array(CHAT_RECORD_BYTES).fill(0xa5),view=new DataView(data.buffer),effects=[],channels=new RawChatChannels(data,()=>123,(...args)=>effects.push(args));
 for(let i=0;i<100;i++)view.setUint32(i*CHAT_RECORD_STRIDE+0x2c,9,true);
 for(const i of [0,3,99])view.setUint32(i*CHAT_RECORD_STRIDE+0x2c,0,true);
 for(const i of [1,50])view.setUint32(i*CHAT_RECORD_STRIDE+0x2c,123,true);
 const before=data.slice();channels.forget(123);for(let i=0;i<100;i++)assert.deepEqual(data.subarray(i*48,(i+1)*48),[1,50].includes(i)?new Uint8Array(48):before.subarray(i*48,(i+1)*48));
 assert.equal(`${effects.length}\t${Buffer.from(data).toString('hex')}`,rows[0]);channels.forget(0);for(const i of [0,3,99])assert.deepEqual(data.subarray(i*48,(i+1)*48),new Uint8Array(48));assert.deepEqual(effects,[]);assert.equal(`${effects.length}\t${Buffer.from(data).toString('hex')}`,rows[1]);
});
