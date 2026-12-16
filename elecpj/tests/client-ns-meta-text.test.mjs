// 실제 NSInfo와 공유 스크롤 글자 버퍼에서 메타 문맥과 행 추가를 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {netstormEditorClientScene} from './netstorm-editor-client-support.mjs';
import {ProductionMaintenancePanel} from '../../webpj/www/core/raw-production-maintenance.js';
import {ClientLanNsInfoGlobals} from '../src/network/client-lan-ns-info-globals.js';
import {ClientNsHud} from '../src/editor/client-ns-hud.js';
import {ClientNsMetaText} from '../src/editor/client-ns-meta-text.js';

test('실제 공유 버퍼의 문맥·플래그와 줄을 갱신하고 반납한다',t=>{
 const {app}=netstormEditorClientScene(t);app._ensureClientChatInitialized();app._clientNsInfo=new ClientLanNsInfoGlobals();const production={session:null,panel:new ProductionMaintenancePanel(),maintenance:null,ui:null,worldBound:false};app._campaignProduction=production;let owner;
 try{app._createCampaignProductionHud(production);const root=app._clientGump;owner=new ClientNsHud(app,root,production.ui,{handle:()=>0,metamapLayout:()=>{}});const token=owner.create(),roster=root.node(token).roster,parts=production.ui.borrowNsInfoParts(),text=new ClientNsMetaText(root,parts,app._resources.fonts),flags=text.textFlags(roster);
  flags.value=0x123;assert.equal(root.node(roster).textFlags,0x123);text.replace(roster,'');text.append(roster,'One\n',[2,0,1,0,0,0,1,1],7);text.appendDefault(roster,'Two\n');const binding=parts.buffers.binding(root.node(roster).buffer);assert.equal(binding.state.lineCount,2);assert.equal(binding.state.dirty,1);text.wrap(roster,0);
 }finally{owner?.dispose();production.ui?.close();production.hud?.close();app._campaignProduction=null;}
});
