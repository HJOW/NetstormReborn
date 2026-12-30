// 실제 Client Gump 등록표에서 NSInfo 크기·문맥과 부분 실패 정리를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {netstormEditorClientScene} from './netstorm-editor-client-support.mjs';
import {HudNsInfoNode} from '../../webpj/www/ui/hud-ns-info.js';
import {HudPlayerInfoNode,HudBattleInfoNode,HudPlayerButtonNode} from '../../webpj/www/ui/hud-ns-info-create.js';
import {GumpCreateNode} from '../../webpj/www/ui/gump-create.js';
import {ClientNsInfoAllocations} from '../src/editor/client-ns-allocations.js';

// 실제 Gump 표만 쓰고 미선택 글자/돌 공장의 파생 형식은 합성한다.
class TestNode extends GumpCreateNode {}
// 실제 Client 등록표와 시험용 하위 장치를 조립한다.
function scene(t){
 const {app}=netstormEditorClientScene(t),root=app._clientGump,events=[];
 const generic=()=>root.allocateDerived(new TestNode(),()=>0,(token,flags)=>root.lifetime().deleteScalar(token,flags));
 const parts={scrolling:{allocate:generic},text:{allocate:generic},stones:{allocate:generic}},handlers={handle:(...args)=>{events.push(['handle',...args]);return 0;},attach:(kind,token,x,y,parent,mode)=>{events.push(['attach',kind]);root.attachBase(token,x,y,parent,mode);},draw:(...args)=>events.push(['draw',...args])};
 return{root,events,parts,allocator:new ClientNsInfoAllocations(root,parts,handlers)};
}

// 첫 d8과 이후 d8은 각각 원문 NSInfo와 스크롤 공장으로 간다.
test('같은 크기의 루트·스크롤과 각 자식은 실제 등록표에 따로 산다',(t)=>{
 const {root,allocator,events}=scene(t),before=root.createState().count,rootToken=allocator.createRoot(()=>allocator.allocate(0xd8)),scroll=allocator.allocate(0xd8),player=allocator.allocate(0xbc),battle=allocator.allocate(0x16c),button=allocator.allocate(0xc8),plain=allocator.allocate(0xa4),stone=allocator.allocate(0x170),background=allocator.allocate(0xb8);
 assert.ok(root.node(rootToken) instanceof HudNsInfoNode);assert.ok(root.node(scroll) instanceof TestNode);assert.ok(root.node(player) instanceof HudPlayerInfoNode);assert.ok(root.node(battle) instanceof HudBattleInfoNode);assert.ok(root.node(button) instanceof HudPlayerButtonNode);
 for(const token of [rootToken,scroll,player,battle,button,plain,stone,background])root.factory().construct(token,0,1,1,1); // 실제 공통 생성으로 등록표와 serial을 올린다.
 root.attach(rootToken,1,2,root.createState().entries[0],0);root.handle(player,0x0200002c,3,4);assert.ok(events.some(row=>row[0]==='attach'&&row[1]==='root'));assert.ok(events.some(row=>row[0]==='handle'&&row[1]==='player'));
 assert.equal(root.createState().count,before+8);allocator.dispose();assert.equal(root.createState().count,before);allocator.dispose();
});

// 실제 프레임의 방송·idle은 특수 버튼만 공통 버튼 장치에 전달하고 기본 파생은 빈 처리를 한다.
test('NSInfo 특수 버튼은 실제 프레임 통지와 idle을 공통 버튼 장치에 위임한다',(t)=>{
 const {root,parts,events}=scene(t),calls=[];
 parts.stones.buttons=()=>({broadcast:(...args)=>calls.push(['broadcast',...args]),idle:(...args)=>calls.push(['idle',...args])});
 const allocator=new ClientNsInfoAllocations(root,parts,{handle:()=>0,attach:()=>{},draw:()=>{}});
 const button=allocator.allocate(0xc8),player=allocator.allocate(0xbc);
 for(const token of [button,player]){root.factory().construct(token,0,1,1,1);root.node(token).flags|=0x100;root.lifetime().setIdle(token,true);} // 실제 등록표의 통지·idle 관문을 연다.
 try{root.broadcast(7,8,9);root.idle();assert.deepEqual(calls,[['broadcast',button,7,8,9],['idle',button]]);assert.deepEqual(events,[]);}
 finally{allocator.dispose();}
});

// 부분 생성 중 예외는 다음 루트 문맥을 막지 않고 이미 예약한 물리를 반납한다.
test('부분 생성 예외와 미등록 노드도 반납한다',(t)=>{
 const {root,allocator}=scene(t),before=root.createState().count;let first;
 assert.throws(()=>allocator.createRoot(()=>{first=allocator.allocate(0xd8);throw new Error('부분 실패');}),/부분 실패/u);
 const second=allocator.createRoot(()=>allocator.allocate(0xd8));assert.ok(root.node(first));assert.ok(root.node(second));assert.throws(()=>allocator.allocate(99),/크기/u);allocator.dispose();assert.equal(root.node(first),null);assert.equal(root.node(second),null);assert.equal(root.createState().count,before);
});

