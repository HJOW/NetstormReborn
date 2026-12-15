// 현재 Client 연결표 선택과 67h 자료 경계의 원문 순서를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {PacketConnection} from '../../webpj/www/core/raw-packet-dispatch.js';
import {RawConnectionRegistry} from '../../webpj/www/core/raw-connection-registry.js';
import {sendClientMetaData} from '../src/network/client-meta-send.js';

// 같은 연결표의 현재 11번이 교체되면 다음 자료는 새 실제 송신기에 전달된다.
test('메타 자료는 매 호출 현재 11번을 선택하고 원문 초기 길이를 전달한다',()=>{
 const registry=new RawConnectionRegistry(),sent=[],players=new Uint8Array(1620),client={surfaceStorage:()=>({assertDisplay:()=>{throw new Error('예상 밖 진단');}}),connectionGlobals:()=>registry,playerRecords:()=>({records:()=>players})};
 const bind=label=>{const node=new PacketConnection({sender:11}),token=registry.track(node,()=>{},()=>{},packet=>sent.push([label,[...packet]]));registry.register(11,token);return token;};
 bind('첫 연결');sendClientMetaData(client,0x123,Uint8Array.of(7,8,9,10,11),5);registry.disconnect(11);bind('다음 연결');sendClientMetaData(client,9,null,0);
 assert.deepEqual(sent,[['첫 연결',[1,0x67,4,0,0x23,5,0,7,8,9,10,11]],['다음 연결',[1,0x67,4,0,9,0,0]]]);registry.closeAll();
});

// 원문의 signed 길이 관문은 선택되지 않은 Client와 데이터를 읽지 않는다.
test('메타 자료 길이 관문은 미선택 장치를 읽지 않고 음수 물리 범위를 거부한다',()=>{
 assert.doesNotThrow(()=>sendClientMetaData(null,0,null,160));
 assert.throws(()=>sendClientMetaData(null,0,null,0xffffffff),/음수/u);
 assert.throws(()=>sendClientMetaData(null,0,Uint8Array.of(1,2,3),4),/DWORD/u);
 assert.throws(()=>sendClientMetaData(null,0,Uint8Array.of(1,2,3,4),5),/BYTE/u);
});
