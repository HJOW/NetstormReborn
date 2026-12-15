// 같은 Client Gump 등록표에서 NSInfo 부모·자식의 원문 크기별 실제 파생 노드를 예약한다.
import {HudNsInfoNode} from '../../../webpj/www/ui/hud-ns-info.js';
import {HudPlayerInfoNode,HudBattleInfoNode,HudPlayerButtonNode} from '../../../webpj/www/ui/hud-ns-info-create.js';
import {GumpBackgroundNode} from '../../../webpj/www/ui/gump-background-create.js';

// 실제 스크롤·글자·돌 버튼 공장과 파생 입력·부착·출력 장치를 빌린다.
export class ClientNsInfoAllocations {
 // 같은 등록표·공장·선택된 가상 장치와 아직 반납하지 않은 실제 토큰이다.
 #root;#parts;#events;#owned=new Set();#expectRoot=false;#disposed=false;
 // 생성은 토큰을 예약하지 않으며 실제 도달 장치만 사용한다.
 constructor(root,parts,events){
  if(!root||typeof root.allocateDerived!=='function'||!parts||!events||['handle','attach','draw'].some(name=>typeof events[name]!=='function'))throw new TypeError('NSInfo 실제 등록표·공장·가상 장치 필요');
  this.#root=root;this.#parts=parts;this.#events=events;
 }
 // 첫 0xd8만 NSInfo 루트이며 생성 중 예외에서도 다음 생성 문맥을 비운다.
 createRoot(create){
  if(this.#disposed||this.#expectRoot||typeof create!=='function')throw new Error('NSInfo 루트 생성 수명 오류');this.#expectRoot=true;
  try{const result=create();if(this.#expectRoot)throw new Error('NSInfo 실제 루트 할당 누락');return result;}finally{this.#expectRoot=false;}
 }
 // 같은 물리 노드에 실제 처리·부착·출력과 공통 소멸을 설치한다.
 #derived(kind,node,attach){
  const root=this.#root,events=this.#events;let token=0;
  token=root.allocateDerived(node,(event,first,second)=>events.handle(kind,token,event,first,second),
   (current,flags)=>{const value=root.lifetime().deleteScalar(current,flags);if(flags&1)this.#owned.delete(current);return value;},
   attach?(current,x,y,parent,mode)=>events.attach(kind,current,x,y,parent,mode):null,
   (current,event,first,second)=>{if(kind==='button')return this.#parts.stones.buttons().broadcast(current,event,first,second);},
   current=>{if(kind==='button')return this.#parts.stones.buttons().idle(current);});
  try{root.bindDraw(token,(current,target,clip)=>events.draw(kind,current,target,clip));return token;}
  catch(error){try{root.discardUnregistered(token);}catch(cleanup){try{console.error('NSInfo 미등록 할당 반납 실패:',cleanup);}catch{/* 진단 실패도 최초 오류를 유지한다. */}}throw error;} // 반납 실패가 최초 출력 오류를 덮지 않는다.
 }
 // 생성 순서의 원문 크기와 루트 문맥에 따라 한 실제 노드를 예약한다.
 allocate(bytes){
  if(this.#disposed)throw new Error('반납된 NSInfo 할당 장치');let token;
  if(bytes===0xd8&&this.#expectRoot){this.#expectRoot=false;token=this.#derived('root',new HudNsInfoNode(),true);}
  else if(bytes===0xd8)token=this.#parts.scrolling.allocate();
  else if(bytes===0xbc)token=this.#derived('player',new HudPlayerInfoNode(),true);
  else if(bytes===0x16c)token=this.#derived('battle',new HudBattleInfoNode(),true);
  else if(bytes===0xc8)token=this.#derived('button',new HudPlayerButtonNode(),false);
  else if(bytes===0xa4)token=this.#parts.text.allocate();
  else if(bytes===0x170)token=this.#parts.stones.allocate();
  else if(bytes===0xb8)token=this.#derived('background',new GumpBackgroundNode(),false);
  else throw new RangeError('NSInfo 실제 파생 할당 크기 오류');
  if(token===0)return 0; // 실제 할당 실패는 원문 부모가 해당 분기에서 처리한다.
  if(!Number.isInteger(token)||token<0||!this.#root.node(token))throw new Error('NSInfo 실제 파생 토큰 누락');this.#owned.add(token);return token;
 }
 // 부분 생성·이미 부모에서 반납된 노드를 구별해 자기 소유 토큰만 정리한다.
 dispose(){
  if(this.#disposed)return;const root=this.#root,life=root.lifetime(),entries=root.createState().entries;
  for(let index=1;index<entries.length;index+=1){ // 원문처럼 등록 순서대로 죽지 않은 소유 노드를 먼저 예약한다.
   const token=entries[index],node=this.#owned.has(token)?root.node(token):null;if(node&&!(node.flags&0x10000))life.kill(token);
  }
  life.cleanup(); // 모든 예약이 끝난 뒤 실제 자식 우선 소멸을 한 번에 진행한다.
  for(const token of [...this.#owned]){ // 미등록 부분 생성만 남으며 이미 자식으로 제거됐다면 건너뛴다.
   const node=root.node(token);if(!node){this.#owned.delete(token);continue;}
   if(entries[node.id]===token)throw new Error('NSInfo 정리 뒤 실제 등록 객체가 남음');root.discardUnregistered(token);this.#owned.delete(token);
  }
  this.#disposed=true;
 }
}
