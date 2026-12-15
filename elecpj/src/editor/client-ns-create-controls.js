// 실제 Client 글자·스크롤·돌·배경을 NSInfo 원문 생성기와 같은 Gump 표에 묶는다.
import {HudNsInfo} from '../../../webpj/www/ui/hud-ns-info.js';
import {HudNsInfoCreate} from '../../../webpj/www/ui/hud-ns-info-create.js';
import {displayTextCodec} from '../../../webpj/www/assets/display-text.js';
import {ClientNsInfoAllocations} from './client-ns-allocations.js';

// 공통 실제 장치와 현재 전역을 빌리고 입력·표시는 호출자의 실제 가상 장치에 위임한다.
export class ClientNsCreateControls {
 // 직접 소유 노드 할당기와 같은 원문 생성·부착기, 반납 여부다.
 #allocator;#create;#geometry;#disposed=false;
 // 생성은 Gump를 할당하지 않는다. root는 같은 Client, parts는 메뉴 대여물,
 // stones는 호출자 소유 돌 공장, globals.current는 장기 전역이며 devices는 실제 가상 장치다.
 constructor(root,parts,stones,globals,devices){
  if(!root||!parts?.scrolling||!parts.text||!parts.background||!stones||!globals||!devices||['read','type','translate','serverName','formatZone','assertion','handle','draw','metamapLayout'].some(name=>typeof devices[name]!=='function'))throw new TypeError('NSInfo 생성의 실제 장치 누락');
  // 모든 파생 생성·부착이 같은 Client의 현재 노드를 다시 읽는다.
  const node=token=>root.node(token);
  // 일반 NSInfo 기하와 메타 관문은 기존 원문 부착기를 사용한다.
  this.#geometry=new HudNsInfo({metamap:()=>devices.read(0x594fc8),playerKnown:()=>devices.read(0x595344)},{node,base:node,baseAttach:(...args)=>root.attachBase(...args),push:token=>root.tree().push(token),attach:(...args)=>root.attach(...args),metamapLayout:token=>devices.metamapLayout('root',token)});
  // 파생 입력·출력은 호출자에 전달하고 부착만 원문 종류별로 분배한다.
  const events={handle:(...args)=>devices.handle(...args),draw:(...args)=>devices.draw(...args),attach:(kind,...args)=>{
   if(kind==='root')return this.#geometry.attach(...args);if(kind==='player')return this.#create.attachPlayer(...args);if(kind==='battle')return this.#create.attachBattle(...args);throw new Error('NSInfo 실제 부착 종류 오류');
  }};
  this.#allocator=new ClientNsInfoAllocations(root,{scrolling:parts.scrolling,text:parts.text,stones},events);
  // DWORD 상자는 복사하지 않고 원문 필드를 읽고 쓴다.
  const field=(token,name)=>{const value=node(token);if(!value)throw new Error('NSInfo 실제 필드 노드 없음');return {
   // 현재 글자·버튼 플래그를 조회한다.
   get value(){return value[name];},
   // 같은 필드에 DWORD 값을 저장한다.
   set value(next){value[name]=next>>>0;}
  };};
  // 생성 완료 시에만 원문 장기 current 전역을 갱신한다.
  const current={
   // 호출자가 소유한 현재 NSInfo 토큰을 읽는다.
   get value(){return globals.current;},
   // 같은 전역에 새 토큰을 쓰며 반납 시에는 지우지 않는다.
   set value(value){globals.current=value>>>0;}
  };
  // 하위 공장의 인자 차이와 문자열 인코딩만 맞추고 생성 순서는 원문 생성기에 맡긴다.
  this.#create=new HudNsInfoCreate(current,{node,player:node,battle:node,button:node,base:node,textFlags:token=>field(token,'textFlags'),buttonFlags:token=>field(token,'buttonFlags'),
   read:address=>devices.read(address),allocate:bytes=>this.#allocator.allocate(bytes),baseConstruct:(...args)=>root.factory().construct(...args),
   background:(token,w,h,flags,one,type,frame)=>parts.background.construct(token,w,h,flags,type,frame,one),scroll:(...args)=>parts.scrolling.construct(...args),text:(...args)=>parts.text.construct(...args),
   buttonBase:(...args)=>stones.buttons().constructBase(...args),stone:(token,w,h,label,color)=>{
    // 할당기가 토큰 소유권을 기록한 뒤 출력 장치를 묶어 결선 실패도 dispose로 반납한다.
    root.bindDraw(token,(current,target,clip)=>devices.draw('stone',current,target,clip));
    return stones.construct(token,w,h,Uint8Array.from([...displayTextCodec.encode(label),0]),color,null);
   },
   scrollable:(...args)=>parts.scrolling.setScrollable(...args),slider:(...args)=>parts.scrolling.setSlider(...args),wrap:(...args)=>parts.scrolling.setWrap(...args),
   parseScroll:(...args)=>parts.scrolling.style(...args),parseText:(...args)=>parts.text.style(...args),fitText:(...args)=>parts.text.fit(...args),fitStone:token=>stones.backend().fitToText(token),
   attach:(...args)=>root.attach(...args),baseAttach:(...args)=>root.attachBase(...args),translate:token=>devices.translate(token),type:value=>devices.type(value),serverName:()=>devices.serverName(),formatZone:(...args)=>devices.formatZone(...args),assertion:line=>devices.assertion(line),metamapLayout:(kind,token)=>devices.metamapLayout(kind,token)});
 }
 // 실제 자식 전체를 원문 순서로 만들고 current에 같은 숨긴 루트를 쓴다.
 create(){if(this.#disposed)throw new Error('반납된 NSInfo 생성기');return this.#allocator.createRoot(()=>this.#create.createHidden());}
 // 부분 생성도 직접 소유 토큰을 정리한다. 빌린 글자 장치와 돌 장치의 수명은 호출자가 소유한다.
 dispose(){if(this.#disposed)return;this.#allocator.dispose();this.#disposed=true;}
}
