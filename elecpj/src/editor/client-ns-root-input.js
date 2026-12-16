// NSInfo 루트 입력이 같은 Client의 CS·정렬표·현재 전역을 빌리게 한다.
import {readClientNsInfo} from './client-ns-info-read.js';
import {createCameraHomeState} from '../../../webpj/www/core/camera-home.js';

// 현재 Client의 화면·World·네트워크와 HUD 기본 처리를 입력 시점에 빌린다.
// menu는 같은 공유 메뉴에 참가자 메뉴를 여는 실제 호출자다.
export function createClientNsRootDevices(app,hud,menu){
 if(!app||!hud||typeof hud.baseHandle!=='function'||typeof menu!=='function')throw new TypeError('NSInfo 루트의 실제 HUD 장치 필요');
 return {
  // 원문은 브라우저 포인터가 아니라 현재 Client 선택 전역의 화면 좌표를 읽는다.
  mouse:()=>({x:app._clientGameplay.selection.mouse.x|0,y:app._clientGameplay.selection.mouse.y|0}),
  // 참가자 메뉴는 현재 호출자에 전달한다.
  menu:(...args)=>menu(...args),
  // 메타는 World가 없어도 현재 Session과 공통 카메라 적용 장치를 사용한다.
  center:sid=>{const gameplay=app._clientGameplay,session=gameplay.requireSession(),screen=app._clientPaletteScreen,camera=gameplay.camera(),before=camera.rendererView().pixels,state=createCameraHomeState();state.width=screen.width;state.height=screen.height;
   session.centerCameraOn(sid,state,()=>app._campaignCameraDevice().commitCameraNow());const after=camera.rendererView().pixels;
   if(before.x!==after.x||before.y!==after.y){app._campaignWorld?.cameraApplied();app._displayDirty=true;}
  },
  // 연결 교체 후에도 실제 현재 네트워크 소유자를 조회한다.
  network:()=>app.platform.extensions.invoke('network.client',()=>{throw new Error('NSInfo의 현재 네트워크 Client 미연결');},app),
  // 원문 우선순위 등 여섯 음향 인자를 현재 음향 소유자에 그대로 전달한다.
  sound:(...args)=>{const player=app._clientSoundPlayer;if(!player||typeof player.playByName!=='function')throw new Error('NSInfo의 현재 음향 장치 미연결');return player.playByName(...args);},
  // 처리하지 않은 입력은 같은 HUD의 기본 처리에 전달한다.
  base:(...args)=>hud.baseHandle(...args),
 };
}

// 메뉴·카메라·기본 입력은 현재 HUD의 실제 장치를 지연 조회한다.
export function createClientNsRootInput(app,parts,devices,token){
 if(!app||!parts?.buttonState||!parts?.titleState||!devices)throw new TypeError('NSInfo 루트의 실제 Client 장치 필요');
 // 선택된 효과가 빠졌으면 성공으로 위장하지 않는다.
 const need=(name,...args)=>{if(typeof devices[name]!=='function')throw new Error('NSInfo 루트의 실제 장치 미연결: '+name);return devices[name](...args);};
 return {command:address=>readClientNsInfo(app,parts.buttonState,parts.titleState,address),roster:index=>{const order=app._clientNsInfo.rosterOrder;if(!order||index>=order.length)throw new RangeError('NSInfo 현재 정렬표 범위');return order[index];},participant:index=>app._clientChallenge.participant(index),mouse:()=>need('mouse'),menu:(...args)=>need('menu',...args),center:sid=>need('center',sid),status:writer=>need('network').sendMetaStatus(writer),kickoffSound:()=>need('sound','chalKickedoff.wav',0,0,0,1,0),base:(event,first,second)=>need('base',token,event,first,second)};
}

// 같은 생산 메뉴를 빌려 NSInfo 분배기에 루트와 배경의 현재 입력 장치를 제공한다.
// PlayerInfo·BattleInfo 장치는 호출자가 같은 분배기에 별도로 결합한다.
export function createClientNsHudRootDevices(app,ui,hud,menu){
 if(!ui||typeof ui.borrowNsInfoParts!=='function')throw new TypeError('NSInfo 루트의 공유 메뉴 필요');
 const parts=ui.borrowNsInfoParts(),devices=createClientNsRootDevices(app,hud,menu);
 return {
  // 루트 토큰별 기본 입력은 실제 사건에서 같은 현재 Client를 조회한다.
  root:token=>createClientNsRootInput(app,parts,devices,token),
  // 배경은 원문의 기본 도움말 입력을 그대로 사용한다.
  base:(...args)=>devices.base(...args),
 };
}
