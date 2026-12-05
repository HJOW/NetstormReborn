// 실제 CPP 내부 wire 함수/광고 경로의 전체 관측과 JS 값 소유권을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {replayLobbyWire} from './lan-lobby-wire-support.mjs';
import {LanBattleRoutes} from '../src/network/lan-battle-routes.js';
import {encodeLobbyEnvelope,copyLobbyText,readLobbyText} from '../src/network/lan-lobby-wire.js';
// 초안 검증만 명시 환경 경로를 사용하며 일반 회귀는 고정된 새 CPP fixture를 읽는다.
const fixture=process.env.NETSTORM_LOBBY_WIRE_FIXTURE??new URL('./fixtures/lan-lobby-wire-cpp-20261205.tsv',import.meta.url);

test('CPP 실제 LAN wire/경로82입력의 전체 결과·예외 종류·변경 BYTE가 같다',()=>{
    const bytes=fs.readFileSync(fixture),metadata=JSON.parse(fs.readFileSync(typeof fixture==='string'?fixture+'.json':new URL(fixture.href+'.json'),'utf8')),rows=bytes.toString('utf8').trimEnd().split('\n').map((line)=>line.split('\t'));
    assert.equal(createHash('sha256').update(bytes).digest('hex'),metadata.sha256);assert.equal(rows.length,82);assert.equal(metadata.rows,82);
    for(const row of rows){assert.equal(row.length,9);assert.deepEqual(replayLobbyWire(row),row.slice(6),row[0]+':'+row[1]);} // 기대값은 동결 원본 stdout에서만 읽는다.
});

test('불변 광고 경로는 caller 수정과 분리하고 fallback DWORD 및 읽기 목록의 소유권을 유지한다',()=>{
    const input=[[9,6801],[1,6802]],routes=new LanBattleRoutes(input);input[0][1]=1;input.push([4,7]);assert.deepEqual(routes.entries(),[{subscriber:1,port:6802},{subscriber:9,port:6801}]);assert.equal(routes.find(9),6801);assert.equal(routes.find(4),null);assert.equal(routes.resolve(4,0xffffffff),0xffffffff);assert.equal(routes.entries(),routes.entries());assert.throws(()=>{routes.entries()[0].port=5;},TypeError);assert.throws(()=>routes.entries().push({subscriber:3,port:4}),TypeError);
});

test('제어 포장/문자 복사는 실제 자기 BYTE만 보유하고 뒤 stale 영역을 보존한다',()=>{
    const payload=Uint8Array.of(1,2,3),packet=encodeLobbyEnvelope(2,6801,payload);payload.fill(99);assert.deepEqual(packet.subarray(11),Uint8Array.of(1,2,3));const destination=new Uint8Array(12).fill(0xa5);copyLobbyText(destination,2,6,'A\0B');assert.deepEqual(destination,Uint8Array.of(0xa5,0xa5,65,0,66,0,0xa5,0xa5,0xa5,0xa5,0xa5,0xa5));assert.equal(readLobbyText(destination,2,6),'A');
});
