// 메타 참가자 부모가 같은 실제 공유 메뉴 작성기를 사용하는지 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {netstormEditorClientScene} from './netstorm-editor-client-support.mjs';
import {ProductionMaintenancePanel} from '../../webpj/www/core/raw-production-maintenance.js';
import {ClientMetaParticipantMenu} from '../src/editor/client-meta-participant-menu.js';

// CS의 비정렬 DWORD를 같은 BYTE 저장소에 쓴다.
function put(bytes,offset,value){new DataView(bytes.buffer,bytes.byteOffset,bytes.byteLength).setUint32(offset,value,true);}

// 자기 메뉴는 실제 공유 작성기의 제목과 두 항목을 같은 객체 부착 경계에 전달한다.
test('실제 공유 메뉴에 자기 참가자 항목을 작성한다',t=>{
 const {app}=netstormEditorClientScene(t);app._ensureClientChatInitialized();const production={session:null,panel:new ProductionMaintenancePanel(),maintenance:null,ui:null,worldBound:false};app._campaignProduction=production;
 try{app._createCampaignProductionHud(production);const parts=production.ui.borrowNsInfoParts(),menu=parts.menu,root=app._clientGump,record=new Uint8Array(460),calls=[];put(record,4,7);put(record,0xa4,2);put(record,0xb8,33);record[0x26]=65;
  menu.attachObject=(...args)=>calls.push([menu.current(),...args]);const adapter=new ClientMetaParticipantMenu(parts,{participant:()=>record,subscriber:()=>7,translate:text=>text,command:address=>address,playerMenu:()=>{throw new Error('타인 메뉴 불필요');},attachObject:()=>{throw new Error('타인 부착 불필요');}});
  adapter.open(3,{x:4,y:5});assert.equal(calls.length,1);const [token,object,x,y]=calls[0];assert.deepEqual([object,x,y],[33,4,5]);assert.equal(root.node(token).itemCount,2);
 }finally{production.ui?.close();production.hud?.close();app._campaignProduction=null;}
});

// 타인 메뉴는 현재 subscriber를 다시 읽고 실제 반환 토큰을 지정된 부착 장치에 넘긴다.
test('타인 참가자 메뉴는 현재 값과 반환 토큰을 부착한다',t=>{
 const {app}=netstormEditorClientScene(t);app._ensureClientChatInitialized();const production={session:null,panel:new ProductionMaintenancePanel(),maintenance:null,ui:null,worldBound:false};app._campaignProduction=production;
 try{app._createCampaignProductionHud(production);const parts=production.ui.borrowNsInfoParts(),record=new Uint8Array(460),calls=[];put(record,4,7);put(record,0xb8,33);let subscriber=9;
  parts.menu.attachObjectToken=(...args)=>calls.push(['attach',...args]);const adapter=new ClientMetaParticipantMenu(parts,{participant:()=>record,subscriber:()=>subscriber,translate:text=>text,command:address=>address,playerMenu:id=>(calls.push(['player',id]),11)});
  adapter.open(3,{x:4,y:5});assert.deepEqual(calls,[['player',7],['attach',11,33,4,5,parts.menu.root(),0]]);subscriber=7;parts.menu.attachObject=(...args)=>calls.push(['self',...args]);adapter.open(3,{x:6,y:8});assert.deepEqual(calls.at(-1),['self',33,6,8]);assert.throws(()=>adapter.open(3,{x:1.5,y:2}),/좌표/u);
 }finally{production.ui?.close();production.hud?.close();app._campaignProduction=null;}
});
