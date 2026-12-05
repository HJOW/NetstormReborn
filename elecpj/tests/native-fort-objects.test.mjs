// 공개 CPP Objects/Territory 접두의 모든 섹션·부분 출력과 현재 전역을 실제 Native 어댑터와 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {SECTION_NAMES} from '../../webpj/www/assets/fort.js';
import {nativeFortObjectsCase} from './native-fort-objects-support.mjs';
import {NativeFortObjects} from '../src/network/native-fort-objects.js';
import {ClientGameplayGlobals} from '../../webpj/www/core/client-gameplay-globals.js';
import {ClientPlayerRecords} from '../../webpj/www/core/client-player-records.js';
import {CampaignTemplateStorage} from '../../webpj/www/core/campaign-template-storage.js';
import {SidPool} from '../../webpj/www/core/sid-pool.js';
import {ChunkMap} from '../../webpj/www/assets/territory.js';
// 빈 결과와 NUL도 CPP의 같은 전체 BYTE 표기로 보존한다.
function hex(bytes) { return bytes.length?Buffer.from(bytes).toString('hex'):'-'; }

test('CPP Native 객체/지형50사례의 전체 Terr/Chaff/Territory·현재 Hash/섬·진단/부분 상태가 같다',()=>{
    const bytes=fs.readFileSync(new URL('./fixtures/native-fort-objects-cpp-20261205.tsv',import.meta.url)),meta=JSON.parse(fs.readFileSync(new URL('./fixtures/native-fort-objects-cpp-20261205.tsv.json',import.meta.url),'utf8'));assert.equal(createHash('sha256').update(bytes).digest('hex'),meta.sha256);let current,name,count=0;
    for(const line of bytes.toString('utf8').trimEnd().split('\n')){const row=line.split('\t');if(row[0]==='case'){name=row[1];current=nativeFortObjectsCase(name);count++;assert.deepEqual([Number(current.failed),current.trace?Buffer.from(current.trace).toString('hex'):'-',current.owner],[Number(row[2]),row[3],Number(row[4])],name);}else if(row[0]==='section')assert.equal(hex(current.sections[SECTION_NAMES.indexOf(row[1])]),row[2],name+' '+row[1]);else if(row[0]==='temp')assert.deepEqual([...current.temp.slice(0,3),hex(current.temp[3]),current.temp[4]],[...row.slice(1,4).map(Number),row[4],Number(row[5])],name+' Temp');else if(row[0]==='globals')assert.deepEqual(current.globals,row.slice(1).map(Number),name+' 공유 전역');else if(row[0]==='outer'){assert.notEqual(row[1],'-',name+' 실제 Mission 진입 또는 앞선 실패');assert.equal(Number(!current.failed),Number(row[2]),name+' 뒤따른 Money 증거');}else assert.fail('미등록 CPP 관측 행:'+row[0]);} // 실패한 첫 청크에서 아직 쓰지 않은 countWORD2BYTE만 명시 마스크한 관측이다.
    assert.equal(count,50);
});

test('Native Territory selector는 진단이 교체한 현재 지도와 첫 record를 사용한다',()=>{
    const game=new ClientGameplayGlobals(),players=new ClientPlayerRecords(),templates=new CampaignTemplateStorage(),sections=SECTION_NAMES.map(()=>new Uint8Array()),records=new Uint8Array(120);players.initialize(()=>{});game.player.battleOwner=1;records[1]=1;sections[SECTION_NAMES.indexOf('Territory')]=records;templates.install(1,{sections},'current-chunks.fort');const storage={pool:new SidPool(),types:[],ownerMode:{fort:true},chunks:new ChunkMap(1,1),islands:new Uint8Array(3204)},fields=new DataView(storage.islands.buffer);fields.setUint32(0,1,true);fields.setUint32(8,1,true);fields.setUint32(12,1,true);storage.islands[16]=0;storage.islands[17]=1;storage.chunks.mode=0;storage.chunks.at(0,0).island=0;storage.chunks.at(0,0).record.fill(1);let calls=0;
    storage.assertDisplay=(expression,file,line)=>{assert.deepEqual([expression,file,line],['isValid()','\\Ns\\O\\Chunkmap.cpp',0xb7]);calls++;storage.chunks=new ChunkMap(2,1);storage.chunks.mode=1;storage.chunks.at(0,0).island=0;storage.chunks.at(0,0).record.fill(9);};new NativeFortObjects({playerRecords:()=>players,randomGlobals:()=>assert.fail('일반 Territory의 난수 선택')},templates,storage,game).territory(1);assert.equal(calls,1);assert.deepEqual([...templates.template(1).sections[SECTION_NAMES.indexOf('Territory')].subarray(0,6)],new Array(6).fill(9));
});
