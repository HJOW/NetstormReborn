// 공개 Native Battle의 Technology 접두를 같은 현재 Player/Pool/TYPE와 고정 stream으로 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {nativeFortContentsCase} from './native-fort-contents-support.mjs';
import {NativeFortContents} from '../src/network/native-fort-contents.js';
import {NativeFortSnapshotStreams} from '../src/network/native-fort-snapshot-streams.js';
import {CampaignTemplateStorage} from '../../webpj/www/core/campaign-template-storage.js';
import {ClientPlayerRecords} from '../../webpj/www/core/client-player-records.js';
import {ClientGameplayGlobals} from '../../webpj/www/core/client-gameplay-globals.js';
import {SidPool} from '../../webpj/www/core/sid-pool.js';
import {SECTION_NAMES} from '../../webpj/www/assets/fort.js';

// 빈 결과와 NUL도 CPP와 같은 전체 BYTE로 표현한다.
function hex(bytes) { return bytes.length?Buffer.from(bytes).toString('hex'):'-'; }

test('CPP Native Technology28사례의 현재 Player/내용물·QA/목록 플래그·중첩·진단/부분 실패가 같다',()=>{
    const bytes=fs.readFileSync(new URL('./fixtures/native-fort-contents-cpp-20261205.tsv',import.meta.url)),meta=JSON.parse(fs.readFileSync(new URL('./fixtures/native-fort-contents-cpp-20261205.tsv.json',import.meta.url),'utf8'));assert.equal(createHash('sha256').update(bytes).digest('hex'),meta.sha256);let current,name,count=0;
    for(const line of bytes.toString('utf8').trimEnd().split('\n')){const row=line.split('\t');if(row[0]==='case'){name=row[1];current=nativeFortContentsCase(name);count++;assert.deepEqual([Number(current.failed),current.trace?Buffer.from(current.trace).toString('hex'):'-'],[Number(row[2]),row[3]],name);}else if(row[0]==='saved')assert.equal(hex(current.saved),row[1],name+' Technology');else if(row[0]==='outer'){assert.notEqual(row[1],'-',name+' 전체 Native는 후단에서 중단');assert.equal(Number(row[2]),Number(!current.failed),name+' 뒤따른 Deck 생성 수명');}else assert.fail('미등록 CPP 관측 행:'+row[0]);} // 공개 접두의 모든 행을 대조하며 전체 Native 완료로 세지 않는다.
    assert.equal(count,28);
});

test('Native Technology는 현재 Player 기술을 Create 전에 캡처하고 manager 진단의 복구/예외를 유지한다',()=>{
    const templates=new CampaignTemplateStorage(),players=new ClientPlayerRecords(),game=new ClientGameplayGlobals(),pool=new SidPool(),types=Array.from({length:256},()=>({flags1:0,contentListFlags:0,containerListFlags:0}));players.initialize(()=>{});game.player.playerKnown=1;game.player.battleOwner=1;
    for(const slot of [1,2])templates.install(slot,{sections:SECTION_NAMES.map(()=>new Uint8Array())},'technology'+slot+'.fort'); // 실제 두 manager의 빌림을 바꾸는 외곽 입력이다.
    const parent=pool.allocate(),first=pool.allocate(),other=pool.allocate(),fields=new DataView(players.records().buffer),raw=(sid)=>pool.allocated(sid);raw(parent)[10]=50;raw(first)[10]=6;raw(first)[18]=100;raw(first)[20]=4;new DataView(raw(parent).buffer,raw(parent).byteOffset+6,2).setUint16(0,first,true);fields.setUint32(180+0x9c,parent,true);
    let diagnostics=0;const storage={pool,types,assertDisplay:(expression,file,line)=>{assert.deepEqual([expression,file,line],['tm','\\Ns\\O\\Template.cpp',0x4a6]);diagnostics++;templates.borrow(1,2);}},streams=new NativeFortSnapshotStreams(templates),create=streams.create.bind(streams),body=new NativeFortContents(storage,game,players,templates,{streams});new DataView(templates.headers().buffer).setUint32(20,0,true);
    streams.create=(slot,manager,name)=>{fields.setUint32(180+0x9c,other,true);return create(slot,manager,name);};body.technology(1);assert.equal(diagnostics,1);assert.equal(body.currentTechnology(),other);assert.deepEqual([...templates.template(2).sections[SECTION_NAMES.indexOf('Technology')]],[1,100,4]);
    new DataView(templates.headers().buffer).setUint32(20,0,true);storage.assertDisplay=()=>{throw new Error('명시 기술 진단 중단');};assert.throws(()=>body.technology(1),/명시 기술 진단 중단/u);assert.deepEqual([...templates.template(2).sections[SECTION_NAMES.indexOf('Technology')]],[1,100,4]);
});
