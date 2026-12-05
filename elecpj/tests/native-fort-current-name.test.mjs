// 실제 CPP 현재 이름 장치의 전체 물리/저장·경로/설정/부분 실패를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {ClientFortGlobals} from '../../webpj/www/core/client-fort-globals.js';
import {CampaignTemplateStorage} from '../../webpj/www/core/campaign-template-storage.js';
import {NativeFortCurrentNameDevices,selectConfiguredNewFort,selectRemoteFortPath} from '../src/network/native-fort-current-name.js';
import {nativeFortCurrentNameCase} from './native-fort-current-name-support.mjs';

test('CPP Native 현재 이름27사례의 두 이름/scratch·모든 섹션/파일과 기본/원격 경로·진단/부분 효과가 같다',()=>{
    const bytes=fs.readFileSync(new URL('./fixtures/native-fort-current-name-cpp-20261205.tsv',import.meta.url)),meta=JSON.parse(fs.readFileSync(new URL('./fixtures/native-fort-current-name-cpp-20261205.tsv.json',import.meta.url),'utf8'));assert.equal(createHash('sha256').update(bytes).digest('hex'),meta.sha256);let current=[],index=0,name='',count=0;
    for(const line of bytes.toString('utf8').trimEnd().split('\n')){const row=line.split('\t');if(row[0]==='case'){assert.equal(index,current.length,name+' 이전 사례 전체');name=row[1];current=nativeFortCurrentNameCase(name).map((values)=>values.map(String));index=0;count++;}const actual=current[index++];if(row[0]==='outer'){assert.equal(row[1]==='-',actual[1]==='-',name+' 정상 반환/호스트 예외');if(['dot-throw','title-throw'].includes(name))assert.deepEqual(actual,row,name+' 명시 관측자 예외');}else assert.deepEqual(actual,row,name+' '+row[0]);} // 언어별 호스트 오류 문구 외의 모든 관측 BYTE를 직접 대조한다.
    assert.equal(index,current.length);assert.equal(count,27);assert.equal(meta.rows,2144);
});

test('Native 이름 장치는 같은 dirty만 빌리고 callback 표 사본과 기본/원격 조회의 선택 순서를 유지한다',()=>{
    const names=new ClientFortGlobals(),templates=new CampaignTemplateStorage(),events=[],globals={owner:()=>1,fort:()=>0,editor:()=>0,mission:()=>0,dirty:names.catalogDirty()},hooks={refreshTitle:()=>events.push('제목')},data={pathSpec:()=>{events.push('경로');return'Seed';},set:()=>assert.fail('선택하지 않은 설정')};assert.throws(()=>new NativeFortCurrentNameDevices(names,templates,data,{...globals,dirty:{value:0}},hooks),/dirty/u);const body=new NativeFortCurrentNameDevices(names,templates,data,globals,hooks);hooks.refreshTitle=()=>assert.fail('바뀐 외부 callback');globals.fort=()=>assert.fail('바뀐 외부 getter 표');body.setBytes(Uint8Array.of(65,0),new Uint8Array(256).fill(0xcc));assert.equal(names.current(),'A');assert.deepEqual(events,['제목']);assert.throws(()=>selectConfiguredNewFort(data,null),/미연결/u);assert.deepEqual(events,['제목','경로']);assert.throws(()=>selectRemoteFortPath(names,data,1,1,null),/미연결/u);assert.deepEqual(events,['제목','경로']);
});
