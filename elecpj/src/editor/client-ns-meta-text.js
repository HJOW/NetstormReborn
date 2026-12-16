// NSInfo 메타 배치가 같은 Client 다중 줄 글자와 현재 문맥을 빌리게 한다.
import {displayTextCodec} from '../../../webpj/www/assets/display-text.js';

// 원문 BYTE 문자열은 표시 코덱으로 풀고 이미 유니코드인 현재 번역은 보존한다.
function display(text){if(typeof text!=='string')throw new TypeError('NSInfo 실제 표시 문자열 필요');if([...text].some(character=>character.charCodeAt(0)>255))return text;return displayTextCodec.decode(Uint8Array.from(text,character=>character.charCodeAt(0)));}
// 원문 음수 길이 추가에 필요한 마지막 NUL을 같은 글꼴 코드 폭으로 만든다.
function terminated(fonts,text){const source=fonts.encode(display(text)),result=new source.constructor(source.length+1);result.set(source);return result;}
// 같은 공유 글자·폰트·등록표를 복제하지 않고 배치 장치로 빌린다.
export class ClientNsMetaText {
 // 현재 Client Gump, 메뉴 소유 다중 줄 장치와 실행 중 글꼴이다.
 #root;#scrolling;#fonts;
 // 생성 시 Gump를 할당하지 않는다.
 constructor(root,parts,fonts){if(!root||typeof root.node!=='function'||!parts?.scrolling||!fonts||typeof fonts.encode!=='function')throw new TypeError('NSInfo 메타의 실제 글자 장치 필요');this.#root=root;this.#scrolling=parts.scrolling;this.#fonts=fonts;}
 // 파생 다중 줄 노드의 현재 플래그를 같은 객체에 읽고 쓴다.
 textFlags(token){const node=this.#root.node(token);if(!node)throw new Error('NSInfo 현재 글자 노드 없음');return {get value(){return node.textFlags;},set value(value){node.textFlags=value>>>0;}};}
 // 기존 완료 줄을 교체하고 현재 글자 코드의 NUL 경계를 지킨다.
 replace(token,text){this.#scrolling.replaceText(token,terminated(this.#fonts,text));}
 // 현재 번역이나 원문 스타일을 같은 파서에 전달한다.
 parse(token,text){this.#scrolling.style(token,display(text));}
 // 명시 색 문맥과 행 메타데이터를 같은 버퍼에 기록한다.
 append(token,text,context,metadata){this.#scrolling.appendText(token,terminated(this.#fonts,text),Uint32Array.from(context),metadata);}
 // 현재 기본 문맥 사본으로 같은 버퍼에 추가한다.
 appendDefault(token,text){this.#scrolling.appendTextDefault(token,terminated(this.#fonts,text));}
 // 같은 실제 제목의 줄바꿈 여부를 바꾼다.
 wrap(token,value){this.#scrolling.setWrap(token,value);}
 // 같은 실제 제목의 스크롤 가능 여부를 바꾼다.
 scrollable(token,value){this.#scrolling.setScrollable(token,value);}
 // 같은 실제 제목의 슬라이더 표시 여부를 바꾼다.
 slider(token,value){this.#scrolling.setSlider(token,value);}
 // 같은 버퍼의 맨 위 위치를 예약한다.
 requestTop(token){this.#scrolling.requestScroll(token,0);}
 // 같은 버퍼의 내용 크기에 맞춘다.
 fitContent(token){this.#scrolling.fit(token,0,0);}
 // 현재 폭을 유지하고 높이를 계산한다.
 fitHeight(token){this.#scrolling.fitHeight(token);}
}
