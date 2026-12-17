// 전투 좌석 폭발의 현재 객체·SHP 포구와 지면·음향 순서를 보존한다.
const FRAME=[4,0,6,2,7,3,5,1]; // 원본 여덟 자리의 C 프레임 순서다.
// 선택된 실제 효과만 도달한 위치에서 요구한다.
function need(h,name){if(typeof h?.[name]!=='function')throw new Error('메타 슬롯 폭발의 실제 장치 미연결:'+name);return h[name];}
// 지정 비정렬 DWORD 또는 BYTE를 낮은 바이트부터 읽는다.
function read(bytes,at,width=4){if(!(bytes instanceof Uint8Array)||at<0||at>bytes.length||width>bytes.length-at)throw new RangeError('메타 슬롯 폭발의 실제 물리 부족');let value=0;for(let i=0;i<width;i++)value|=bytes[at+i]<<(8*i);return value>>>0;}
// 단정도 비트를 그대로 수로 해석한다.
function floating(bits){const data=new DataView(new ArrayBuffer(4));data.setUint32(0,bits,true);return data.getFloat32(0,true);}
// 진단 복귀 뒤 활성·좌석을 다시 검사하고 지면 뒤 같은 위치로 음향을 낸다.
export function explodeNativeMetaBattleSlot(challenge,battle,slot,snapshot,h){
 battle|=0;slot|=0;const b=challenge.battle(battle>>>0);if(!(read(b,0,1)&1)){need(h,'assertion')('c->isValid()','.\\Metadisplay.cpp',0x737);if(!(read(b,0,1)&1))return;}
 if(slot<0||slot>7)need(h,'assertion')('slot >= 0 && slot < MAX_PLAYER_PER_BATTLE','.\\Metadisplay.cpp',0x1a5);if(slot<0||slot>7)throw new RangeError('메타 슬롯 효과의 실제8자리 포구 표 범위');
 const raw=need(h,'raw')(read(b,0x20)),type=read(raw,10,1),frame=(need(h.shape,'firstFrame')(type)+FRAME[slot])|0,muzzle=need(h.shape,'muzzle')(type,frame),cell=snapshot.baseCellFloatBits;
 if(!cell||cell.length<2)throw new RangeError('메타 슬롯의 실제 카메라 칸 물리 부족');const x=Math.fround(floating(read(raw,0xe))+muzzle[0]/floating(cell[0])),y=Math.fround(floating(read(raw,0x12))+muzzle[1]/floating(cell[1]));need(h,'ground')(x,y);need(h,'sound')(x,y);
}
