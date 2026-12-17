// 메타 존 이름표를 같은 Client TextGump·등록표·GumpForm에 연결한다.
import {RawUberRootLookup} from '../../../webpj/www/ui/raw-uber-root-lookup.js';
import {displayTextCodec} from '../../../webpj/www/assets/display-text.js';
// 현재 메뉴가 소유한 공통 글자 장치와 자신이 만든 토큰만 빌린다.
export class ClientMetaSceneGumps {
 #root;#parts;#fonts;#lookup;#owned=new Set();#disposed=false; // 같은 Client의 실제 등록표·글꼴·메타 소유 노드다.
 // 생성만으로 글자 노드를 할당하지 않는다.
 constructor(root,ui,fonts){if(!root||typeof ui?.borrowNsInfoParts!=='function'||typeof fonts?.encode!=='function')throw new TypeError('메타 존의 실제 TextGump 장치 누락');this.#root=root;this.#parts=ui.borrowNsInfoParts();this.#fonts=fonts;this.#lookup=new RawUberRootLookup(root);}
 // 반납 이후 이전 메뉴와 글자 장치를 다시 빌리지 않는다.
 #live(){if(this.#disposed)throw new Error('반납한 메타 존 글자 장치');}
 // 원문의 한 줄 TextGump 생성과 같은 소유권을 보관한다.
 createText(){this.#live();const token=this.#parts.text.allocate();if(!token)return 0;this.#owned.add(token);return this.#parts.text.construct(token,0,0,0,0);}
 // 같은 공통 등록표에서 현재 살아 있는 serial을 찾는다.
 findSerial(serial){this.#live();return this.#lookup.reference(serial);}
 // 같은 한 줄 노드의 기존 조각만 정리한다.
 clearText(token){this.#live();return this.#parts.text.clear(token);}
 // 원문 표시 바이트를 현재 글꼴 인코딩으로 옮기고 명시 문맥을 넘긴다.
 appendText(token,text,context,length){this.#live();if(typeof text!=='string'||[...text].some(char=>char.charCodeAt(0)>255))throw new TypeError('메타 존 실제 바이트 문자열 필요');const bytes=Uint8Array.from(text,char=>char.charCodeAt(0)),decoded=displayTextCodec.decode(bytes),encoded=this.#fonts.encode(decoded),terminated=new encoded.constructor(encoded.length+1);terminated.set(encoded);return this.#parts.text.appendText(token,terminated,Uint32Array.from(context),length);}
 // 같은 글자 조각의 실제 치수를 반영한다.
 fitText(token,width,height){this.#live();return this.#parts.text.fit(token,width,height);}
 // 기존 객체 Form에 붙인 뒤 현재 실제 Gump에 월드 비트를 쓴다.
 reference(token,object){this.#live();this.#parts.menu.reference(token,object);const node=this.#root.node(token);if(!node)throw new Error('메타 존 객체 부착 뒤 실제 Gump 부재');node.flags=(node.flags|0x2000)>>>0;}
 // 실제 공통 등록 순서로 자신이 소유한 글자만 반납한다.
 dispose(){if(this.#disposed)return;const root=this.#root,life=root.lifetime(),entries=root.createState().entries;/* 현재 등록표에서 소유 노드만 삭제 예약한다. */for(let id=1;id<entries.length;id++){const token=entries[id],node=this.#owned.has(token)?root.node(token):null;if(node&&!(node.flags&0x10000))life.kill(token);}life.cleanup();/* 미등록 부분 할당을 같은 소유 표에서 반납한다. */for(const token of this.#owned){const node=root.node(token);if(!node)continue;if(entries[node.id]===token)throw new Error('메타 존 정리 뒤 등록 객체가 남음');root.discardUnregistered(token);}this.#owned.clear();this.#disposed=true;}
}
