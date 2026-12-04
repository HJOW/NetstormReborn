// Python 독립 벡터/실제 CNG와 같은 구성 전체 BYTE·해시·거부 우선순위를 검증한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {makeModLanConfig,encodeModLanConfig,decodeModLanConfig,compareModLanConfig,modLanSha256,MOD_LAN_VERSION,MOD_LAN_MAX_CONFIG_BYTES,MOD_LAN_MATH_PROFILE,MOD_LAN_EXECUTION} from '../src/network/mod-lan-config.js';
import {freezeModLanSnapshot} from '../src/network/mod-lan-snapshot.js';
// 기존 공통 벡터/신뢰 원문만 읽고 package entry는 실행하지 않는다.
const vectors=JSON.parse(fs.readFileSync(new URL('../../shared/modding/lan-v1/conformance/config-vectors.json',import.meta.url),'utf8')),contract=JSON.parse(fs.readFileSync(new URL('../../shared/modding/lan-v1/contract.json',import.meta.url),'utf8')),trusted={api:fs.readFileSync(new URL('../../cpppj/assets/modding/v0/mod-api.js',import.meta.url),'utf8'),math:fs.readFileSync(new URL('../../cpppj/assets/modding/v0/mod-math.js',import.meta.url),'utf8')};
// WB 정규화 원문과 Native 검증 사본의 같은 입구다.
function packages(item) { return item.normalizedPackages.map((normalized)=>({succeeded:true,normalized,package:JSON.parse(normalized)})); }
// 입력 JSON 값을 변경했을 때만 해당 정규화 원문도 새 값으로 만든다.
function changed(entry,field,text) { const pkg=structuredClone(entry.package);pkg.manifest[field]=text;return{...entry,package:pkg,normalized:JSON.stringify(pkg)}; }

test('LAN SHA는 독립 Python/CNG 벡터와 실제 Node SHA의 padding/블록/UTF-8·NUL 전체 BYTE가 같다',()=>{
    for(const vector of vectors.hashVectors)assert.equal(modLanSha256(vector.text),vector.sha256); // 공통 원문 벡터를 그대로 대조한다.
    for(const length of [1,55,56,63,64,65,119,120,127,128,129,1024,65537]){const bytes=Uint8Array.from({length},(value,index)=>(index*71+193)&255);assert.equal(modLanSha256(bytes),createHash('sha256').update(bytes).digest('hex'));} // padding/길이 필드와 여러 블록의 실제 공급자를 대조한다.
    assert.equal(modLanSha256(trusted.api),vectors.provenance.apiSha256);assert.equal(modLanSha256(trusted.math),vectors.provenance.mathSha256);assert.equal(MOD_LAN_VERSION,contract.version);assert.equal(MOD_LAN_MAX_CONFIG_BYTES,contract.maxConfigBytes);assert.equal(MOD_LAN_MATH_PROFILE,contract.mathProfile);assert.equal(MOD_LAN_EXECUTION,contract.execution);
});

test('독립 정상4구성의 빈/한글/역순2개/최대8개 전체 wire와 digest가 같다',()=>{
    for(const item of vectors.cases){const input=packages(item),before=JSON.stringify(input),config=makeModLanConfig(input,trusted),wire=encodeModLanConfig(config);assert.equal(config.sha256,item.sha256);assert.equal(config.runtimeSha256,item.runtimeSha256);assert.equal(Buffer.from(wire).toString('hex'),item.wireHex);assert.deepEqual(encodeModLanConfig(decodeModLanConfig(wire)),wire);assert.deepEqual(compareModLanConfig(config,decodeModLanConfig(wire)),{code:'',id:''});assert.equal(JSON.stringify(input),before);assert.equal(config.packages.length,item.identities.length);} // 원래 package 원문/입력 정렬은 그대로 보존한다.
});

test('모든 잘린 접두와 뒤 BYTE·정상 digest를 가진 악성17구성·길이와 손상 digest를 거부한다',()=>{
    for(const item of vectors.cases){const wire=Buffer.from(item.wireHex,'hex');for(let count=0;count<wire.length;count++)assert.throws(()=>decodeModLanConfig(wire.subarray(0,count)));const trailing=Buffer.concat([wire,Buffer.from([0])]);assert.throws(()=>decodeModLanConfig(trailing));} // 실제 읽기 범위가 부족한 모든 접두를 검사한다.
    assert.equal(vectors.invalid.length,17);for(const item of vectors.invalid)assert.throws(()=>decodeModLanConfig(Buffer.from(item.wireHex,'hex')),item.name); // 해시만 맞춘 비정규 선언도 통과하지 못한다.
    const wire=Buffer.from(vectors.cases[1].wireHex,'hex');wire[wire.length-1]^=1;assert.throws(()=>decodeModLanConfig(wire));assert.throws(()=>decodeModLanConfig(new Uint8Array(4097)));const oversized=Buffer.from(vectors.cases[1].wireHex,'hex');oversized.fill(255,8,12);assert.throws(()=>decodeModLanConfig(oversized));
});

