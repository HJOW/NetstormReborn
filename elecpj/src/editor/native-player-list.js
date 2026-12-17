// 비미션을 포함하는 원문 Players 목록과 현재 GUI 효과 순서를 실행한다.
// 사용: nativePlayerList(hooks, fancy)로 현재 메뉴 토큰을 반환한다.
// 선택된 장치만 조회하고 누락을 빈 메뉴로 숨기지 않는다.
function need(h,name){if(typeof h?.[name]!=='function')throw new Error('Players의 실제 장치 미연결:'+name);return h[name];}
// 문자열 장치의 현재 첫 NUL까지만 사용한다.
function text(value){const result=String(value),end=result.indexOf('\0');return end<0?result:result.slice(0,end);}
// 원본 FTOL signed64 범위에서 하위 DWORD만 취한다.
function ftol(value){if(!Number.isFinite(value)||value<-(2**63)||value>=2**63)return 0;return Number(BigInt.asIntN(32,BigInt(Math.trunc(value))));}
// Player 1~8을 다시 조회하면서 rank·레벨·서버·관전자와 메뉴를 작성한다.
export function nativePlayerList(h,fancy=false){
 const global=address=>need(h,'global')(address)>>>0,translate=value=>text(need(h,'translate')(value));
 // 효과 뒤에도 현재 물리 Player를 다시 읽는다.
 const player=owner=>{const p=need(h,'player')(owner);if(!(p instanceof Uint8Array)||p.length<180)throw new RangeError('Players의 현재 Player 180BYTE 부족');return p;};
 // 원문 PlayerWord는 같은 조회 한 번으로 정렬되지 않은 DWORD를 읽는다.
 const word=(owner,offset)=>{const p=player(owner);return new DataView(p.buffer,p.byteOffset+offset,4).getUint32(0,true);};
 // 메타 상태에서는 원문 번호 조회를 거부하고 현재 owner 하위 BYTE를 쓴다.
 const number=owner=>{if(global(0x594fc8))throw new Error('Players 번호의 메타 진단');return owner&255;};
 if(global(0x594fc8))return 0;if(fancy){need(h,'fancy')();need(h,'title')(translate('Player List\n'));}else need(h,'vertical')();
 // 원문과 같이 Player1부터8까지 방문한다.
 for(let owner=1;owner<=8;owner++){
  if(!word(owner,0x2c))continue;need(h,'refreshPriest')(owner);const checked=word(owner,0x50)&0x21;let label='';
  if(!global(0x594fa4))label=text(need(h,'rankPicture')(need(h,'rank')((number(owner)-1)>>>0)));
  const row=player(owner);let length=0;/* 이름 필드의 첫 NUL까지 읽는다. */while(length<32&&row[0xc+length])length++;if(length===32)throw new RangeError('Players 이름 NUL 누락');const bytes=row.subarray(0xc,0xc+length);label+=typeof h.decodeName==='function'?h.decodeName(bytes):String.fromCharCode(...bytes);
  if(!global(0x594fa4)){const pattern=translate(', Level %d');label+=text(need(h,'format')(pattern,need(h,'level')(owner)&255));if(!global(0x594fa4)){if(word(owner,0x50)&8)label+=translate(' - SERVER');if(!global(0x594fa4)&&global(0x52f81e+number(owner)))label+=translate(' OBSERVER');}}
  const enabled=global(0x52f81e+number(owner))===0,child=need(h,'playerMenu')(word(owner,0x2c));need(h,'submenu')(label,child,Number(enabled),checked);
 }
 const menu=need(h,'current')();if(!fancy)return need(h,'take')();const parent=global(0x563e38),height=global(0x531864)|0,node=need(h,'node')(menu);if(!node)throw new Error('Players 현재 높이 노드 소멸');const y=ftol(Math.trunc(height/2)-node.baseHeight*0.5),width=global(0x531860)|0,current=need(h,'node')(menu);if(!current)throw new Error('Players 현재 폭 노드 소멸');const x=ftol(Math.trunc(width/2)-current.baseWidth*0.5);need(h,'attachCurrent')(x,y,parent);return menu;
}
