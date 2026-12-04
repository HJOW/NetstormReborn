// 실제 CPP 네 가상 조회의 독립 출력과 NoWorld 자연 Client의 같은 물리를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {nativeFortSaveVirtualCase} from './native-fort-save-virtual-support.mjs';
import {NativeFortSaveVirtual} from '../src/network/native-fort-save-virtual.js';
import {netstormEditorClientScene} from './netstorm-editor-client-support.mjs';

test('CPP NoWorld Fort 가상 조회54사례의 현재 분배·진단 재조회·좌표·프레임·재귀 반납과 전체 슬롯이 같다',()=>{
    const bytes=fs.readFileSync(new URL('./fixtures/native-fort-save-virtual-cpp-20261205.tsv',import.meta.url)),metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/native-fort-save-virtual-cpp-20261205.tsv.json',import.meta.url),'utf8'));assert.equal(createHash('sha256').update(bytes).digest('hex'),metadata.sha256);let current,name,count=0;
    for(const line of bytes.toString('utf8').trimEnd().split('\n')){const row=line.split('\t');if(row[0]==='case'){name=row[1];current=nativeFortSaveVirtualCase(name);count++;assert.deepEqual([current.method,Number(current.failed),current.value,current.recovery,current.daisType,current.trace?Buffer.from(current.trace).toString('hex'):'-'],[...row.slice(2,7).map(Number),row[7]],name);}else if(row[0]==='raw'||row[0]==='other')assert.equal(Buffer.from(current[row[0]]).toString('hex'),row[1],name+' '+row[0]);else assert.fail('미등록 CPP 관측 행:'+row[0]);} // 실제 CPP 행 순서대로 결과와 현재 전체 슬롯을 비교한다.
    assert.equal(count,54);
});

test('가상 저장은 새 Session/World와 loaded 자격 없이 자연 Client의 같은 Pool과 현재 TYPE 전역을 빌린다',(t)=>{
    const {app}=netstormEditorClientScene(t),storage=app._surfaceStorage,globals=storage.gameAux,before=app._clientLocal.state().next.slice(),body=new NativeFortSaveVirtual(storage,globals),sid=storage.pool.allocate(),raw=storage.pool.allocated(sid);assert.equal(app._campaignWorld,null);
    new DataView(raw.buffer,raw.byteOffset,4).setUint32(0,0x501dd0,true);raw[10]=70;raw[11]=0xa4;assert.equal(body.hasLevel(sid),1);assert.equal(body.level(sid),5);assert.equal(body.objectRobust(sid),Number(!(storage.types[70].flags1&0x20000000)));assert.equal(app._surfaceStorage,storage);assert.equal(app._surfaceStorage.gameAux,globals);assert.equal(app._campaignWorld,null);assert.deepEqual(app._clientLocal.state().next,before);storage.pool.release(sid);
});
