// 공개 전체 Native 저장의 모든 섹션과 독립 모드/owner 재조회·부분 실패 재시도를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {nativeFortSnapshotCase} from './native-fort-snapshot-support.mjs';
import {NativeFortSnapshotCall} from '../src/network/native-fort-snapshot.js';
import {ClientGameplayGlobals} from '../../webpj/www/core/client-gameplay-globals.js';
import {ClientPlayerRecords} from '../../webpj/www/core/client-player-records.js';
import {ClientRandomGlobals} from '../../webpj/www/core/random.js';
import {CampaignTemplateStorage} from '../../webpj/www/core/campaign-template-storage.js';
import {SidPool} from '../../webpj/www/core/sid-pool.js';
import {SquidHash} from '../../webpj/www/core/squid-hash.js';
import {ChunkMap} from '../../webpj/www/assets/territory.js';
import {SECTION_NAMES} from '../../webpj/www/assets/fort.js';

test('CPP 공개 Native 전체27사례/29호출의 모든35섹션·헤더·현재 전역/난수/파일과 실패/재시도가 같다',()=>{
    const bytes=fs.readFileSync(new URL('./fixtures/native-fort-snapshot-cpp-20261205.tsv',import.meta.url)),meta=JSON.parse(fs.readFileSync(new URL('./fixtures/native-fort-snapshot-cpp-20261205.tsv.json',import.meta.url),'utf8'));assert.equal(createHash('sha256').update(bytes).digest('hex'),meta.sha256);let current=[],index=0,name='',cases=0,calls=0;
    for(const line of bytes.toString('utf8').trimEnd().split('\n')){const row=line.split('\t');if(row[0]==='case'){calls++;if(row[2]==='0'){assert.equal(index,current.length,name+' 이전 사례 전체');name=row[1];current=nativeFortSnapshotCase(name).map((values)=>values.map(String));index=0;cases++;}}const actual=current[index++];if(row[0]==='outer'){assert.equal(row[1]==='-',actual[1]==='-',name+' 공개 부모 반환/호스트 예외');if(['mission-throw','diagnostic-throw','retry'].includes(name))assert.deepEqual(actual,row,name+' 명시 진단/미션 예외');}else assert.deepEqual(actual,row,name+' '+row[0]);} // 언어별 호스트 오류 문구 외의 모든 결과 BYTE를 대조한다.
    assert.equal(index,current.length);assert.equal(cases,27);assert.equal(calls,29);assert.equal(meta.cases,cases);assert.equal(meta.calls,calls);assert.equal(meta.rows,2128);
});

test('Native 전체 Battle의 CoreData 자연 반환은 선택하지 않은 Core/시각·Badges/파일 장치를 읽지 않는다',()=>{
    const game=new ClientGameplayGlobals(),players=new ClientPlayerRecords(),random=new ClientRandomGlobals(),templates=new CampaignTemplateStorage();players.initialize(()=>{});game.player.templateOwner=game.player.battleOwner=1;game.player.playerKnown=0;game.world.missionPost=true;game.fullDeck().value=1;
    const sections=SECTION_NAMES.map(()=>new Uint8Array());sections[SECTION_NAMES.indexOf('State')]=new Uint8Array(28);sections[SECTION_NAMES.indexOf('Territory')]=new Uint8Array(120);templates.install(1,{sections},'battle.fort');new DataView(templates.headers().buffer).setUint32(36,1,true);
    const storage={types:[],frames:[],pool:new SidPool(),hash:new SquidHash(),chunks:new ChunkMap(1,1),islands:new Uint8Array(3204),ownerMode:{battle:true,fort:false},links:{mission:false},assertDisplay:()=>assert.fail('예상 밖 전체 Battle 진단')},client={surfaceStorage:()=>storage,gameplayGlobals:()=>game,playerRecords:()=>players,randomGlobals:()=>random,coreDataGlobals:()=>assert.fail('생략된 CoreData의 Core 조회'),fortBadges:()=>assert.fail('Battle은 Badges를 저장하지 않음')};
    new NativeFortSnapshotCall(client,templates,storage,new Uint8Array(87),new Uint32Array(256),{current:()=>0},null,()=>assert.fail('생략된 CoreData의 시각 조회')).run(1,true);assert.equal(templates.template(1).sections[SECTION_NAMES.indexOf('CoreData')].length,0);assert.equal(templates.template(1).sections[SECTION_NAMES.indexOf('Money')].length,4);assert.equal(templates.currentSection(1),'Mission');
});
