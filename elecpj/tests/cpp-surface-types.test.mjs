// 실제 C++ 독립 TYPE 관측과 JS 현재 표의 숫자·문자열을 비교한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {dumpCppSurfaceTypes,parseCppSurfaceTypes} from '../tools/cpp-surface-types.mjs';
import {realCaptureAssets} from '../../webpj/tests/capture-assets-support.mjs';

// C++ 기본 TYPE의 실제 초기값에 대응하는 독립 입력이다.
function emptyType() {
    return {cost:0,range:0,airDamagePerSecond:0,damagePerSecond:0,minUsage:[0,0,0],maxUsage:[0,0,0],maxHitPoints:0,zOrder:0,damageEffect:0,level:0,techBitIndex:-1,theme:0,group:10,footX:0,footY:0,hotspotX:0,hotspotY:0,defaultFrame:0,useAirDamage:0,directions:0,frameCount:0,constructorAddress:0,flags1:0,flags2:0,containerListFlags:0,contentListFlags:0,fromAsset:false,name:'',description:'',kind:''};
}

test('TYPE 관측은 독립 C++ 초기값과 모든 명시 필드를 원래 비트로 보존한다', () => {
    const first = emptyType(), second = {...emptyType(),cost:-0,range:1.25,airDamagePerSecond:-2.5,damagePerSecond:3.75,minUsage:[4.25,5.5,6.75],maxUsage:[-7.25,-8.5,-9.75],maxHitPoints:-1,zOrder:-2,damageEffect:-3,level:-4,techBitIndex:-5,theme:6,group:7,footX:8,footY:9,hotspotX:10,hotspotY:11,defaultFrame:12,useAirDamage:13,directions:14,frameCount:15,constructorAddress:0xf0000001,flags1:0xf0000002,flags2:0xf0000003,containerListFlags:0xf0000004,contentListFlags:0xf0000005,fromAsset:true,name:'A\0B',description:'tab\tline\n',kind:'kind'};
    const types = [first,second], before = structuredClone(types); // 관측 전 실제 객체와 배열도 그대로 유지해야 한다.
    const expected = fs.readFileSync(new URL('./fixtures/surface-types-cpp-20261215.tsv',import.meta.url),'utf8');
    const metadata = JSON.parse(fs.readFileSync(new URL('./fixtures/surface-types-cpp-20261215.tsv.json',import.meta.url),'utf8')); // 독립 C++ 출력의 출처다.
    assert.equal(createHash('sha256').update(expected).digest('hex'),metadata.sha256);
    assert.equal(dumpCppSurfaceTypes(types),expected); assert.deepEqual(types,before);
    assert.equal(dumpCppSurfaceTypes(types),expected); assert.equal(parseCppSurfaceTypes(expected).length,2);
});

test('TYPE 관측은 누락·손상·범위 오류와 손상된 문자열을 거부한다', () => {
    const text = dumpCppSurfaceTypes([emptyType()]);
    assert.throws(() => parseCppSurfaceTypes(text.replace('surface_types\t1','surface_types\t2')),/판번호/u);
    assert.throws(() => parseCppSurfaceTypes(text.replace('type\t0','type\t1')),/번호/u);
    assert.throws(() => parseCppSurfaceTypes(text.replace('type\t0\t0','type\t0\t00')),/숫자/u);
    assert.throws(() => parseCppSurfaceTypes(text.replace(/\t0\t\t0\t\t0\t\n$/u,'\t1\t\t0\t\t0\t\n')),/문자열/u);
    assert.throws(() => dumpCppSurfaceTypes([{...emptyType(),flags1:0x100000000}]),/범위/u);
    assert.throws(() => dumpCppSurfaceTypes([{...emptyType(),name:'\ud800'}]),/문자열/u);
    assert.throws(() => dumpCppSurfaceTypes([{...emptyType(),minUsage:[1,2]}]),/배열/u);
});

test('TYPE 관측은 제공 자산에서 만든 실제 188개 표를 생략 없이 읽는다', () => {
    const types = realCaptureAssets().types; // 실제 10.78 자산에서 만든 TYPE 표다.
    const rows = parseCppSurfaceTypes(dumpCppSurfaceTypes(types));
    assert.equal(types.length,188); assert.equal(rows.length,188);
    assert.equal(rows[70][32],'1'); assert.equal(rows[0][32],'0');
});
