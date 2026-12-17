// 실제 Client·CS·Chat 100기록을 같은 수명으로 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {multiplayerFortScene,acceptPlayerName} from './netstorm-multiplayer-connect-support.mjs';
import {refreshClientMetaChatMembers} from '../src/network/client-meta-chat.js';

// 다른 채널의 플래그를 보존하면서 현재 전투의 원격 참가자를 추가한다.
test('메타 Chat 멤버는 실제 Client의 채널과 CS를 사용한다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client();
 try{app._gameData.set('lastMultiplayerFort','MetaChat');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail(),app);scene.poll();acceptPlayerName(app,'Owner');const cs=client.challengeGlobals();cs.prepare(()=>{});const player=client.gameplayGlobals().player;player.playerKnown=1;player.battleOwner=2;const own=cs.participant(2),peer=cs.participant(3),battle=cs.battle(1),put=(data,at,value)=>new DataView(data.buffer,data.byteOffset,data.byteLength).setUint32(at,value,true);put(own,0xa4,1);put(peer,4,456);peer.set([80,101,101,114,0],0x26);put(battle,0x38,3);app._clientChatChannels.add(333,'Old',4|8);refreshClientMetaChatMembers(client,app._clientChatChannels);assert.ok(Buffer.from(app._clientChatRecords).includes(Buffer.from('Peer')));assert.equal(app._clientChatRecords[0x28],4);assert.equal(app._clientChatRecords[0x30+0x28],8);}finally{await scene.finish();}
});
