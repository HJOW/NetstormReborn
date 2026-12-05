// 공개 CPP Fort 후단의 전체 Money/Mission/Badges와 현재 getter/난수를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {SECTION_NAMES} from '../../webpj/www/assets/fort.js';
import {CampaignTemplateStorage} from '../../webpj/www/core/campaign-template-storage.js';
import {RawFortBadgesGlobals} from '../../webpj/www/core/raw-fort-badges-globals.js';
import {NativeFortTail,makeNativeFortMissionSaveHooks} from '../src/network/native-fort-tail.js';
import {nativeFortTailCase} from './native-fort-tail-support.mjs';
// 빈 결과도 CPP와 같은 전체 BYTE 표기로 보존한다.
function hex(bytes) { return bytes.length?Buffer.from(bytes).toString('hex'):'-'; }

test('CPP Native Fort 후단24사례의 전체 세 섹션·현재 Mission 재조회·Badges와 난수/부분 실패가 같다',()=>{
    const bytes=fs.readFileSync(new URL('./fixtures/native-fort-tail-cpp-20261205.tsv',import.meta.url)),meta=JSON.parse(fs.readFileSync(new URL('./fixtures/native-fort-tail-cpp-20261205.tsv.json',import.meta.url),'utf8'));assert.equal(createHash('sha256').update(bytes).digest('hex'),meta.sha256);let current,name,count=0;
    for(const line of bytes.toString('utf8').trimEnd().split('\n')){const row=line.split('\t');if(row[0]==='case'){name=row[1];current=nativeFortTailCase(name);count++;assert.deepEqual([Number(current.failed),current.trace?Buffer.from(current.trace).toString('hex'):'-'],[Number(row[2]),row[3]],name);}else if(row[0]==='section')assert.equal(hex(current.sections[SECTION_NAMES.indexOf(row[1])]),row[2],name+' '+row[1]);else if(row[0]==='globals')assert.deepEqual(current.globals,row.slice(1).map(Number),name+' 현재 전역');else if(row[0]==='outer'){assert.equal(Number(!current.failed),Number(row[2]),name+' Badges 생성 수명');assert.equal(row[1]==='-',!current.failed,name+' 공개 부모 정상 반환');}else assert.fail('미등록 CPP 관측 행:'+row[0]);} // 공개 부모의 모든 후단 관측을 대조하며 JS 전체 Native 완료로 세지 않는다.
    assert.equal(count,24);
});

test('Native Mission getter는 현재 runtime·원문 BYTE와 동일 토큰 수명을 지키고 없는 선택을 거부한다',()=>{
    let runtime=null;const hooks=makeNativeFortMissionSaveHooks(()=>runtime);assert.equal(hooks.current(),0);assert.throws(()=>hooks.name(),/없는/u);assert.throws(()=>hooks.field(1,0x58),/수명/u);runtime={saveToken:1,init:{name:'A\x80\0Tail'},state:{sequence:0x100000001,flags:0xffffffff}};assert.equal(hooks.current(),1);assert.deepEqual([...hooks.name()],[65,128,0,84,97,105,108,0]);assert.equal(hooks.field(1,0x58),1);assert.equal(hooks.field(1,0x54),0xffffffff);runtime={saveToken:2,init:{name:'Beta'},state:{sequence:7,flags:8}};assert.throws(()=>hooks.field(1,0x58),/수명/u);assert.equal(hooks.field(2,0x58),7);assert.throws(()=>hooks.field(2,0x60),/범위/u);
});

test('Native 후단은 현재 manager 진단을 복구하고 callback 표 사본과 Badges의 고정 stream을 유지한다',()=>{
    const templates=new CampaignTemplateStorage(),badges=new RawFortBadgesGlobals(),records=badges.records(),fields=new DataView(records.buffer),trace=[];fields.setUint32(0,2,true);fields.setUint32(216,3,true);
    for(const slot of [1,2]){const sections=SECTION_NAMES.map(()=>new Uint8Array());sections[SECTION_NAMES.indexOf('State')]=new Uint8Array(28).fill(0x5a);templates.install(slot,{sections},'tail'+slot+'.fort');} // 실제 두 manager 사이의 별칭 복구를 준비한다.
    const headers=new DataView(templates.headers().buffer),storage={assertDisplay:(expression,file,line)=>{trace.push([expression,file,line]);templates.borrow(1,2);}};let selected=false;const client={surfaceStorage:()=>storage,fortBadges:()=>{if(!selected){selected=true;templates.findSection(1,'State');}return badges;}},mission={current:()=>0},body=new NativeFortTail(client,templates,mission);mission.current=()=>assert.fail('나중에 바뀐 외부 callback 표');headers.setUint32(20,0,true);body.badges(1);assert.deepEqual([...templates.template(2).sections[SECTION_NAMES.indexOf('Badges')]],[1,2,3]);assert.deepEqual([...templates.state(2).bytes],new Array(28).fill(0x5a));headers.setUint32(20,0,true);body.saveMission(1);assert.equal(templates.template(2).sections[SECTION_NAMES.indexOf('Mission')].length,0);assert.deepEqual(trace,[['tm','\\Ns\\O\\Template.cpp',0x412],['tm','\\Ns\\O\\Template.cpp',0x1e8]]);
});