// 하위 공장이 실제 할당 실패 0을 반환하면 부모에 그대로 전달한다.
test('선택된 하위 공장의 할당 실패 0을 보존한다',(t)=>{
 const {root,events}=scene(t),handlers={handle:()=>0,attach:()=>{},draw:()=>{}},allocator=new ClientNsInfoAllocations(root,{scrolling:{allocate:()=>0}},handlers);
 assert.equal(allocator.allocate(0xd8),0);assert.deepEqual(events,[]);allocator.dispose();
});

// 출력 장치 결선 예외에서 이미 할당한 토큰을 실제 저장소에 남기지 않는다.
test('출력 결선 실패는 미등록 파생 할당을 반납한다',(t)=>{
 const {root,allocator}=scene(t),allocate=root.allocateDerived.bind(root),bind=root.bindDraw.bind(root);let last=0;
 root.allocateDerived=(...args)=>{last=allocate(...args);return last;};root.bindDraw=()=>{throw new Error('출력 결선 실패');};
 try{assert.throws(()=>allocator.createRoot(()=>allocator.allocate(0xd8)),/출력 결선 실패/u);assert.equal(root.node(last),null);}finally{root.allocateDerived=allocate;root.bindDraw=bind;allocator.dispose();}
});
// 보조 반납 오류는 첫 출력 오류를 덮지 않고 진단에 남는다.
test('출력 실패 뒤 반납 실패도 최초 오류를 유지한다',(t)=>{
 const {root,allocator}=scene(t),allocate=root.allocateDerived.bind(root),bind=root.bindDraw.bind(root),discard=root.discardUnregistered.bind(root),log=console.error;let last=0,reported=false;
 const first=new Error('첫 출력 오류');root.allocateDerived=(...args)=>{last=allocate(...args);return last;};root.bindDraw=()=>{throw first;};root.discardUnregistered=()=>{throw new Error('반납 오류');};console.error=()=>{reported=true;};
 try{assert.throws(()=>allocator.createRoot(()=>allocator.allocate(0xd8)),error=>error===first);assert.equal(reported,true);}finally{root.allocateDerived=allocate;root.bindDraw=bind;root.discardUnregistered=discard;console.error=log;if(root.node(last))discard(last);allocator.dispose();}
});
// 진단 출력 자체가 실패해도 선택된 첫 오류가 유지된다.
test('반납 오류 진단 실패는 첫 출력 오류를 보존한다',(t)=>{
 const {root,allocator}=scene(t),allocate=root.allocateDerived.bind(root),bind=root.bindDraw.bind(root),discard=root.discardUnregistered.bind(root),log=console.error;let last=0;
 const first=new Error('첫 오류');root.allocateDerived=(...args)=>{last=allocate(...args);return last;};root.bindDraw=()=>{throw first;};root.discardUnregistered=()=>{throw new Error('반납 오류');};console.error=()=>{throw new Error('진단 오류');};
 try{assert.throws(()=>allocator.createRoot(()=>allocator.allocate(0xd8)),error=>error===first);}finally{root.allocateDerived=allocate;root.bindDraw=bind;root.discardUnregistered=discard;console.error=log;if(root.node(last))discard(last);allocator.dispose();}
});

// 등록된 독립 노드를 모두 삭제 예약한 다음에야 실제 정리 큐를 소비한다.
test('NSInfo는 전체 소유 노드를 먼저 예약하고 한 번에 정리한다',(t)=>{
 const {root,allocator}=scene(t),first=allocator.createRoot(()=>allocator.allocate(0xd8)),second=allocator.allocate(0xbc),life=root.lifetime(),kill=life.kill.bind(life),cleanup=life.cleanup.bind(life),order=[];
 for(const token of [second,first])root.factory().construct(token,0,1,1,1); // 할당 순서와 다른 실제 등록 순서다.
 life.kill=token=>{order.push(['kill',token]);return kill(token);};life.cleanup=()=>{order.push(['cleanup']);return cleanup();};
 try{allocator.dispose();assert.deepEqual(order,[['kill',second],['kill',first],['cleanup']]);assert.equal(root.node(first),null);assert.equal(root.node(second),null);}finally{life.kill=kill;life.cleanup=cleanup;}
});

// 이미 삭제 예약된 항목은 다시 예약하지 않고 나머지 뒤에 함께 정리한다.
test('이미 죽은 소유 노드를 중복 예약하지 않는다',(t)=>{
 const {root,allocator}=scene(t),first=allocator.createRoot(()=>allocator.allocate(0xd8)),second=allocator.allocate(0xbc),life=root.lifetime(),kill=life.kill.bind(life),cleanup=life.cleanup.bind(life),order=[];
 // 두 소유 토큰에 실제 Gump 노드를 만든다.
 for(const token of [first,second])root.factory().construct(token,0,1,1,1);life.kill(first);
 life.kill=token=>{order.push(['kill',token]);return kill(token);};life.cleanup=()=>{order.push(['cleanup']);return cleanup();};
 try{allocator.dispose();assert.deepEqual(order,[['kill',second],['cleanup']]);assert.equal(root.node(first),null);assert.equal(root.node(second),null);}finally{life.kill=kill;life.cleanup=cleanup;}
});
