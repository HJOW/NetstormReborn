// 실제 Native State Get와 공개 Template stream 관측을 같은 장기 JS 저장소에서 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {nativeFortStateStreamCase,definedState} from './native-fort-state-stream-support.mjs';
import {makeNativeFortTemplateState,NativeFortSnapshotStreams} from '../src/network/native-fort-snapshot-streams.js';
import {CampaignTemplateStorage} from '../../webpj/www/core/campaign-template-storage.js';
import {SECTION_NAMES} from '../../webpj/www/assets/fort.js';
import {writeMemStream} from '../../webpj/www/core/raw-mem-stream.js';

// 빈 바이트와 NUL도 CPP의 행 형식으로 보존한다.
function hex(bytes) { return bytes.length?Buffer.from(bytes).toString('hex'):'-'; }
// 원래 State가 있는 실제 Template를 준비한다.
function storage() { const templates=new CampaignTemplateStorage(),sections=SECTION_NAMES.map(()=>new Uint8Array());sections[SECTION_NAMES.indexOf('State')]=Uint8Array.from({length:28},(_value,index)=>index+32);templates.install(1,{sections},'state.fort');return templates; }

test('CPP 실제 NoWorld State Get와 고정 stream18사례의 부분 효과·현재 cursor/전체 바이트가 같다',()=>{
    const bytes=fs.readFileSync(new URL('./fixtures/native-fort-state-stream-cpp-20261205-v2.tsv',import.meta.url)),meta=JSON.parse(fs.readFileSync(new URL('./fixtures/native-fort-state-stream-cpp-20261205-v2.tsv.json',import.meta.url),'utf8'));assert.equal(createHash('sha256').update(bytes).digest('hex'),meta.sha256);let current,name,count=0;
    for(const line of bytes.toString('utf8').trimEnd().split('\n')){const row=line.split('\t');if(row[0]==='case'){name=row[1];current=nativeFortStateStreamCase(name);count++;assert.deepEqual([Number(current.failed),hex(current.result),current.trace?Buffer.from(current.trace).toString('hex'):'-'],[Number(row[2]),row[3],row[4]],name);}else if(row[0]==='state'){const slot=Number(row[1]);let actual;try{const stream=current.templates.state(slot);actual=[1,Number(stream.present),stream.position,stream.end,hex(definedState(stream.bytes,current.blank&&slot===1))];}catch{actual=[0,0,0,0,'-'];}assert.deepEqual(actual,[...row.slice(2,6).map(Number),row[6]],name+' state'+slot);}else assert.fail('미등록 CPP 관측 행:'+row[0]);} // CPP 관측 순서와 각 실패 뒤 현재 State를 비교한다.
    assert.equal(count,18);
});

test('현재 manager 불일치·무효 토큰은 쓰기 전에 실패하고 보관한 반환값은 외부 변경·current 전환을 따라가지 않는다',()=>{
    const templates=storage(),streams=new NativeFortSnapshotStreams(templates),before=templates.sectionOrder(1);assert.throws(()=>streams.manager(-1),/범위/u);assert.throws(()=>streams.manager(9),/범위/u);assert.equal(streams.remember({manager:0,section:0}),0);assert.throws(()=>streams.resolve(0),/범위/u);assert.throws(()=>streams.create(1,0,'Bad'),/manager/u);assert.deepEqual(templates.sectionOrder(1),before);
    const returned=templates.selectSection(1,'State',true),token=streams.remember(returned),resolved=streams.resolve(token);returned.section=0;resolved.manager=0;streams.create(1,streams.manager(1),'Temp');streams.write(token,Uint8Array.of(0x11,0x22));streams.access(token,(fields,memory)=>writeMemStream(fields,Uint8Array.of(0x33,0x44),2,memory));assert.deepEqual([...templates.state(1).bytes.subarray(0,4)],[0x11,0x22,0x33,0x44]);
    streams.create(1,streams.manager(1),'State');assert.throws(()=>streams.write(token,Uint8Array.of(9)),/수명/u);
});

test('빈 Native State는 명시 할당 입력을 보존하고 기존 State는 할당 장치 없이 같은 현재 뷰를 돌려준다',()=>{
    const templates=storage(),storageView={links:{mission:false},assertDisplay:()=>assert.fail('선택하지 않은 진단')},client={surfaceStorage:()=>storageView};let calls=0;const state=makeNativeFortTemplateState(client,templates,{allocationBytes:(bytes)=>{calls++;bytes.fill(0xa5);}});const existing=state.get(1);assert.equal(calls,0);assert.equal(existing,templates.state(1).bytes);templates.createSection(1,'State');const created=state.get(1);assert.equal(calls,1);assert.equal(created[0],0xa1);assert.equal(created[1],0xa5);assert.equal(created[10],0xa5);assert.equal(created[18],0xa5);assert.equal(created[26],0xa5);assert.equal(created[4],0);assert.equal(created[12],0);assert.equal(created[22],0);
});
