// 같은 C++ 실행의 Client별 초기 지형 그림 선택과 SHP 크기/공간 링크를 원문으로 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { fileURLToPath } from 'node:url';
import { realCaptureAssets } from '../../webpj/tests/capture-assets-support.mjs';
import { readCppLanSocketInput } from '../tools/cpp-lan-socket-input.mjs';
import { auditCppLanPredictableFramePairs } from '../tools/cpp-lan-predictable-audit.mjs';

// 실제188 TYPE/SHP와 예측 지형 세 종류의 원본 프레임 코드다.
const input=readCppLanSocketInput(fileURLToPath(new URL('./fixtures/cpp-lan-socket-input-e2238',import.meta.url))),assets=realCaptureAssets();
const devices={types:assets.types,shapes:assets.shapes,interiorFirst:assets.table.view(97).first[9],codes:Object.fromEntries([97,102,121].map(type=>[type,assets.table.definitions[type-70].clusters.map(cluster=>cluster.code)]))};

test('세 Client의 다른 예측 프레임은 같은 지형 방향/변형과 실제 장식 공식·SHP 해시를 만족한다',()=>{
    const report=auditCppLanPredictableFramePairs(input,devices);
    assert.deepEqual(report.pairs.map(pair=>[pair.count,pair.different,pair.frameChanges.length]),[[7127,3868,3803],[7127,4071,4016],[7127,4007,3948]]);
    assert.deepEqual(report.pairs.map(pair=>pair.byType[97]),[{frames:2975,number:515,flags:0,interior:2460},{frames:3170,number:487,flags:0,interior:2683},{frames:3091,number:499,flags:0,interior:2592}]);
    assert.deepEqual(report.pairs.map(pair=>pair.byType[102]),[{frames:490,number:490,flags:76,interior:0},{frames:498,number:498,flags:76,interior:0},{frames:513,number:513,flags:87,interior:0}]);
    assert.deepEqual(auditCppLanPredictableFramePairs(input,devices),report);
});

test('실제 SHP 단계와 지형 코드 및 미분류 필드가 다르면 정상 Client 장식 차이로 처리하지 않는다',()=>{
    const client=input.clients[0],snapshot=client.snapshots.settled;
    // 선택한 원문 BYTE 하나만 복사본에서 바꿔 판정기의 거부를 확인한다.
    const damaged=(offset,value)=>{
        const rows=new Map(snapshot.dump.rows),key='slot:28445',row=rows.get(key),raw=Buffer.from(row[2],'hex');raw[offset]=value;rows.set(key,[row[0],row[1],raw.toString('hex')]);
        return{...input,clients:[{...client,snapshots:{...client.snapshots,settled:{...snapshot,dump:{...snapshot.dump,rows}}}},...input.clients.slice(1)]};
    };
    assert.throws(()=>auditCppLanPredictableFramePairs(damaged(33,1),devices),/SHP\/해시 단계 불일치/u);
    assert.throws(()=>auditCppLanPredictableFramePairs(damaged(49,1),devices),/미분류 필드 차이/u);
    const codes={...devices.codes,97:devices.codes[97].map((code,index)=>index===177?{...code,variant:code.variant+1}:code)};
    assert.throws(()=>auditCppLanPredictableFramePairs(input,{...devices,codes}),/방향\/변형 코드 불일치/u);
});
