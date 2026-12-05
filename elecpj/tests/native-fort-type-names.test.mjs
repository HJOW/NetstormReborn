// 공개 Native Fort 실행의 TypeNames 접두와 후단 생성 증거를 실제 NoWorld JS 어댑터와 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {SECTION_NAMES} from '../../webpj/www/assets/fort.js';
import {nativeFortTypeNamesCase} from './native-fort-type-names-support.mjs';
import {snapshotNativeFortTypeNames} from '../src/network/native-fort-type-names.js';
import {netstormEditorClientScene} from './netstorm-editor-client-support.mjs';

// 빈 데이터도 관측과 같은 명시 기호로 표현한다.
function hex(bytes) { return bytes.length?Buffer.from(bytes).toString('hex'):'-'; }

test('CPP 공개 Native 저장의 TypeNames16사례 접두·State·고정 count와 후단 생성으로 구별한 성공/실패가 같다',()=>{
    const bytes=fs.readFileSync(new URL('./fixtures/native-fort-type-names-cpp-20261205.tsv',import.meta.url)),meta=JSON.parse(fs.readFileSync(new URL('./fixtures/native-fort-type-names-cpp-20261205.tsv.json',import.meta.url),'utf8'));assert.equal(createHash('sha256').update(bytes).digest('hex'),meta.sha256);let current,name,count=0;
    for(const line of bytes.toString('utf8').trimEnd().split('\n')){const row=line.split('\t');if(row[0]==='case'){name=row[1];current=nativeFortTypeNamesCase(name);count++;assert.deepEqual([Number(current.failed),current.trace?Buffer.from(current.trace).toString('hex'):'-',current.owner,current.count],[Number(row[2]),row[3],Number(row[4]),Number(row[5])],name);}else if(row[0]==='names'){let actual;try{actual=[1,hex(current.templates.template(1).sections[SECTION_NAMES.indexOf('TypeNames')])];}catch{actual=[0,'-'];}assert.deepEqual(actual,[Number(row[1]),row[2]],name+' names');}else if(row[0]==='state'){let actual;try{const state=current.templates.state(1);actual=[1,state.position,state.end,hex(state.bytes)];}catch{actual=[0,0,0,'-'];}assert.deepEqual(actual,[...row.slice(1,4).map(Number),row[4]],name+' state');}else if(row[0]==='outer'){assert.notEqual(row[1],'-',name+' 전체 Native는 후단 경계에서 중단');assert.equal(Number(row[3]),Number(!current.failed),name+' Technology 새 생성 수명 증거');}else assert.fail('미등록 CPP 관측 행:'+row[0]);} // 전체 관측을 진행하며 공개 전체 저장의 완료로 잘못 세지 않는다.
    assert.equal(count,16);
});

test('현재 실제 Client의 TypeNames는 World 없이 같은 전체 TYPE·Template·State를 사용한다',(t)=>{
    const {app}=netstormEditorClientScene(t),templates=app._clientTemplates,storage=app._surfaceStorage,game=app._clientGameplay,sections=SECTION_NAMES.map(()=>new Uint8Array()),state=new Uint8Array(28);state[17]=1;sections[SECTION_NAMES.indexOf('State')]=state;templates.install(1,{sections},'native-names.fort');game.player.templateOwner=1;const before=app._clientLocal.state().next.slice();assert.equal(app._campaignWorld,null);
    snapshotNativeFortTypeNames({surfaceStorage:()=>storage,gameplayGlobals:()=>game},templates,1);const bytes=templates.template(1).sections[SECTION_NAMES.indexOf('TypeNames')];assert.equal(bytes.length,1+storage.types.length*4);assert.equal(bytes[0],storage.types.length&255);assert.deepEqual([...templates.state(1).bytes],[...state]);assert.equal(app._campaignWorld,null);assert.deepEqual(app._clientLocal.state().next,before);
});
