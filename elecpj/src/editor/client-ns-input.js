// 실제 NSInfo 파생 종류에 같은 Client 노드와 선택된 입력 장치를 분배한다.
import {handleNativeNsInfo} from './native-ns-info-input.js';
import {handleNativePlayerInfo} from './native-player-info-input.js';
import {handleNativeBattleInfo} from './native-battle-info-input.js';

// 각 입력의 현재 전역과 부수 효과를 호출자가 같은 Client에서 제공한다.
export class ClientNsInput {
 // 공통 등록표, 공유 버튼 장치, 종류별 실제 장치 공장이다.
 #root; #buttons; #devices;
 // 생성은 사건이나 현재 CS를 미리 읽지 않는다.
 constructor(root, stones, devices) {
  if (!root || typeof root.node !== 'function' || !stones || typeof stones.buttons !== 'function' || !devices) throw new TypeError('NSInfo 입력의 실제 Client 장치 필요');
  this.#root=root; this.#buttons=stones.buttons(); this.#devices=devices;
 }
 // 선택된 분기에 도달했을 때만 해당 현재 장치 공장을 요구한다.
 #hooks(kind, token) { const factory=this.#devices[kind]; if (typeof factory !== 'function') throw new Error('NSInfo 입력의 실제 종류별 장치 미연결'); return factory(token); }
 // 할당기에서 넘긴 원문 종류와 토큰으로 같은 파생 입력을 호출한다.
 handle(kind, token, event, first, second) {
  // 입력 큐의 부호 있는 32비트 인자(상위 비트 표식 등)는 원문 DWORD 인자로 되돌려 전달한다(2026-12-18 E2777).
  if (Number.isInteger(first) && first < 0 && first >= -0x80000000) first >>>= 0;
  if (Number.isInteger(second) && second < 0 && second >= -0x80000000) second >>>= 0;
  if (kind==='button') return this.#buttons.handle(token,event,first,second);
  if (kind==='root') return handleNativeNsInfo(event,first,second,this.#hooks('root',token));
  if (kind==='player' || kind==='battle') {
   const node=this.#root.node(token); if (!node) throw new Error('NSInfo 입력의 현재 파생 노드 없음');
   if (kind==='player') return handleNativePlayerInfo(node,event,first,second,this.#hooks('player',token));
   // 정렬·설정·제외·복원 명령 뒤의 재부착은 현재 형제 순회를 머리로 되돌려 순환 검사에 걸린다(cpppj도 같음).
   // 이 명령을 처리하는 것은 이 패널뿐이므로 재부착했다면 여기서 전달을 끝낸다(2026-12-18 E2779).
   const hooks=this.#hooks('battle',token);let reattached=false;
   const result=handleNativeBattleInfo(token,node,event,first,second,{...hooks,attach:(...args)=>{reattached=true;return hooks.attach(...args);}});
   return result||(reattached?1:0);
  }
  if (kind==='background') { const base=this.#devices.base; if (typeof base !== 'function') throw new Error('NSInfo 입력의 실제 기본 장치 미연결'); return base(token,event,first,second); }
  throw new RangeError('NSInfo 입력의 실제 파생 종류 오류');
 }
}
