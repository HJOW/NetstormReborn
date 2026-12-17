// 실제 CS와 공통 채팅 기록에서 메타 멤버·접두를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {ClientChallengeGlobals} from '../src/network/client-challenge-globals.js';
import {RawChatChannels,CHAT_RECORD_BYTES} from '../../webpj/www/core/raw-chat-channels.js';
import {refreshClientMetaChatMembers,refreshClientMetaChatMode} from '../src/network/client-meta-chat.js';

// 자기 제외·다른 채널 보존과 현재 전투 여덟 좌석을 같은 채팅 100기록에서 읽는다.
test('메타 Chat 멤버는 채널8만 지우고 현재 전투의 참가자를 추가한다',()=>{
 const cs=new ClientChallengeGlobals();cs.prepare(()=>{});const records=new Uint8Array(CHAT_RECORD_BYTES),channels=new RawChatChannels(records,()=>123),player={playerKnown:1,battleOwner:2},client={gameplayGlobals:()=>({player}),challengeGlobals:()=>cs},put=(data,at,value)=>new DataView(data.buffer,data.byteOffset,data.byteLength).setUint32(at,value,true);channels.add(333,'Old',8|4);const own=cs.participant(2),peer=cs.participant(3),battle=cs.battle(1);put(own,0xa4,1);put(own,4,123);put(peer,4,456);peer.set([80,101,101,114,0],0x26);put(battle,0x38,2);put(battle,0x3c,3);refreshClientMetaChatMembers(client,channels);assert.equal(records[0x28],4);assert.ok(Buffer.from(records).includes(Buffer.from('Peer')));assert.equal(records[0x30+0x28],8);player.playerKnown=0;refreshClientMetaChatMembers(client,channels);assert.equal(records[0x30+0x28],0);cs.dispose();
});
// 현재 창·알려진 자기 master에 따른 원본 접두 분기를 검사한다.
test('메타 Chat 접두는 현재 창과 master 관문에 따른다',()=>{
 const cs=new ClientChallengeGlobals();cs.prepare(()=>{});const records=new Uint8Array(CHAT_RECORD_BYTES),channels=new RawChatChannels(records,()=>123),player={playerKnown:1,battleOwner:2},window={current:7},client={gameplayGlobals:()=>({player}),challengeGlobals:()=>cs,chatWindowGlobals:()=>({window}),translate:text=>text},calls=[];cs.participant(2)[0x64]=4;refreshClientMetaChatMode(client,channels,1,(...a)=>calls.push(a));assert.deepEqual(calls,[]);refreshClientMetaChatMode(client,channels,0,(...a)=>calls.push(a));assert.deepEqual(calls,[[7,'BATTLE',1]]);player.playerKnown=0;refreshClientMetaChatMode(client,channels,1,(...a)=>calls.push(a));assert.deepEqual(calls[1],[7,'BATTLE',0]);window.current=0;refreshClientMetaChatMode(client,channels,1,()=>assert.fail());cs.dispose();
});
