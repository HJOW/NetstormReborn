// BattleInfo 입력을 같은 Client의 전투 CS·메뉴·메타 송신에 연결한다.
import {readClientNsInfo} from './client-ns-info-read.js';

// 메뉴 작성기는 같은 Client의 실제 정렬·옵션·제외 메뉴를 제공한다.
export function createClientBattleInfoInput(app,root,parts,menus){
 if(!app||!root||typeof root.node!=='function'||!parts?.buttonState||!parts.titleState||!menus||['sort','options','option','exclude','remove'].some(name=>typeof menus[name]!=='function'))throw new TypeError('BattleInfo의 실제 Client 장치 필요');
 // 현재 자식 serial은 같은 Gump 등록표에서 다시 읽는다.
 const node=token=>{const value=root.node(token);if(!value)throw new Error('BattleInfo의 현재 자식 노드 없음');return value;};
 // 자료 송신 시점의 실제 네트워크 소유자를 조회한다.
 const network=()=>app.platform.extensions.invoke('network.client',()=>{throw new Error('BattleInfo의 현재 네트워크 Client 미연결');},app);
 return {
  // 메타 관문·전투 기록·명령과 자식 serial은 현재 상태를 사용한다.
  metamap:()=>app._surfaceStorage.ownerMode.challenge,battle:index=>app._clientChallenge.battle(index),command:address=>readClientNsInfo(app,parts.buttonState,parts.titleState,address),serial:token=>node(token).serial,
  // 원문 효과음과 실제 자료 송신을 현재 소유자에 전달한다.
  guySound:()=>{const player=app._clientSoundPlayer;if(!player||typeof player.playByName!=='function')throw new Error('BattleInfo의 현재 음향 장치 미연결');return player.playByName('guy.wav',0,0,0,0,0);},
  data:(...args)=>network().sendMetaData(...args),
  // 변경 뒤 같은 노드를 분리하고 기존 가상 부착에 전달한다.
  push:token=>root.tree().push(token),attach:(...args)=>root.attach(...args),
  // 각 선택 메뉴는 같은 현재 메뉴 작성기에서 연다.
  sortMenu:node=>menus.sort(node),optionsMenu:(node,options)=>menus.options(node,options),optionMenu:(_node,options,index)=>menus.option(options,index),excludeMenu:()=>menus.exclude(),removeMenu:type=>menus.remove(type),
 };
}
