// 현재 메타 섬과 일반 Sprite의 표시 영역·연결 Gump를 원문 순서로 갱신한다.

// 선택된 하위 장치만 실제 호출 지점에서 요구한다.
function need(h,name){if(typeof h?.[name]!=='function')throw new Error('메타 그림 갱신의 실제 장치 미연결: '+name);return h[name];}
// 실제 원문 물리에서 지정 폭만 낮은 바이트부터 읽는다.
function read(raw,at,width=4){if(!(raw instanceof Uint8Array)||at<0||at>raw.length||width>raw.length-at)throw new RangeError('메타 그림 갱신의 실제 필드 범위');let value=0;for(let i=0;i<width;i+=1)value|=raw[at+i]<<(8*i);return value>>>0;}
// signed 곱의 하위 DWORD와 0방향 정수 나눗셈을 보존한다.
function scaled(value,fixed,divisor){return Math.trunc(Math.imul(value,fixed)/divisor)|0;}
// 확대된 영역은 일반·전투는 중심을, 참가자는 오른쪽 아래를 기준으로 맞춘다.
function bounds(object,g,h,ordinary){
 const source=need(h,'bounds')(object),rect={...source};let fixed=((((read(object,0x1a)&0x3fff)<<16)>>>0)+read(object,8,2))>>>0;if(!fixed)fixed=0x10000;const type=ordinary?0:read(object,10,1),battle=!ordinary&&type===g.challenge.battleType,participant=!ordinary&&!battle&&type===g.challenge.participantType;
 if((fixed|0)>0x10000){const width=(rect.right-rect.left)|0,height=(rect.bottom-rect.top)|0;
  if(ordinary||battle){const x=Math.trunc(((rect.right+rect.left)|0)/2),y=Math.trunc(((rect.top+rect.bottom)|0)/2),halfWidth=scaled(width,fixed,0x20000),halfHeight=scaled(height,fixed,0x20000);rect.left=(x-halfWidth)|0;rect.top=(y-halfHeight)|0;rect.right=(x+halfWidth)|0;rect.bottom=(y+halfHeight)|0;}
  else if(participant){rect.left=(rect.right-scaled(width,fixed,0x10000))|0;rect.top=(rect.bottom-scaled(height,fixed,0x10000))|0;}
 }
 return rect;
}
// 연결 Form의 다음 SID를 효과 전에 저장하고 현재 TYPE으로 대상 Gump만 갱신한다.
function refreshGumps(object,g,h,allowDestroy){
 if(g.checking&&!g.metamap&&(read(object,11,1)&2)&&!g.boss&&!allowDestroy)need(h,'assertion')('inMetamapMode || !cont.isDead() || boss || yesIKnowThatIShouldntLookInsideMyselfDuringADestroy','\\Ns\\O\\Squidfinder.cpp',0x158);
 let current=read(object,6,2);const visited=new Set();
 while(current){ // 순환을 명시 거부하고 선저장한 다음 Form 순서로 진행한다.
  if(visited.has(current))throw new Error('메타 그림 갱신 Form 순환');visited.add(current);const raw=need(h,'raw')(current),next=read(raw,4,2),type=read(raw,10,1);
  if(type<70&&type!==g.excludedType&&!(type>9&&type<(g.processTypeEnd|0)))need(h,'redrawGump')(read(raw,0x12));current=next;
 }
}
// 메타 Sprite의 현재 영역과 Form 목록을 갱신한다.
export function refreshNativeMetaSprite(object,globals,hooks){const rect=bounds(object,globals,hooks,false);need(hooks,'dirty')(rect);refreshGumps(object,globals,hooks,false);}
// 일반 Sprite는 같은 중심 확대 뒤 실제 객체의 표시 BYTE를 초기화한다.
export function refreshNativeSprite(object,globals,hooks){if(!(object instanceof Uint8Array)||object.length!==50)throw new TypeError('Sprite 갱신의 실제 50BYTE 필요');const rect=bounds(object,globals,hooks,true);need(hooks,'dirty')(rect);object[0x23]=20;refreshGumps(object,globals,hooks,true);}
