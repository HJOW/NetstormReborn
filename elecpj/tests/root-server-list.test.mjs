// Root 목록의 현재 문자열 정체성·체크섬/대소문자 비대칭·78/79BYTE 캡처와 실제 CRT 관측을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import crypto from 'node:crypto';
import {RootServerList,lowerRootServerBytes,parseRootServerInteger} from '../src/root/server-list.js';

// 원문 const string의 raw BYTE를 손실 없이 확인한다. 한글 검사는 별도로 UTF-8 bytes 자체를 비교한다.
const text=(bytes)=>new TextDecoder().decode(bytes);
// 같은 options checksum 참조만 가진 실제 목록이며 파일 경로는 이 시험에서 선택하지 않는다.
function scene() { const options={rootServersChecksum:77},list=new RootServerList(options,null,null,null);return{list,options}; }

test('flags7/논리20칸은 최초 checksum0이며 중복 앞 확장과 case2/부분검색의 비대칭을 보존한다',()=>{
    const{list,options}=scene();assert.equal(options.rootServersChecksum,0);assert.equal(list.flags,7);assert.equal(list.capacity,20);assert.equal(list.entry(-1),null);assert.equal(list.add('AbC;D;1\0tail'),true);const first=list.entry(0);assert.equal(list.find('aBc;d;1'),0);assert.equal(list.find('abc',true),0);assert.equal(list.find('AbC',true),-1);assert.equal(list.add('abc;d;1'),false);
    // 실제20행을 채운 뒤 중복 요청만으로도 논리 capacity30이 되는 순서를 확인한다.
    for(let index=1;index<20;index++)list.add('row'+index);
    assert.equal(list.capacity,20);assert.equal(list.add('abc;d;1'),false);assert.equal(list.capacity,30);assert.equal(list.count(),20);assert.equal(list.entry(0),first);list.flags=1;assert.equal(list.find('abc;d;1'),-1);assert.equal(list.find('AbC',true),0);assert.equal(list.add('AbC;D;1'),true);assert.equal(list.count(),21);list.clear();assert.equal(list.flags,1);assert.equal(list.capacity,30);assert.equal(list.count(),0);
});

test('raw unsigned BYTE+1 checksum·signed 합과 기존 행 교체의 stale checksum을 유지한다',()=>{
    const{list,options}=scene();list.add(Uint8Array.of(255,128,0,88));list.add('A');assert.equal(list.recalculate(),256+129+66);assert.equal(options.rootServersChecksum,451);assert.equal(list.bufferLength(-2),-1);assert.equal(list.bufferLength(0x7fffffff),1);const stable=list.entry(0);list.add('B');assert.equal(list.entry(0),stable);assert.equal(options.rootServersChecksum,451);list.replace(0,'x');assert.notEqual(list.entry(0),stable);assert.equal(options.rootServersChecksum,451);list.remove('not here',true);assert.equal(options.rootServersChecksum,121+66+67);list.remove('A');assert.equal(text(list.entry(1)),'B');assert.equal(options.rootServersChecksum,254);
});

test('행 캡처는 선택 출력 전체0/버퍼-1·79BYTE atoi를 사용하고 Decode 범위 밖 출력은 보존한다',()=>{
    const name=new Uint8Array(4).fill(17),description=new Uint8Array(5).fill(18),value={value:9};RootServerList.parseRow('ABCDE;123456;  -2147483649tail',name,description,value);assert.deepEqual([...name],[65,66,67,0]);assert.deepEqual([...description],[49,50,51,52,0]);assert.equal(value.value,-2147483648);RootServerList.parseRow('no separator',name,description,value);assert.deepEqual([...name],[0,0,0,0]);assert.deepEqual([...description],[0,0,0,0,0]);assert.equal(value.value,0);RootServerList.parseRow('a;b',name,description,value);assert.equal(value.value,0);assert.equal(text(name.subarray(0,1)),'a');
    const{list,options}=scene();name.fill(9);value.value=77;list.decode(0,name,null,value);assert.deepEqual([...name],[9,9,9,9]);assert.equal(value.value,77);list.upsert('AbC;description;10');const checksum=options.rootServersChecksum;assert.equal(text(list.entry(0)),'abc;description;10');list.upsert('ABC;next;20',true);assert.equal(text(list.entry(0)),'abc;next;10');assert.equal(options.rootServersChecksum,checksum);list.setValue(0,-7);assert.equal(text(list.entry(0)),'abc;next;-7');assert.equal(options.rootServersChecksum,checksum);list.upsert('Z'.repeat(90)+';'+'Q'.repeat(90)+';3');assert.equal(list.count(),2);assert.equal(list.entry(1).length,78+78+3);assert.equal(text(list.entry(1)).split(';')[0],'z'.repeat(78));
});

test('실제 MSVC atoi14·C locale256BYTE 관측과 변환 결과가 모두 일치한다',()=>{
    const fixture=fs.readFileSync(new URL('./fixtures/root-server-list-crt-20261203.tsv',import.meta.url)),meta=JSON.parse(fs.readFileSync(new URL('./fixtures/root-server-list-crt-20261203.json',import.meta.url),'utf8')),rows=fixture.toString('utf8').trimEnd().split(/\r?\n/u).map((line)=>line.split('\t'));assert.equal(crypto.createHash('sha256').update(fixture).digest('hex'),meta.fixtureSha256);assert.equal(rows.length,270);
    const values=['','1','-1','2147483647','2147483648','4294967295','4294967296','-2147483648','-2147483649','-4294967296','9'.repeat(79),'  +12tail','0x10',Uint8Array.of(255)];
    // 실제 CRT 정수 관측을 각 독립 입력의 결과와 비교한다.
    for(let index=0;index<14;index++){assert.equal(rows[index][0],'atoi');assert.equal(parseRootServerInteger(values[index]),Number(rows[index][2]));}
    // 전체256BYTE 소문자 결과를 실제 CRT 관측으로 확인한다. NUL은 문자열 종단이므로 입력 선택 자체가 비어 있다.
    for(let byte=0;byte<256;byte++){const row=rows[14+byte];assert.equal(row[0],'lower');assert.equal(Number(row[1]),byte);if(byte)assert.equal(lowerRootServerBytes(Uint8Array.of(byte))[0],Number(row[2]));else assert.equal(lowerRootServerBytes(Uint8Array.of(0)).length,0);}
});

test('파일 Bind는 같은 owner를 다시 호출하고 미연결 읽기/쓰기는 성공을 만들지 않는다',()=>{
    const{list}=scene(),hooks={};list.bind(hooks);assert.throws(()=>hooks.reloadRootServers(),/파일 부모 미연결/u);assert.throws(()=>list.save(),/파일 부모 미연결/u);let calls=0;list._files={reload:(current)=>{assert.equal(current,list);calls++;}};hooks.reloadRootServers();assert.equal(calls,1);
});
