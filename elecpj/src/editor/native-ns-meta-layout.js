// NSInfo 일반 부착·메타 관문 뒤 실제 루트와 자식을 현재 CS에 배치한다.
import {cameraFtolLow} from '../../../webpj/www/render/camera-view.js';
// 선택된 실제 장치만 요구한다.
function call(h,name,...args){if(typeof h?.[name]!=='function')throw new Error('NSInfo 메타 배치의 실제 장치 미연결');return h[name](...args);}
// 같은 CS의 선택된 비정렬 BYTE/DWORD만 읽는다.
function read(bytes,at,width=4){if(!(bytes instanceof Uint8Array)||at>bytes.length||width>bytes.length-at)throw new RangeError('NSInfo 메타 배치의 실제 CS 범위');let value=0;for(let i=0;i<width;i+=1)value=(value|(bytes[at+i]<<(8*i)))>>>0;return value;} // 낮은 BYTE부터 차례로 합친다.
// 실제 공통 노드의 원문 폭과 배율 결과를 각각 float로 저장한다.
function width(h,token,value){const node=call(h,'node',token);node.baseWidth=Math.fround(value);node.width=Math.fround(value*node.scale);}
// 원래 계산값을 유지해 높이와 배율 결과를 각각 float로 저장한다.
function height(h,token,value){const node=call(h,'node',token);node.baseHeight=Math.fround(value);node.height=Math.fround(value*node.scale);}
// 같은 노드의 표시 비트만 변경한다.
function visible(h,token,value){const node=call(h,'node',token);node.flags=value?(node.flags|1)>>>0:(node.flags&0xfffffffe)>>>0;}
// 참가자가 바뀌거나 0이면 원문 예약 필드를 지운다.
function select(h,token,participant){const player=call(h,'player',token);if(player.player!==participant||!participant)player.reserved=0;player.player=participant;}
// 현재 도움말 문구와 단어를 원문 순서대로 교체한다.
function help(h,token,battle){call(h,'helpText',token,'');const title=call(h,'translate',battle?'Battle Status Window':'Player List Window');call(h,'helpText',token,title);call(h,'helpWord',token,'');call(h,'helpWord',token,battle?'battleStatusView':'playerListView');}
// 각 자식은 같은 가상 Push·Attach 장치를 사용한다.
export function layoutNativeMetaNsInfo(token,globals,h){
 const root=call(h,'root',token),own=call(h,'participant',globals.owner);let used=0;
 if(!read(own,0xa4)){
  call(h,'battle',root.battle).bytes[0]=0;call(h,'push',root.title);visible(h,root.title,true);call(h,'replace',root.title,'');const header=call(h,'header',false);call(h,'parse',root.title,header);width(h,root.title,root.baseWidth);call(h,'fitHeight',root.title);
  call(h,'push',root.upperDivider);visible(h,root.upperDivider,true);width(h,root.upperDivider,root.baseWidth);call(h,'push',root.roster);visible(h,root.roster,true);width(h,root.roster,root.baseWidth);
  height(h,root.roster,root.baseHeight-call(h,'node',root.title).baseHeight-call(h,'node',root.upperDivider).baseHeight);call(h,'refreshRoster',token);
  call(h,'attach',root.title,0,0,root.background,0);call(h,'attach',root.upperDivider,0,call(h,'node',root.title).baseHeight,root.background,0);call(h,'attach',root.roster,0,Math.fround(call(h,'node',root.title).baseHeight+call(h,'node',root.upperDivider).baseHeight),root.background,0);
  call(h,'push',root.lowerDivider);visible(h,root.lowerDivider,false);width(h,root.lowerDivider,root.baseWidth);call(h,'attach',root.lowerDivider,0,Math.fround(call(h,'node',root.background).baseHeight*0.5),root.background,0);
  call(h,'push',root.battle);visible(h,root.battle,false);const battle=call(h,'battle',root.battle);battle.battle=read(own,0xa4);battle.changed=0;width(h,root.battle,root.baseWidth);call(h,'attach',root.battle,0,Math.fround(call(h,'node',root.background).baseHeight*0.5+call(h,'node',root.lowerDivider).baseHeight),root.background,0);help(h,token,false);
 } else {
  visible(h,root.roster,false);call(h,'push',root.title);call(h,'replace',root.title,'');const header=call(h,'header',true);call(h,'parse',root.title,header);visible(h,root.title,true);width(h,root.title,root.baseWidth);call(h,'fitHeight',root.title);
  call(h,'push',root.upperDivider);visible(h,root.upperDivider,true);width(h,root.upperDivider,root.baseWidth);call(h,'attach',root.title,0,0,root.background,0);call(h,'attach',root.upperDivider,0,call(h,'node',root.title).baseHeight,root.background,0);
  const battle=call(h,'battleRecord',read(own,0xa4));let y=cameraFtolLow(call(h,'node',root.title).baseHeight+call(h,'node',root.upperDivider).baseHeight),master=false;
  for(let slot=0;slot<8;slot+=1){ // 첫 마스터만 별도 첫 행에 배치한다.
   const participant=read(battle,0x38+slot*4);if(!participant||!(read(call(h,'participant',participant),0x64,1)&4))continue;
   const panel=root.players[0];call(h,'push',panel);width(h,panel,root.baseWidth);select(h,panel,participant);visible(h,panel,true);call(h,'attach',panel,3,Math.fround(call(h,'node',root.title).baseHeight+call(h,'node',root.upperDivider).baseHeight+3),root.background,0);
   y=cameraFtolLow(call(h,'node',panel).y+call(h,'node',panel).baseHeight+2);used=1;master=true;break;
  }
  for(let slot=0;slot<8;slot+=1){ // 나머지는 실제 슬롯 순서로 배치한다.
   const participant=read(battle,0x38+slot*4);if(!participant||(read(call(h,'participant',participant),0x64,1)&4))continue;
   if(used>=root.players.length)throw new RangeError('NSInfo 실제 PlayerInfo 패널 범위');const panel=root.players[used++];call(h,'push',panel);width(h,panel,root.baseWidth);select(h,panel,participant);visible(h,panel,true);const point=Math.fround(y);call(h,'attach',panel,3,point,root.background,0);y=cameraFtolLow(point+call(h,'node',panel).baseHeight+2);
  }
  call(h,'push',root.lowerDivider);visible(h,root.lowerDivider,master);width(h,root.lowerDivider,root.baseWidth);call(h,'attach',root.lowerDivider,3,Math.fround(call(h,'node',root.background).baseHeight*0.5),root.background,0);
  call(h,'push',root.battle);visible(h,root.battle,master);const info=call(h,'battle',root.battle);info.battle=read(own,0xa4);info.changed=read(own,0x64)&4;width(h,root.battle,root.baseWidth);height(h,root.battle,call(h,'node',root.background).baseHeight*0.5-call(h,'node',root.lowerDivider).baseHeight);call(h,'attach',root.battle,3,Math.fround(call(h,'node',root.background).baseHeight*0.5+call(h,'node',root.lowerDivider).baseHeight),root.background,0);help(h,token,true);
 }
 for(let index=used;index<8;index+=1){ // 남은 패널도 숨긴 뒤 실제 가상 Attach를 호출한다.
  const panel=root.players[index];call(h,'push',panel);width(h,panel,root.baseWidth);const player=call(h,'player',panel);player.reserved=0;player.player=0;visible(h,panel,false);call(h,'attach',panel,0,0,root.background,0);
 }
}
