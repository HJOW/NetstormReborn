// 실제 HUD 조립물의 글자 장치를 같은 Client와 메뉴 수명에서 빌리는 검사다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {netstormEditorClientScene} from './netstorm-editor-client-support.mjs';
import {ProductionMaintenancePanel} from '../../webpj/www/core/raw-production-maintenance.js';

// World 없이 실제 생산 메뉴를 만들고 빌린 파생 자식과 소멸을 확인한다.
test('NSInfo는 실제 생산 메뉴의 글자와 스크롤을 빌리고 종료 뒤 다시 빌리지 못한다',(t)=>{
 const {app}=netstormEditorClientScene(t);app._ensureClientChatInitialized();
 const production={session:null,panel:new ProductionMaintenancePanel(),maintenance:null,ui:null,worldBound:false};app._campaignProduction=production;
 try {
  app._createCampaignProductionHud(production);const root=app._clientGump,ui=production.ui,parts=ui.borrowNsInfoParts();
  assert.strictEqual(parts,ui.borrowNsInfoParts());assert.ok(Object.isFrozen(parts));
  const token=parts.scrolling.allocate();parts.scrolling.construct(token,40,40,0,0);parts.scrolling.setWrap(token,0);
  assert.equal(parts.buffers.binding(root.node(token).buffer).state.noWrap,1);parts.scrolling.setWrap(token,1);
  assert.equal(parts.buffers.binding(root.node(token).buffer).state.noWrap,0);root.remove(token);assert.equal(root.node(token),null);
  const text=parts.text.allocate();parts.text.construct(text,0,0,0,0);root.remove(text);assert.equal(root.node(text),null);
  ui.close();assert.throws(()=>ui.borrowNsInfoParts(),/반납된 공유 메뉴/u);
 } finally {production.ui?.close();production.hud?.close();app._campaignProduction=null;}
});
