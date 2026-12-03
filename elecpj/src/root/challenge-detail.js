// CCh의 비정렬 필드·겹침 복사·첫NUL·ff allocator 경계다. 근거: cpppj/src/root/ChallengeDetail.h.

// 선택된 실제 상위 장치만 요구하며 미선택 경로의 누락은 먼저 검사하지 않는다.
export function needRootChallenge(device) { if(typeof device!=='function')throw new Error('R CCh의 선택된 실제 상위 장치 미연결');return device; }
// 현재 view 안의 실제 물리 범위를 검사한다. 잘못된 offset/폭을 JS 자동 절삭으로 받아들이지 않는다.
function range(bytes,at,width) { if(!(bytes instanceof Uint8Array)||!Number.isInteger(at)||!Number.isInteger(width)||at<0||width<0||at>bytes.length||width>bytes.length-at)throw new RangeError('R CCh 실제 BYTE 물리 범위'); }
// BYTE/WORD/DWORD를 little endian으로 읽는다. caller의 signed 해석은 별도로 수행한다.
export function readRootField(bytes,at,width=4) {
    range(bytes,at,width);if(width>4)throw new RangeError('R CCh DWORD 초과 필드');let result=0;
    // 선택한 실제 폭만 낮은 BYTE부터 합친다.
    for(let byte=0;byte<width;byte++)result|=bytes[at+byte]<<(byte*8);
    return result>>>0;
}
// 지정한 하위 BYTE만 쓰고 주변 scratch/기존 레코드 바이트는 보존한다.
export function putRootField(bytes,at,value,width=4) {
    range(bytes,at,width);if(width>4)throw new RangeError('R CCh DWORD 초과 필드');
    // 원문 x86 폭의 하위 바이트만 순서대로 쓴다.
    for(let byte=0;byte<width;byte++)bytes[at+byte]=value>>>(byte*8);
}
// 실제 물리 안의 첫NUL까지 raw BYTE를 소유 복사한다. UTF-8로 강제 변환하지 않는다.
export function rootTextBytes(bytes,at=0) { range(bytes,at,1);const end=bytes.indexOf(0,at);if(end<0)throw new RangeError('R CCh 문자열의 실제 NUL 없음');return bytes.slice(at,end); }
// 실제 겹침 복사도 memmove처럼 수행하며 원본/목적지의 view offset을 보존한다.
export function copyRootBytes(to,at,from) { if(!(from instanceof Uint8Array))throw new TypeError('R CCh 실제 복사 입력 필요');range(to,at,from.length);to.set(from,at); }
// string은 UTF-8로, wire 입력은 raw BYTE로 첫NUL까지만 복사한 뒤 종단을 쓴다.
export function putRootText(bytes,at,text) { const input=typeof text==='string'?new TextEncoder().encode(text):text;if(!(input instanceof Uint8Array))throw new TypeError('R CCh 실제 문자열 입력 필요');const end=input.indexOf(0),selected=input.subarray(0,end<0?input.length:end);copyRootBytes(bytes,at,selected);putRootField(bytes,at+selected.length,0,1); }
// CCh444ba0은 version1 전체BYTE를 쓰므로 Transport의 BYTE0 보존 헤더와 구별한다.
export function writeRootChallengeHeader(bytes,type,length) { putRootField(bytes,0,1,1);putRootField(bytes,1,type,1);putRootField(bytes,2,length,2); }
// 실제 ff allocator/최소4BYTE 헤더와 논리 길이를 분리한다. 선언 WORD는 원문처럼 절삭한다.
export function rootChallengePacket(type,capacity,length=4) { if(!Number.isInteger(capacity)||capacity<4||capacity>0xffffffff)throw new RangeError('R CCh 실제 packet capacity');const bytes=new Uint8Array(capacity).fill(255);writeRootChallengeHeader(bytes,type,length);return bytes; }
// 미작성 CRT 입력은 host의 동기 allocator에서 실제로 받아 복사한다. 임의0/난수로 성공을 합성하지 않는다.
export function supplyRootAllocationInput(bytes,allocate) { range(bytes,0,bytes?.length);const input=needRootChallenge(allocate)(bytes.length);if(!(input instanceof Uint8Array)||input.length!==bytes.length)throw new RangeError('R CCh 실제 allocator 입력 폭');copyRootBytes(bytes,0,input); }
