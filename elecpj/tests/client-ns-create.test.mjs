// 실제 NSInfo 생성기와 Client Gump 등록표를 결합하되 하위 글자/버튼 효과는 합성한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {netstormEditorClientScene} from './netstorm-editor-client-support.mjs';
import {ClientNsInfoAllocations} from '../src/editor/client-ns-allocations.js';
import {HudNsInfoCreate} from '../../webpj/www/ui/hud-ns-info-create.js';
import {GumpCreateNode} from '../../webpj/www/ui/gump-create.js';

// 합성 하위 공장도 같은 실제 등록표와 기본 Gump 수명을 쓴다.
class Leaf extends GumpCreateNode { textFlags=0; }
// 실제 Client 등록표와 시험용 하위 장치를 조립한다.
function scene(t){
 const {app}=netstormEditorClientScene(t),root=app._clientGump,current={value:0},calls=[];
 const generic=()=>root.allocateDerived(new Leaf(),()=>0,(token,flags)=>root.lifetime().deleteScalar(token,flags));
 const parts={scrolling:{allocate:generic},text:{allocate:generic},stones:{allocate:generic}},events={handle:()=>0,attach:(_kind,token,x,y,parent,mode)=>root.attachBase(token,x,y,parent,mode),draw:()=>{}};
 const allocator=new ClientNsInfoAllocations(root,parts,events),node=token=>root.node(token),fields=(token,name)=>({get value(){return node(token)[name];},set value(value){node(token)[name]=value>>>0;}});
 const construct=(token,_kind,width,height,flags)=>root.factory().construct(token,0,width,height,flags);
 const hooks={node,player:node,battle:node,button:node,base:node,textFlags:token=>fields(token,'textFlags'),buttonFlags:token=>fields(token,'buttonFlags'),
  read:address=>({0x540421:6,0x540440:37,0x540457:60,0x5ca920:70,0x5ca924:0,0x5467b8:0,0x5411c8:70,0x5bec3c:49,0x540bac:0x50c894,0x594fc8:0,0x595344:0}[address]??0),
  allocate:bytes=>allocator.allocate(bytes),baseConstruct:construct,background:(token,w,h,flags)=>construct(token,0,w,h,flags),scroll:(token,w,h)=>construct(token,0,w,h,1),text:(token,w,h)=>construct(token,0,w,h,1),
  buttonBase:(token,w,h,flags)=>{construct(token,0,w,h,1);node(token).buttonFlags=flags;},stone:(token,w,h)=>construct(token,0,w,h,1),
  scrollable:()=>{},slider:()=>{},wrap:()=>{},parseScroll:()=>{},parseText:()=>{},fitText:()=>{},fitStone:()=>{},
  attach:(...args)=>root.attach(...args),baseAttach:(...args)=>root.attachBase(...args),translate:token=>String(token),type:value=>value,serverName:()=>'',formatZone:()=>'',assertion:line=>calls.push(line)};
 return{root,current,allocator,create:new HudNsInfoCreate(current,hooks),calls};
}

// 원문 생성기는 직접 소유 50개를 같은 실제 등록표에 순서대로 생성한다.
test('NSInfo 생성기는 직접 50개를 같은 Gump 표에 붙이고 정리한다',(t)=>{
 const {root,current,allocator,create,calls}=scene(t),before=root.createState().count,token=allocator.createRoot(()=>create.createHidden());
 assert.equal(current.value,token);assert.equal(root.createState().count-before,50);assert.equal(root.node(token).players.length,8);assert.deepEqual(calls,[]);allocator.dispose();assert.equal(root.createState().count,before);
});
