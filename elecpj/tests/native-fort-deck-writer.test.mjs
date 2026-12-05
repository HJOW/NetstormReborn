// 실제 공개 Native Battle의 Deck 접두와 같은 장기 메모리/기존 writer 조합을 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {nativeFortDeckWriterCase} from './native-fort-deck-writer-support.mjs';
import {snapshotNativeFortDeck} from '../src/network/native-fort-deck.js';
import {NativeFortProductionDeck} from '../src/network/native-fort-production-deck.js';
import {NativeFortSnapshotStreams} from '../src/network/native-fort-snapshot-streams.js';
import {CampaignTemplateStorage} from '../../webpj/www/core/campaign-template-storage.js';
import {ClientPlayerRecords} from '../../webpj/www/core/client-player-records.js';
import {ClientGameplayGlobals} from '../../webpj/www/core/client-gameplay-globals.js';
import {SECTION_NAMES} from '../../webpj/www/assets/fort.js';

// 전체 BYTE와 빈 관측을 같은 형식으로 표현한다.
function hex(bytes) { return bytes.length?Buffer.from(bytes).toString('hex'):'-'; }

test('제품 Native Deck writer는 기존 공개 CPP31사례의 같은 블록·전체 저장 접두·부분 실패와 같다',()=>{
    const bytes=fs.readFileSync(new URL('./fixtures/native-fort-deck-cpp-20261205.tsv',import.meta.url)),meta=JSON.parse(fs.readFileSync(new URL('./fixtures/native-fort-deck-cpp-20261205.tsv.json',import.meta.url),'utf8'));assert.equal(createHash('sha256').update(bytes).digest('hex'),meta.sha256);let current,name,count=0;
    for(const line of bytes.toString('utf8').trimEnd().split('\n')){const row=line.split('\t');if(row[0]==='case'){name=row[1];current=nativeFortDeckWriterCase(name);count++;assert.deepEqual([Number(current.failed),current.trace?Buffer.from(current.trace).toString('hex'):'-'],[Number(row[2]),row[3]],name);}else if(row[0]==='deck'||row[0]==='saved')assert.equal(hex(current[row[0]]),row[1],name+' '+row[0]);else if(row[0]==='outer'){assert.notEqual(row[1],'-',name+' 전체 Native는 후단에서 중단');assert.equal(Number(row[2]),Number(!current.failed),name+' 뒤따른 Terr00 생성 수명');}else assert.fail('미등록 CPP 관측 행:'+row[0]);} // 각 사례의 전체 원문 결과를 비교하며 전체 저장 완료로 세지 않는다.
    assert.equal(count,31);
});

// 실제 장기 Deck과 State가 있는 두 Template를 설치한다. 갱신 생략은 원문의 현재 FullDeck 입력이다.
function scene() {
    const templates=new CampaignTemplateStorage(),players=new ClientPlayerRecords(),game=new ClientGameplayGlobals();players.initialize(()=>{});game.fullDeck().value=1;
    for(const slot of [1,2]){const sections=SECTION_NAMES.map(()=>new Uint8Array());sections[SECTION_NAMES.indexOf('State')]=new Uint8Array(28).fill(0x5a);templates.install(slot,{sections},'writer'+slot+'.fort');} // manager 복구와 늦은 current 선택에 같은 실제 저장소를 쓴다.
    const storage={ownerMode:{fort:true,battle:false},links:{mission:false},assertDisplay:()=>assert.fail('선택하지 않은 Native 진단')},client={surfaceStorage:()=>storage},deck=new NativeFortProductionDeck(client,storage,game,players,new Uint32Array(256),()=>6),token=deck.get(1),bytes=deck.bytes(token),fields=new DataView(bytes.buffer,bytes.byteOffset,bytes.byteLength);bytes.set([100,2,3,4,0xee,101,6,7,8,0xdd]);fields.setUint32(0x14c,2,true);const streams=new NativeFortSnapshotStreams(templates);return{templates,players,game,storage,client,deck,token,bytes,fields,streams};
}

test('Native Deck 저장 진단은 현재 manager를 복구한 뒤 같은 Player 블록을 쓰고 예외 때 앞선 효과만 남긴다',()=>{
    const s=scene(),headers=new DataView(s.templates.headers().buffer);headers.setUint32(20,0,true);let calls=0;
    s.storage.assertDisplay=(expression,file,line)=>{assert.deepEqual([expression,file,line],['tm','\\Ns\\O\\Template.cpp',0x4c4]);calls++;s.templates.borrow(1,2);};snapshotNativeFortDeck(s.client,s.templates,1,s.deck);assert.equal(calls,1);assert.deepEqual([...s.templates.template(2).sections[SECTION_NAMES.indexOf('Deck')]],[2,100,2,3,4,101,6,7,8]);assert.equal(s.deck.get(1),s.token);
    headers.setUint32(20,0,true);s.storage.assertDisplay=()=>{throw new Error('명시 진단 중단');};assert.throws(()=>snapshotNativeFortDeck(s.client,s.templates,1,s.deck),/명시 진단 중단/u);assert.deepEqual([...s.bytes.subarray(0,10)],[100,2,3,4,0xee,101,6,7,8,0xdd]);
});

test('Native Deck writer는 헤더 뒤 current 변경에도 같은 stream을 쓰고 용량 진단 전 BYTE와 진단 뒤 count를 구별한다',()=>{
    const s=scene(),write=s.streams.write.bind(s.streams),access=s.streams.access.bind(s.streams);let selectedFields,diagnostics=0;
    s.streams.write=(token,bytes)=>{write(token,bytes);s.templates.findSection(1,'State');};
    s.streams.access=(token,operation)=>access(token,(fields,memory)=>{selectedFields=new DataView(fields.buffer,fields.byteOffset,fields.byteLength);if(!diagnostics)selectedFields.setUint32(12,1,true);operation(fields,memory);});
    s.storage.assertDisplay=(expression,file,line)=>{assert.deepEqual([expression,file,line],['pos+length <= alloc','c:\\ns\\o\\memstream.h',0x24]);diagnostics++;selectedFields.setUint32(12,64,true);s.bytes[0]=99;s.bytes[1]=8;s.fields.setUint32(0x14c,1,true);};
    snapshotNativeFortDeck(s.client,s.templates,1,s.deck,{streams:s.streams});assert.equal(diagnostics,1);assert.deepEqual([...s.templates.template(1).sections[SECTION_NAMES.indexOf('Deck')]],[2,100,8,3,4]);assert.deepEqual([...s.templates.state(1).bytes],new Array(28).fill(0x5a));assert.equal(s.deck.get(1),s.token);
});
