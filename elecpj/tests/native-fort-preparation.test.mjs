// 실제 CPP Client/Template/지도 준비23사례의 전체 물리와 부분 상태를 비교한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {nativeFortPreparationCase} from './native-fort-preparation-support.mjs';
import {prepareNativeFortDescend} from '../src/network/native-fort-preparation.js';
// 미선택 값과 실제 빈 바이트를 같은 행의 존재 필드와 함께 구분한다.
function hex(bytes) { return bytes?.length?Buffer.from(bytes).toString('hex'):'-'; }

test('CPP FortDescend23사례의 전체 Template/섬·지도 기록·현재 전역·경고/진단/최종 snapshot 순서가 같다',()=>{
    const bytes=fs.readFileSync(new URL('./fixtures/native-fort-preparation-cpp-20261205.tsv',import.meta.url)),metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/native-fort-preparation-cpp-20261205.tsv.json',import.meta.url),'utf8'));assert.equal(createHash('sha256').update(bytes).digest('hex'),metadata.sha256);let current,name,cases=0;
    try {
        for(const line of bytes.toString('utf8').trimEnd().split('\n')) { // 원문이 출력한 같은 순서의 기록과 부분 상태를 대조한다.
            const row=line.split('\t');
            if(row[0]==='case'){current?.templates.clearAll();name=row[1];current=nativeFortPreparationCase(name);cases++;assert.deepEqual([Number(current.failed),current.game.player.templateOwner,current.local.battleTerritory().value,hex(Buffer.from(current.trace))],[Number(row[2]),Number(row[3]),Number(row[4]),row[5]],name);}
            else if(row[0]==='globals')assert.deepEqual([Number(current.storage.ownerMode.fort),current.game.player.battleOwner,current.storage.chunks.mode,current.local.invalidTerritory().value],row.slice(1).map(Number),name);
            else if(row[0]==='headers')assert.equal(hex(current.templates.headers()),row[1],name+' headers');
            else if(row[0]==='islands')assert.equal(hex(current.storage.islands.records),row[1],name+' islands');
            else if(row[0]==='chunk'){const index=Number(row[1]),chunk=current.storage.chunks.at(index%3,Math.floor(index/3));assert.deepEqual([chunk.island,hex(chunk.record)],[Number(row[2]),row[3]],name+' chunk '+index);}
            else if(row[0]==='territory'){let state=[0,0,0,'-'];try{const stream=current.templates.territory(Number(row[1]));state=[1,stream.position,stream.end,hex(stream.bytes)];}catch{/* 실제 미등록은 부재값으로 남긴다. */}assert.deepEqual(state,[Number(row[2]),Number(row[3]),Number(row[4]),row[5]],name+' territory '+row[1]);}
            else assert.equal(hex(row[0]==='warning'?Buffer.from(current.warning):current.result),row[1],name+' '+row[0]);
        }
        assert.equal(cases,23);
    }finally{current?.templates.clearAll();}
});

test('생산 Route가 현재 owner를 바꾸면 같은 지도 갱신 뒤 새 owner에 쓰고 그 뒤 snapshot을 선택한다',()=>{
    const s=nativeFortPreparationCase('normal'),order=[];s.templates.territory(1).bytes[1]=0x81;s.templates.territory(2).bytes[1]=0x41;
    const client={gameplayGlobals:()=>s.game,localStateGlobals:()=>s.local,surfaceStorage:()=>s.storage,writeDiagnosticLog:()=>assert.fail('선택하지 않은 경고')};
    const result=prepareNativeFortDescend(client,s.templates,{refreshProduction:()=>{order.push('production');assert.equal(s.templates.territory(1).bytes[1],0x81);assert.equal(s.storage.chunks.at(0,0).record[1],0x85);s.game.player.templateOwner=2;}},0,(slot)=>{order.push('snapshot');assert.equal(slot,2);assert.equal(s.templates.territory(2).bytes[1],0x85);});
    assert.deepEqual(order,['production','snapshot']);assert.deepEqual([...result],[0x80,0x85,0x82,0x83,0x84,0x85]);assert.equal(s.templates.territory(1).bytes[1],0x81);s.templates.clearAll();
});
