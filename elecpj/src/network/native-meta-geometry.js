// 원문 26h의 가변 길이 관측과 현재 메타 배치 전역 갱신이다.
const HEIGHT_OFFSET=Math.fround(9.727272987365723); // 보호 PE의 실제 float32 높이 보정값이다.
// 선택된 비정렬 필드만 낮은 바이트부터 읽는다.
function read(bytes,at,width=4){if(!(bytes instanceof Uint8Array)||at>bytes.length||width>bytes.length-at)throw new RangeError('메타26h의 실제 필드 물리 부족');let value=0;for(let i=0;i<width;i++)value|=bytes[at+i]<<(8*i);return value>>>0;} // 원래 순서로 지정한 폭만 합친다.

// 송신 진단이 복귀하면 현재 패킷 길이를 다시 읽어 WORD에 쓴다.
export function observeNativeMetaGeometry(packet,sending,assertion){
 if(!sending)return;
 if(read(packet,4,2)===0xffff){if(typeof assertion!=='function')throw new Error('26h modLen 실제 진단 미연결');assertion('modLen != (unsigned short)-1',0x5eb);}
 if(read(packet,6,1)===0xff){if(typeof assertion!=='function')throw new Error('26h contactLen 실제 진단 미연결');assertion('contactLen != (unsigned char)-1',0x5ec);}
 const length=read(packet,6,1)+read(packet,4,2)+9;if(packet.length<4)throw new RangeError('26h 길이 WORD의 실제 물리 부족');packet[2]=length;packet[3]=length>>>8;
}

// 실제 Renderer 한계 뒤 모드와 선택된 contact의 원점·반경만 갱신한다.
export function receiveNativeMetaGeometry(packet,geometry,mode,limits){
 const width=read(packet,7,1),height=Math.fround(read(packet,8,1)+HEIGHT_OFFSET);if(typeof limits!=='function')throw new Error('26h의 실제 Renderer 한계 장치 미연결');limits(width,height);mode.value=0;
 const count=read(packet,6,1)>>>2;if(count<=2)return;
 let at=9+read(packet,4,2);const origin=new Uint32Array(geometry.origin.buffer,geometry.origin.byteOffset,2),radii=new Uint32Array(geometry.radii.buffer,geometry.radii.byteOffset,2);origin[0]=read(packet,at);origin[1]=read(packet,at+4);at+=8;
 for(let i=0;i<2&&i<count-2;i++,at+=4)radii[i]=read(packet,at); // 실제 도달한 반경만 쓰며 나머지 오래된 값을 보존한다.
 mode.value=1;
}
