// NSInfo 루트 입력의 정렬 참가자 메뉴·중심 이동·추방 요청을 현재 CS 장치에 전달한다.

// 선택된 효과만 요구하고 콜백을 같은 장치 객체에서 호출한다.
function call(hooks,name,...args){if(typeof hooks?.[name]!=='function')throw new Error('NSInfo 루트 입력의 실제 장치 미연결');return hooks[name](...args);}

// 콜백의 실제 정수 반환을 C++ unsigned DWORD로 좁힌다.
function returnedDword(value){if(!Number.isInteger(value)||value< -0x80000000||value>0xffffffff)throw new TypeError('NSInfo 실제 DWORD 반환 필요');return value>>>0;}

// 실제 비정렬 CS/패킷의 DWORD를 경계 검사 뒤 낮은 바이트부터 읽는다.
function read(bytes,offset){if(!(bytes instanceof Uint8Array)||offset>bytes.length||4>bytes.length-offset)throw new RangeError('NSInfo 루트 입력의 실제 CS DWORD 부족');return new DataView(bytes.buffer,bytes.byteOffset,bytes.byteLength).getUint32(offset,true);}

// 참가자 활성 관문은 원문처럼 한 바이트만 읽는다.
function active(record){if(!(record instanceof Uint8Array)||record.length<=0x64)throw new RangeError('NSInfo 루트 입력의 실제 CS flag BYTE 부족');return Boolean(record[0x64]&1);}

// 실제 송신 버퍼의 DWORD를 낮은 바이트부터 쓴다.
function put(bytes,offset,value){if(!(bytes instanceof Uint8Array)||offset>bytes.length||4>bytes.length-offset)throw new RangeError('NSInfo 루트 입력의 실제 패킷 DWORD 부족');new DataView(bytes.buffer,bytes.byteOffset,bytes.byteLength).setUint32(offset,value>>>0,true);}

// 비교에만 26비트를 쓰고 기본 처리에는 수정하지 않은 원래 DWORD 세 개를 전달한다.
export function handleNativeNsInfo(event,first,second,hooks){
 for(const value of [event,first,second])if(!Number.isInteger(value)||value<0||value>0xffffffff)throw new RangeError('NSInfo 입력 DWORD 범위 오류'); // 각 원문 인자는 부호 없는 DWORD다.
 // 옵션/제외 행(23~1000)의 왼쪽 태그가 루트로 올라오면 원문은 40칸 정렬표 밖을 읽는다. cpppj의 at()처럼 멈추지 않고 참가자 처리를 건너뛴다(2026-12-18 E2779).
 const code=(event&0x03ffffff)>>>0,positive=(second|0)>0&&(second|0)<40;
 if(code===returnedDword(call(hooks,'command',0x542790))&&positive){
  const index=returnedDword(call(hooks,'roster',second)),record=call(hooks,'participant',index);
  if(active(record)){const point=call(hooks,'mouse');if(!point||![point.x,point.y].every(value=>Number.isInteger(value)&&value>=-0x80000000&&value<=0x7fffffff))throw new TypeError('NSInfo 실제 화면 좌표 필요');call(hooks,'menu',index,{x:point.x,y:point.y});return 1;}
 }
 if(code===returnedDword(call(hooks,'command',0x54278c))&&positive){
  const index=returnedDword(call(hooks,'roster',second)),record=call(hooks,'participant',index);
  if(active(record)){call(hooks,'center',read(record,0xb8));return 1;}
 }
 if(code===returnedDword(call(hooks,'command',0x5429dc))&&positive){
  const record=call(hooks,'participant',second);
  if(active(record)){call(hooks,'status',packet=>{put(packet,4,read(record,4));put(packet,8,8);call(hooks,'kickoffSound');});return 1;}
 }
 return returnedDword(call(hooks,'base',event,first,second));
}
