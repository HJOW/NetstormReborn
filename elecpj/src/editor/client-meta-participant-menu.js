// 메타 참가자 메뉴 부모를 같은 Client의 공유 메뉴 작성기에 연결한다.
import {openNativeMetaParticipantMenu} from './native-meta-player-menu.js';

// 현재 참가자·명령·다른 Player 메뉴는 호출 시마다 제공 장치에서 조회한다.
export class ClientMetaParticipantMenu {
 // 공유 메뉴와 현재 Client 장치는 소유하지 않는다.
 #menu;#devices;
 // 다른 참가자의 Player 메뉴 생성은 호출자가 같은 메뉴 수명에서 제공한다.
 constructor(parts,devices){
  if(!parts?.menu||typeof parts.menu.attachObjectToken!=='function'||!devices||['participant','subscriber','translate','command','playerMenu'].some(name=>typeof devices[name]!=='function'))throw new TypeError('메타 참가자 메뉴의 실제 Client 장치 필요');
  this.#menu=parts.menu;this.#devices=devices;
 }
 // 현재 CS 참가자에 원문 자기·타인 분기를 적용한다.
 open(index,point){
  if(!point||!Number.isInteger(point.x)||!Number.isInteger(point.y))throw new TypeError('메타 참가자 메뉴의 실제 좌표 필요');
  const menu=this.#menu,devices=this.#devices;
  return openNativeMetaParticipantMenu(devices.participant(index),point.x,point.y,{
   subscriber:()=>devices.subscriber(),translate:value=>devices.translate(value),command:address=>devices.command(address),
   beginFancy:()=>menu.beginFancy(),title:value=>menu.title(value),item:(text,command,parameter)=>menu.entry(text,command,parameter,true,true,false),
   attachCurrentObject:(object,x,y)=>menu.attachObject(object,x,y),playerMenu:subscriber=>devices.playerMenu(subscriber),
   root:()=>menu.root(),attachObject:(...args)=>menu.attachObjectToken(...args),
  });
 }
}
