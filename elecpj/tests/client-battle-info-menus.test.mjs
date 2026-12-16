// 실제 공통 메뉴 장치로 BattleInfo 정렬 메뉴를 만들고 controlled 스택을 닫는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {netstormEditorClientScene} from './netstorm-editor-client-support.mjs';
import {ProductionMaintenancePanel} from '../../webpj/www/core/raw-production-maintenance.js';
import {ClientBattleInfoMenus} from '../src/editor/client-battle-info-menus.js';

test('실제 공유 메뉴에 현재 좌표와 정렬 명령을 작성한다',t=>{const {app}=netstormEditorClientScene(t);app._ensureClientChatInitialized();const production={session:null,panel:new ProductionMaintenancePanel(),maintenance:null,ui:null,worldBound:false};app._campaignProduction=production;try{app._createCampaignProductionHud(production);const parts=production.ui.borrowNsInfoParts(),menu=parts.menu,root=app._clientGump;let token=0,reads=0;const attach=menu.attach.bind(menu);menu.attach=(point,parent)=>{token=menu.current();assert.deepEqual(point,{x:40,y:50});attach(point,parent);};const adapter=new ClientBattleInfoMenus(parts,{mouse:()=>({x:40,y:50}),translate:text=>text,read:()=>{reads++;return 0x02000131;}});adapter.sort({mode:1});const node=root.node(token);assert.ok(node);assert.equal(node.itemCount,2);assert.equal(menu.current(),0);assert.equal(reads,2);assert.equal(menu.instances()>0,true);}finally{production.ui?.close();production.hud?.close();app._campaignProduction=null;}});

