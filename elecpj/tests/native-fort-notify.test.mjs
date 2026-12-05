// 실제 CPP State 통지와 전체 파일 BYTE·진단/부분 상태·현재 정책 읽기 순서를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {CampaignTemplateStorage} from '../../webpj/www/core/campaign-template-storage.js';
import {SECTION_NAMES} from '../../webpj/www/assets/fort.js';
import {NativeFortNotify} from '../src/network/native-fort-notify.js';
import {nativeFortNotifyCase} from './native-fort-notify-support.mjs';

test('CPP 공개 Native 통지35사례의 현재 헤더/서명/선택·진단·실제 파일 전체와 정책이 같다',()=>{
    const bytes=fs.readFileSync(new URL('./fixtures/native-fort-notify-cpp-20261205.tsv',import.meta.url)),meta=JSON.parse(fs.readFileSync(new URL('./fixtures/native-fort-notify-cpp-20261205.tsv.json',import.meta.url),'utf8'));assert.equal(createHash('sha256').update(bytes).digest('hex'),meta.sha256);let current=[],index=0,count=0,name='';
    for(const line of bytes.toString('utf8').trimEnd().split('\n')){const row=line.split('\t');if(row[0]==='case'){assert.equal(index,current.length,name+' 이전 사례의 전체 관측');name=row[1];current=nativeFortNotifyCase(name).map((fields)=>fields.map(String));index=0;count++;}const actual=current[index++];if(row[0]==='outer'){assert.equal(row[1]==='-',actual[1]==='-',name+' 정상 반환/호스트 예외');if(name.endsWith('-throw'))assert.deepEqual(actual,row,name+' 명시 진단 예외');}else assert.deepEqual(actual,row,name+' '+row[0]);} // 언어별 호스트 예외 문구 외에는 모든 출력 BYTE를 직접 대조한다.
    assert.equal(index,current.length);assert.equal(count,35);assert.equal(meta.rows,385);
});

test('Native 통지는 실제 저장이 선택된 때만 파일 장치를 요구하고 실패 뒤 같은 manager로 다시 저장한다',()=>{
    const templates=new CampaignTemplateStorage(),sections=SECTION_NAMES.map(()=>new Uint8Array());sections[SECTION_NAMES.indexOf('State')]=new Uint8Array(28);templates.install(1,{sections},'retry.fort');const options=new Uint8Array(87),storage={types:new Array(3),links:{mission:false},assertDisplay:()=>assert.fail('예상 밖 통지 진단')},game={player:{battleOwner:1}};let readOnly=1;
    const client={surfaceStorage:()=>storage,gameplayGlobals:()=>game,readOnlyForts:()=>readOnly};assert.throws(()=>new NativeFortNotify(client,templates,new Uint8Array(86),null),/87BYTE/u);const suppressed=new NativeFortNotify(client,templates,options,null);suppressed.changed(1);assert.equal(templates.currentSection(1),'Terr19');readOnly=0;assert.throws(()=>suppressed.changed(1),/permissions/u);
    const saved=[];new NativeFortNotify(client,templates,options,{permissions:(name,mode)=>assert.deepEqual([name,mode],['retry.fort',0x180]),write:(name,bytes)=>saved.push([name,bytes.slice()])}).changed(1);assert.equal(saved.length,1);assert.equal(saved[0][0],'retry.fort');assert.equal(saved[0][1][0],0x46);assert.equal(templates.currentSection(1),'Terr19');
});
