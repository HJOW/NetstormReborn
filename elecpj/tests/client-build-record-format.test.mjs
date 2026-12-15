// 독립 Windows CRT가 출력한 float와 전체 기록 원문을 Electron 서식과 대조한다.
import '../../webpj/tests/nan-exact.mjs'; // 신호 NaN을 포함한 원문 비트 시험의 JIT를 제한한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {formatBuildFloat,formatBuildRecord} from '../src/editor/build-record-format.js';

// 세 독립 관측의 원래 Windows 바이트와 출처 선언을 함께 검사한다.
test('건설 기록 CRT 원문 세 파일은 출처 해시와 일치한다',()=>{
    const root=new URL('./fixtures/build-record-format-cpp-20261216/',import.meta.url),manifest=JSON.parse(fs.readFileSync(new URL('manifest.json',root),'utf8'));
    assert.equal(manifest.format,'netstorm-build-record-format-oracle');assert.equal(manifest.version,1);
    for(const [name,entry] of Object.entries(manifest.samples)) { // 개행 변환 전의 원문 바이트를 그대로 확인한다.
        const bytes=fs.readFileSync(new URL(name,root));assert.equal(createHash('sha256').update(bytes).digest('hex'),entry.sha256);
    }
    assert.deepEqual(Object.keys(manifest.samples),['random.tsv','special.tsv','records.bin']);
});

// 원문 비트 4,096개와 특수 12개를 같은 float32 인자로 복원한다.
test('건설 기록 float32는 독립 Windows CRT 원문과 같다',()=>{
    const view=new DataView(new ArrayBuffer(4));
    for(const name of ['random.tsv','special.tsv']) { // 각 파일의 모든 원문을 건너뛰지 않는다.
        const rows=fs.readFileSync(new URL('./fixtures/build-record-format-cpp-20261216/'+name,import.meta.url),'utf8').trimEnd().split(/\r?\n/u);
        assert.equal(rows.length,name==='random.tsv'?4096:12);
        for(const row of rows) { // 같은 비트에서 CRT 문자열을 비교한다.
            const [bits,expected]=row.split('\t');view.setUint32(0,Number.parseInt(bits,16),true);
            assert.equal(formatBuildFloat(view.getFloat32(0,true)),expected,bits);
        }
    }
});

// 네 명시 입력의 이름 BYTE·정수·float와 전체 줄을 실제 CRT와 비교한다.
test('건설 기록 전체 줄과 이름·정수 경계를 확인한다',()=>{
    const view=new DataView(new ArrayBuffer(4));const fromBits=(bits)=>{view.setUint32(0,bits,true);return view.getFloat32(0,true);};
    const rows=[['RLx',0x3fc00000,0x80000000,0xffffffff,0x80000000,0x3e800000],['abcdefghijklmnopqrs',0x7f7fffff,0xbf9e0652,0x7fffffff,0,0x00000001],['',0xff800000,0x7f800000,0,0xffffffff,0x7fc00000],['\x80\xff',0x3f800004,0x00000000,0x80000000,0x12345678,0x3fc00000]];
    const actual=Buffer.concat(rows.map(([name,x,y,argument,rotation,delta])=>Buffer.from(formatBuildRecord(name,fromBits(x),fromBits(y),argument,rotation,fromBits(delta)))));
    const expected=Buffer.from(fs.readFileSync(new URL('./fixtures/build-record-format-cpp-20261216/records.bin',import.meta.url)).toString('latin1').replaceAll('\r\n','\n'),'latin1');
    assert.deepEqual(actual,expected);
    assert.throws(()=>formatBuildRecord('abcdefghijklmnopqrst',0,0,0,0,0),/20BYTE/u);
    assert.throws(()=>formatBuildRecord('x\0y',0,0,0,0,0),/20BYTE/u);
    assert.throws(()=>formatBuildRecord('가',0,0,0,0,0),/20BYTE/u);
    assert.throws(()=>formatBuildRecord('x',0,0,-1,0,0),/DWORD/u);
});
