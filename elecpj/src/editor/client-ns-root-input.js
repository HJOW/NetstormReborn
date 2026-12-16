// NSInfo 루트 입력이 같은 Client의 CS·정렬표·현재 전역을 빌리게 한다.
import {readClientNsInfo} from './client-ns-info-read.js';

// 메뉴·카메라·기본 입력은 현재 HUD의 실제 장치를 지연 조회한다.
export function createClientNsRootInput(app,parts,devices,token){
 if(!app||!parts?.buttonState||!parts?.titleState||!devices)throw new TypeError('NSInfo 루트의 실제 Client 장치 필요');
 // 선택된 효과가 빠졌으면 성공으로 위장하지 않는다.
 const need=(name,...args)=>{if(typeof devices[name]!=='function')throw new Error('NSInfo 루트의 실제 장치 미연결: '+name);return devices[name](...args);};
 return {command:address=>readClientNsInfo(app,parts.buttonState,parts.titleState,address),roster:index=>{const order=app._clientNsInfo.rosterOrder;if(!order||index>=order.length)throw new RangeError('NSInfo 현재 정렬표 범위');return order[index];},participant:index=>app._clientChallenge.participant(index),mouse:()=>need('mouse'),menu:(...args)=>need('menu',...args),center:sid=>need('center',sid),status:writer=>need('network').sendMetaStatus(writer),kickoffSound:()=>need('sound','chalKickedoff.wav',0,0,0,1,0),base:(event,first,second)=>need('base',token,event,first,second)};
}
