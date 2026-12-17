// 메타 전투의 실제 좌석 위치를 현재 CS·카메라·SHP 포구에서 계산한다.

// 원문 단정도 대각선과 좌석별 방향·배율·SHP 프레임 순서다.
const DIAGONAL=(()=>{const data=new DataView(new ArrayBuffer(4));data.setUint32(0,0x3f3504f8,true);return data.getFloat32(0,true);})();
const OFFSET=[[0,1],[0,-1],[-1,0],[1,0],[-DIAGONAL,-DIAGONAL],[DIAGONAL,DIAGONAL],[-DIAGONAL,DIAGONAL],[DIAGONAL,-DIAGONAL]];
const SCALE=[[0.5,1],[0.5,0],[0,0.5],[1,0.5],[0,0],[1,1],[0,1],[1,0]];
const FRAME=[4,0,6,2,7,3,5,1];
// 선택한 하위 장치만 호출 지점에서 요구한다.
function need(h,name){if(typeof h?.[name]!=='function')throw new Error('메타 좌석의 실제 장치 미연결:'+name);return h[name];}
// 실제 기록의 지정 DWORD만 읽는다.
function read(bytes,at){if(!(bytes instanceof Uint8Array)||at<0||at>bytes.length||4>bytes.length-at)throw new RangeError('메타 좌석의 실제 DWORD 범위');return new DataView(bytes.buffer,bytes.byteOffset+at,4).getUint32(0,true);}
// 같은 DWORD 비트를 단정도로 해석한다.
function float(value){const data=new DataView(new ArrayBuffer(4));data.setUint32(0,value,true);return data.getFloat32(0,true);}
// 원문의 크기 보정과 포구 환산마다 단정도로 저장한 값을 사용한다.
export function nativeMetaSeatPosition(challenge,participant,battle,seat,camera,h){
 seat>>>=0;if(seat>=8)throw new RangeError('메타 좌석의 읽기 전용8쌍 물리 범위');const data=camera?.data;if(!(data instanceof DataView)||data.byteLength<52)throw new TypeError('메타 좌석의 실제 Renderer 물리 부족');
 const x=Math.fround(((read(participant,0xc4)|0)/data.getFloat32(36,true))*SCALE[seat][0]+OFFSET[seat][0]);
 const y=Math.fround(((read(participant,0xc8)|0)/data.getFloat32(40,true))*SCALE[seat][1]+OFFSET[seat][1]);
 const type=challenge.battleType,frame=(need(h,'firstFrame')(type)+FRAME[seat])|0,muzzle=need(h,'muzzle')(type,frame);
 const movedX=Math.fround(muzzle[0]/data.getFloat32(44,true)+x),movedY=Math.fround(muzzle[1]/data.getFloat32(48,true)+y),record=challenge.battle(battle);
 return[Math.fround(float(read(record,0x10))+movedX),Math.fround(float(read(record,0x14))+movedY)];
}