test('불일치는 목록→버전→본문→실행 자료 순서이며 잘못된 입력·정렬/중복/변경 해시는 거부한다',()=>{
    const input=packages(vectors.cases[1]),expected=makeModLanConfig(input,trusted),empty=makeModLanConfig([],{}),id=expected.packages[0].id;assert.deepEqual(compareModLanConfig(expected,empty),{code:'modListMismatch',id});assert.deepEqual(compareModLanConfig(expected,makeModLanConfig([changed(input[0],'version','2.0.0')],trusted)),{code:'modVersionMismatch',id});assert.deepEqual(compareModLanConfig(expected,makeModLanConfig([changed(input[0],'description','원문 한 BYTE 차이')],trusted)),{code:'modContentMismatch',id});assert.deepEqual(compareModLanConfig(expected,makeModLanConfig(input,{...trusted,api:trusted.api+'\n'})),{code:'modRuntimeMismatch',id:''});
    assert.throws(()=>makeModLanConfig([{...input[0],succeeded:false}],trusted));assert.throws(()=>makeModLanConfig([{...input[0],normalized:'{}'}],trusted));assert.throws(()=>makeModLanConfig([{...input[0],normalized:' '.repeat(1048577)}],trusted));assert.throws(()=>makeModLanConfig(Array.from({length:9},()=>input[0]),trusted));assert.throws(()=>makeModLanConfig([changed(input[0],'apiVersion','0.1.1')],trusted));assert.throws(()=>makeModLanConfig(input,{}));assert.throws(()=>makeModLanConfig(input,{api:'a',math:'b'.repeat(4*1024*1024+1)}));assert.equal(makeModLanConfig([],{api:'x'.repeat(4*1024*1024+1),math:''}).sha256,empty.sha256);
    const changedHash=structuredClone(expected);changedHash.sha256='0'.repeat(64);assert.throws(()=>encodeModLanConfig(changedHash));const reverse=makeModLanConfig(packages(vectors.cases[2]),trusted);reverse.packages.reverse();assert.throws(()=>encodeModLanConfig(reverse));assert.throws(()=>makeModLanConfig([input[0],input[0]],trusted));assert.notEqual(makeModLanConfig(input,{api:'ab',math:'c'}).runtimeSha256,makeModLanConfig(input,{api:'a',math:'bc'}).runtimeSha256);
});

test('실제 CPP CNG29관측의 전체 wire/해시와 모든 접두·악성 구성 거부가 같다',()=>{
    const bytes=fs.readFileSync(new URL('./fixtures/mod-lan-config-cpp-20261204.tsv',import.meta.url)),metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/mod-lan-config-cpp-20261204.tsv.json',import.meta.url),'utf8')),rows=bytes.toString('utf8').trimEnd().split(/\r?\n/u).map((line)=>line.split('\t'));assert.equal(rows.length,29);assert.equal(createHash('sha256').update(bytes).digest('hex'),metadata.sha256);
    for(const row of rows){const index=Number(row[1]);if(row[0]==='hash')assert.deepEqual(row,['hash',String(index),modLanSha256(vectors.hashVectors[index].text)]);else if(row[0]==='wire'){const config=makeModLanConfig(packages(vectors.cases[index]),trusted);assert.deepEqual(row,['wire',String(index),Buffer.from(encodeModLanConfig(config)).toString('hex'),config.sha256,config.runtimeSha256]);}else if(row[0]==='prefix'){const wire=Buffer.from(vectors.cases[index].wireHex,'hex');let count=0;for(let length=0;length<wire.length;length++){assert.throws(()=>decodeModLanConfig(wire.subarray(0,length)));count++;}assert.throws(()=>decodeModLanConfig(Buffer.concat([wire,Buffer.from([0])])));assert.deepEqual(row,['prefix',String(index),String(count),'1']);}else{assert.equal(row[0],'invalid');assert.throws(()=>decodeModLanConfig(Buffer.from(vectors.invalid[index].wireHex,'hex')));assert.deepEqual(row,['invalid',String(index),'1']);}} // 독립 벡터와 실제 Native 관측을 별도로 같은 구현에 대조한다.
});

test('전투 snapshot은 현재 설정 변경과 독립이며 빈 활성 목록은 신뢰 원문을 보유하지 않는다',()=>{
    const input=packages(vectors.cases[1]),sources={...trusted},snapshot=freezeModLanSnapshot(input,sources),before=Buffer.from(encodeModLanConfig(snapshot.config)).toString('hex');input[0].normalized='{}';input[0].package.manifest.id='changed';sources.api='changed';assert.equal(Buffer.from(encodeModLanConfig(snapshot.config)).toString('hex'),before);assert.notEqual(snapshot.packages[0].normalized,'{}');assert.notEqual(snapshot.packages[0].package.manifest.id,'changed');assert.equal(snapshot.sources.api,trusted.api);assert.throws(()=>{snapshot.packages[0].package.manifest.version='9.9.9';},TypeError);assert.throws(()=>{snapshot.config.packages.push({});},TypeError);assert.deepEqual(freezeModLanSnapshot([],{api:'unused',math:'unused'}).sources,{});
});
