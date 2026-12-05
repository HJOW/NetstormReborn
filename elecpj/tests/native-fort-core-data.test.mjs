// 공개 CPP의 전체 CoreData와 같은 Client seed/게임·CRT 난수 최종 상태를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {nativeFortCoreDataCase} from './native-fort-core-data-support.mjs';
import {writeNativeFortCoreData} from '../src/network/native-fort-core-data.js';
import {NativeFortCoreRefresh} from '../src/network/native-fort-core-refresh.js';
import {NativeFortSnapshotStreams} from '../src/network/native-fort-snapshot-streams.js';
import {ClientGameplayGlobals} from '../../webpj/www/core/client-gameplay-globals.js';
import {ClientCoreDataGlobals} from '../../webpj/www/core/client-core-data-globals.js';
import {ClientPlayerRecords} from '../../webpj/www/core/client-player-records.js';
import {ClientRandomGlobals} from '../../webpj/www/core/random.js';
import {CampaignTemplateStorage} from '../../webpj/www/core/campaign-template-storage.js';
import {SidPool} from '../../webpj/www/core/sid-pool.js';
import {SECTION_NAMES} from '../../webpj/www/assets/fort.js';
// 빈 결과도 CPP와 동일한 전체 BYTE 표기로 보존한다.
function hex(bytes) { return bytes.length?Buffer.from(bytes).toString('hex'):'-'; }

test('CPP32사례의 전체276BYTE CoreData·현재 포인터/부분 실패와 seed0/상위 WORD/재시도·난수 최종 상태가 같다',()=>{
    for(const [base,expectedCount] of [['native-fort-core-refresh',23],['native-fort-core-data',9]]){const file='./fixtures/'+base+'-cpp-20261205.tsv',bytes=fs.readFileSync(new URL(file,import.meta.url)),meta=JSON.parse(fs.readFileSync(new URL(file+'.json',import.meta.url),'utf8'));assert.equal(createHash('sha256').update(bytes).digest('hex'),meta.sha256);let current,name,count=0;
        for(const line of bytes.toString('utf8').trimEnd().split('\n')){const row=line.split('\t');if(row[0]==='case'){name=row[1];current=nativeFortCoreDataCase(name);count++;assert.equal(current.trace?Buffer.from(current.trace).toString('hex'):'-',row[2],name+' trace');}else if(['player','cache','current','saved'].includes(row[0]))assert.equal(hex(current[row[0]]),row[1],name+' '+row[0]);else if(row[0]==='random')assert.deepEqual(current.random,row.slice(1).map(Number),name+' 현재 난수 전역');else if(row[0]==='outer')assert.equal(row[1]!=='-',current.failed,name+' 공개 부모 실패');else assert.fail('미등록 CPP 관측 행:'+row[0]);} // 접두와 seed/SP 전체 바이트를 포함해 두 보존 관측의 모든 행을 비교한다.
        assert.equal(count,expectedCount);
    } // 기존23사례는 수정하지 않고 새 seed9사례를 별도 출처로 대조한다.
});

// 현재 Player/Core와 실제 두 Template를 가진 독립 입력이다.초기 post는 원문 자연 반환을 선택한다.
function scene() {
    const game=new ClientGameplayGlobals(),core=new ClientCoreDataGlobals(),players=new ClientPlayerRecords(),random=new ClientRandomGlobals(),templates=new CampaignTemplateStorage();players.initialize(()=>{});core.players=players.records();core.select(game.player,0,1,1);
    for(const slot of [1,2]){const sections=SECTION_NAMES.map(()=>new Uint8Array());sections[SECTION_NAMES.indexOf('State')]=new Uint8Array(28).fill(0x5a);templates.install(slot,{sections},'core-data'+slot+'.fort');} // manager 복구와 늦은 current 선택에 같은 실제 저장소를 쓴다.
    const storage={pool:new SidPool(),types:Array.from({length:256},()=>({flags1:0,techBitIndex:-1})),ownerMode:{challenge:false},assertDisplay:()=>assert.fail('선택하지 않은 Native 진단')},client={surfaceStorage:()=>storage,gameplayGlobals:()=>game,coreDataGlobals:()=>core,randomGlobals:()=>random},refresh=new NativeFortCoreRefresh(storage,game,players,core,templates);return{game,core,players,random,templates,storage,client,refresh};
}

test('Native CoreData는 manager/메타 진단 후 post/editor 자연 반환에서 Core/난수/시각 장치를 선택하지 않는다',()=>{
    const s=scene(),trace=[],stop=()=>assert.fail('자연 반환에서 선택하지 않은 장치');new DataView(s.templates.headers().buffer).setUint32(20,0,true);s.storage.ownerMode.challenge=true;s.storage.assertDisplay=(expression,file,line)=>{trace.push([expression,file,line]);if(line===0x45f)s.templates.borrow(1,2);};s.client.coreDataGlobals=stop;s.client.randomGlobals=stop;writeNativeFortCoreData(s.client,s.templates,1,{refresh:stop},stop);assert.deepEqual(trace,[['tm','\\Ns\\O\\Template.cpp',0x45f],['!inMetamapMode','\\Ns\\O\\Template.cpp',0x460]]);assert.equal(s.templates.template(2).sections[SECTION_NAMES.indexOf('CoreData')].length,0);
    s.storage.ownerMode.challenge=false;s.game.world.missionPost=false;s.game.world.editor=1;writeNativeFortCoreData(s.client,s.templates,1,{refresh:stop},stop);assert.equal(s.templates.template(2).sections[SECTION_NAMES.indexOf('CoreData')].length,0);
});

test('Native CoreData는 현재 owner 진단과 같은 Core 갱신 뒤 고정 Player/반환 stream을 유지한다',()=>{
    const s=scene(),trace=[],streams=new NativeFortSnapshotStreams(s.templates),write=streams.write.bind(streams);s.game.world.missionPost=false;s.core.select(s.game.player,0,2,1);s.random.fortCoreSeed=1;s.storage.assertDisplay=(expression,file,line)=>trace.push([expression,file,line]);streams.write=(token,bytes)=>{write(token,bytes);s.templates.findSection(1,'State');};const selected=s.core.current;
    writeNativeFortCoreData(s.client,s.templates,1,s.refresh,()=>assert.fail('비영 seed의 시각 선택'),{streams});assert.deepEqual(trace,[['getPlayerId() == myPlayerId()','\\Ns\\O\\Template.cpp',0x467]]);assert.equal(s.core.current,selected);const saved=s.templates.template(1).sections[SECTION_NAMES.indexOf('CoreData')];assert.equal(saved.length,276);assert.deepEqual(saved.subarray(0,10),s.players.records().subarray(180+0x6c,180+0x6c+10));assert.deepEqual([...s.templates.state(1).bytes],new Array(28).fill(0x5a));
});
