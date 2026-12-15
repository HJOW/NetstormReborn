// 실제 Client 하위 위젯으로 NSInfo를 생성하며 입력·표시는 시험 장치로 격리한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {netstormEditorClientScene} from './netstorm-editor-client-support.mjs';
import {ProductionMaintenancePanel} from '../../webpj/www/core/raw-production-maintenance.js';
import {ClientStoneControls} from '../../webpj/www/ui/client-stone-controls.js';
import {ButtonGumpState} from '../../webpj/www/ui/button-gump.js';
import {StoneButtonGumpNode,StoneButtonGumpState} from '../../webpj/www/ui/stone-button-gump.js';
import {GumpBackgroundAssets} from '../../webpj/www/render/gump-background-draw.js';
import {createMixedGumpTextMeasure} from '../../webpj/www/ui/client-text-entry-controls.js';
import {decodeGumpTextContext} from '../../webpj/www/render/gump-text-draw.js';
import {ClientNsCreateControls} from '../src/editor/client-ns-create-controls.js';

// 실제 소유자의 위젯을 사용하되 입력과 번역 장치는 진단용이다.
test('실제 하위 위젯에서 전체 NSInfo 생성과 정리가 진행된다',(t)=>{
 const {app}=netstormEditorClientScene(t);app._ensureClientChatInitialized();
 const production={session:null,panel:new ProductionMaintenancePanel(),maintenance:null,ui:null,worldBound:false};app._campaignProduction=production;
 let stones,ns;
 try {
  app._createCampaignProductionHud(production);const root=app._clientGump,parts=production.ui.borrowNsInfoParts(),game=app._gameAssets,fonts=app._resources.fonts,screen=app._clientPaletteScreen,colors=screen.colors();
  const buttonState=new ButtonGumpState(),stoneState=new StoneButtonGumpState(),assets=new GumpBackgroundAssets(game),measure=createMixedGumpTextMeasure(fonts),type=game.find('fortGump').block+70;
  Object.assign(buttonState,{valueEvent:0x02000070,clickEvent:0x0200002c,rightEvent:0x02000012,repeatEvent:0x0200002f,baseColor:56});
  Object.assign(stoneState,{color:49,palette:{black:colors.basic[0],white:colors.basic[7],edge:colors.basic[8]},backgroundType:type,backgroundFrame:1});
  stones=new ClientStoneControls(root,{buttonState,stoneState,backgroundColor:()=>35,type:value=>assets.type(value),frame:(...args)=>assets.frame(...args),output:{fonts,background:parts.background},now:()=>0,poll:()=>0,sound:()=>{},baseEvent:()=>0,
   measure:(_token,label,context,output,maximum)=>{const [w,h]=measure(label,decodeGumpTextContext(context),maximum|0);output.width=w;output.height=h;}});
  const globals={current:0},values={0x540421:6,0x540440:37,0x540457:60,0x5ca920:type,0x5ca924:0,0x5467b8:0,0x5411c8:type,0x5bec3c:49,0x540bac:0x50c894,0x594fc8:0,0x595344:0};
  const devices={read:address=>{if(!(address in values))throw new Error('미지 전역');return values[address];},type:value=>value+0x100000,translate:token=>({0x50c894:'~w~E%s\nPlayers in Zone %d\n',0x50cd3c:'~r~EBATTLEMASTER',0x50cd2c:'Start Battle'}[token]),serverName:()=>'',formatZone:(format,name,zone)=>format.replace('%s',name).replace('%d',String(zone)),assertion:line=>{throw new Error(String(line));},handle:()=>0,draw:()=>{},metamapLayout:()=>{throw new Error('선택되지 않은 메타 배치');}};
  ns=new ClientNsCreateControls(root,parts,stones,globals,devices);const state=root.createState(),before={count:state.count,serial:state.serial},token=ns.create();
  const info=root.node(token),battle=root.node(info.battle),buffers=[info.roster,info.title,battle.title,battle.body,...info.players.map(player=>root.node(player).text)].map(child=>root.node(child).buffer);
  assert.equal(globals.current,token);assert.equal(info.players.length,8);assert.equal(info.flags&1,0);assert.equal(state.count-before.count,130);assert.equal(state.serial-before.serial,130);
  assert.equal(new Set(buffers).size,12);
  for(const buffer of buffers)assert.ok(parts.buffers.binding(buffer)); // 각각 실제 독립 글자 버퍼다.
  assert.equal(parts.buffers.binding(root.node(battle.title).buffer).state.noWrap,1);
  for(const player of info.players){ // cpppj 실제 조립 검사와 같은 여덟 행의 버튼·글자·돌 자식이다.
   const row=root.node(player),button=root.node(row.button),start=root.node(row.start),scroll=root.node(row.text);
   assert.equal(row.command,37);assert.equal(row.player,0);assert.equal(button.entry,0);assert.equal(button.command,56);assert.deepEqual([button.baseWidth,button.baseHeight,button.buttonFlags&6],[16,15,6]);
   assert.equal(Buffer.from(start.label).subarray(0,12).toString('ascii'),'Start Battle');assert.ok(scroll.slider);assert.equal(root.node(scroll.slider).parent,row.text);
  }
  info.baseWidth=info.width=640;info.baseHeight=info.height=480;root.attach(token,0,0,root.createState().entries[0],0);
  assert.equal(root.node(info.background).baseWidth,640);assert.equal(root.node(info.background).baseHeight,480); // 실제 일반 NSInfo 기하를 적용한다.
  const second=ns.create();assert.notEqual(second,token);assert.equal(globals.current,second);assert.equal(state.count-before.count,260);
  root.remove(token);assert.equal(state.count-before.count,130);assert.ok(root.node(second));
  ns.dispose();assert.equal(state.count,before.count);assert.equal(globals.current,second); // 원문은 죽은 current 전역을 지우지 않는다.
  assert.throws(()=>ns.create(),/반납된 NSInfo 생성기/u);ns.dispose();
  for(const buffer of buffers)assert.throws(()=>parts.buffers.binding(buffer),/StyleTextBuffer 등록 토큰 없음/u); // 정상 루트의 반납된 버퍼 조회를 실제 저장소가 거부한다.
  // 첫 제목·미등록 돌 버튼·선택된 메타 배치의 각 실패 시점에서 실제 부분 생성을 반납한다.
  for(const failure of ['title','start','metamap','stoneDraw']){
   const failedGlobals={current:0},failedDevices={...devices,
    // 번역 실패를 원문 생성 순서의 서로 다른 깊이에서 발생시킨다.
    translate:token=>{if(failure==='title'||(failure==='start'&&token===0x50cd2c))throw new Error('번역 실패');return devices.translate(token);},
    // 메타 관문을 실제로 선택하고 후속 배치 장치의 오류를 보존한다.
    read:address=>failure==='metamap'&&(address===0x594fc8||address===0x595344)?1:devices.read(address),
   };
   const bindDraw=root.bindDraw.bind(root),allocateStone=stones.allocate.bind(stones),directStones=new Set();let failedStone=0;
   // 돌 버튼 출력 결선 실패가 NSInfo 소유권 등록 뒤에 일어나야 반납할 수 있다.
   if(failure==='stoneDraw'){
    // 빌린 Slider 내부 돌 버튼과 NSInfo가 직접 할당한 Start 버튼을 구별한다.
    stones.allocate=(...args)=>{const current=allocateStone(...args);directStones.add(current);return current;};
    root.bindDraw=(current,...args)=>{
     if(directStones.has(current)&&root.node(current) instanceof StoneButtonGumpNode){failedStone=current;throw new Error('돌 출력 결선 실패');}
     return bindDraw(current,...args);
    };
   }
   try{
    ns=new ClientNsCreateControls(root,parts,stones,failedGlobals,failedDevices);
    assert.throws(()=>ns.create(),failure==='metamap'?/선택되지 않은 메타 배치/u:failure==='stoneDraw'?/돌 출력 결선 실패/u:/번역 실패/u);
    assert.equal(failedGlobals.current,0);ns.dispose();assert.equal(state.count,before.count,failure);
    if(failedStone)assert.equal(root.node(failedStone),null);
   }finally{root.bindDraw=bindDraw;stones.allocate=allocateStone;}
  }
  stones.close();assert.equal(state.count,before.count);
 } finally {ns?.dispose();stones?.close();production.ui?.close();production.hud?.close();app._campaignProduction=null;}
});
