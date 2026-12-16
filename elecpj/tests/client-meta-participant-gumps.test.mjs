// 실제 Client 공유 글자·Slider·등록표로 메타 이름표를 생성하고 반납한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {netstormEditorClientScene} from './netstorm-editor-client-support.mjs';
import {ProductionMaintenancePanel} from '../../webpj/www/core/raw-production-maintenance.js';
import {ClientMetaParticipantGumps} from '../src/editor/client-meta-participant-gumps.js';

// 같은 HUD 공장으로 만든 이름표의 실제 등록·버퍼·Slider 수명을 확인한다.
test('메타 참가자 이름표는 공유 글자 공장과 같은 Gump 수명을 쓴다',t=>{
 const {app}=netstormEditorClientScene(t);app._ensureClientChatInitialized();const production={session:null,panel:new ProductionMaintenancePanel(),maintenance:null,ui:null,worldBound:false};app._campaignProduction=production;let gumps;
 try{
  app._createCampaignProductionHud(production);const root=app._clientGump,parts=production.ui.borrowNsInfoParts(),before=root.createState().count;gumps=new ClientMetaParticipantGumps(root,production.ui);const token=gumps.createName(),node=gumps.node(token),buffer=node.buffer;
  assert.ok(node.slider);assert.ok(parts.buffers.binding(buffer));assert.ok(root.createState().count>before);gumps.selectable(token,0);assert.equal(node.flags&0x200,0x200);gumps.selectable(token,1);assert.equal(node.flags&0x200,0);gumps.scrollable(token,0);gumps.replaceText(token,'',0);
  gumps.dispose();assert.equal(root.node(token),null);assert.equal(root.createState().count,before);assert.throws(()=>parts.buffers.binding(buffer),/등록 토큰 없음/u);assert.throws(()=>gumps.createName(),/반납/u);gumps.dispose();
  const construct=parts.scrolling.construct;gumps=new ClientMetaParticipantGumps(root,production.ui);parts.scrolling.construct=()=>{throw new Error('생성 중단');};
  try{assert.throws(()=>gumps.createName(),/생성 중단/u);}finally{parts.scrolling.construct=construct;}gumps.dispose();assert.equal(root.createState().count,before);
 }finally{gumps?.dispose();production.ui?.close();production.hud?.close();app._campaignProduction=null;}
});
