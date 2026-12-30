// 실제 Client의 공유 다중 줄 글자 공장으로 메타 참가자 이름표를 소유한다.
export class ClientMetaParticipantGumps {
 // 같은 공통 등록표와 공유 공장, 직접 만든 노드만 추적한다.
 #root;#parts;#owned=new Set();#disposed=false;
 // 생성 자체는 Gump를 할당하지 않는다.
 constructor(root,ui){if(!root||typeof ui?.borrowNsInfoParts!=='function')throw new TypeError('메타 참가자 Gump의 실제 Client 장치 필요');this.#root=root;this.#parts=ui.borrowNsInfoParts();}
 // 현재 수명이 끝나면 이전 글자 장치를 다시 빌리지 않는다.
 #live(){if(this.#disposed)throw new Error('반납한 메타 참가자 Gump 공장');}
 // 같은 원문 0xd8 다중 줄 생성자와 숨긴 Slider를 사용한다.
 createName(){this.#live();const token=this.#parts.scrolling.allocate();if(!token)return 0;this.#owned.add(token);return this.#parts.scrolling.construct(token,0,0,0,0);}
 // 같은 위젯의 선택·스크롤 설정을 변경한다.
 selectable(token,value){this.#live();this.#parts.scrolling.setSelectable(token,value);}
 // 스크롤 가능 플래그와 Slider를 원문 위젯에 전달한다.
 scrollable(token,value){this.#live();this.#parts.scrolling.setScrollable(token,value);}
 // 같은 Client 글자 버퍼를 바꾸고 원래 Gump에 보관한다.
 replaceText(token,text,metadata){this.#live();const bytes=Uint8Array.from([...text].map(char=>char.charCodeAt(0)).concat(0));this.#parts.scrolling.replaceText(token,bytes,metadata);}
 // 같은 Session의 GumpForm으로 실제 객체를 참조한다.
 reference(token,object){this.#live();this.#parts.menu.reference(token,object);}
 // 현재 공통 노드와 원문 가상 부착을 사용한다.
 node(token){this.#live();const node=this.#root.node(token);if(!node)throw new Error('메타 참가자 Gump의 실제 노드 없음');return node;}
 // 같은 공통 루트에 이름표를 부착한다.
 attach(token,x,y,parent,mode){this.#live();return this.#root.attach(token,x,y,parent,mode);}
 // 등록된 직접 소유 노드를 순서대로 Kill하고 미등록 부분 할당을 반납한다.
 dispose(){if(this.#disposed)return;const root=this.#root,life=root.lifetime(),entries=root.createState().entries;
  for(let id=1;id<entries.length;id+=1){const token=entries[id],node=this.#owned.has(token)?root.node(token):null;if(node&&!(node.flags&0x10000))life.kill(token);} // 원문은 등록 순서로 예약 후 함께 정리한다.
  // 예약 삭제를 수행한 뒤 남은 소유 이름표를 등록표에서 버린다.
  life.cleanup();for(const token of this.#owned){const node=root.node(token);if(!node)continue;if(entries[node.id]===token)throw new Error('메타 Gump 정리 뒤 등록 객체가 남음');root.discardUnregistered(token);}this.#owned.clear();this.#disposed=true;
 }
}
