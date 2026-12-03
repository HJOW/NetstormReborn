// R의 로컬 full participant/원격 mirror가 공유하는188BYTE 초기화다. 근거: cpppj/src/root/ParticipantState.cpp.

// 원문 실제 참가자 물리 크기다. Client Player의180BYTE와 혼용하지 않는다.
export const ROOT_PARTICIPANT_BYTES=188;
// PE004cd528에서 이름을 겹침 이동으로 제거하는 실제 ASCII13종이다.
const REMOVED_NAME_BYTES=new Set([46,63,61,40,41,91,93,126,34,96,59,58,32]);
// 선택된 little endian BYTE/DWORD만 쓰고 다른 미작성 필드는 유지한다.
function put(bytes,offset,value,width=4) {
    if(offset>bytes.length||width>bytes.length-offset)throw new RangeError('R 참가자 필드 쓰기 물리 범위');
    // 현재 값의 지정된 하위 바이트만 순서대로 쓴다.
    for(let index=0;index<width;index++)bytes[offset+index]=value>>>(index*8);
}
// 고정 폭 입력을 실제 선택된 복사 시점에서 요구한다.
function copy(bytes,offset,input,width) { if(!(input instanceof Uint8Array)||input.length!==width)throw new RangeError('R 참가자 고정 입력의 실제 BYTE 폭');bytes.set(input,offset); }
// string은 현대 CPP UTF-8로, 실제 wire 이름은 Uint8Array 그대로 취급한다. 첫 NUL 뒤를 읽지 않는다.
function nameBytes(name) {
    const bytes=typeof name==='string'?new TextEncoder().encode(name):name;if(!(bytes instanceof Uint8Array))throw new TypeError('R 참가자 실제 이름 BYTE 필요');const nul=bytes.indexOf(0);return bytes.subarray(0,nul<0?bytes.length:nul);
}

// 실제 초기188BYTE와 입력을 빌린다. clock은 원문의 현재 CRT clock_t를 공급하는 선택된 host 장치다.
export function initializeRootParticipant(player,id,subscriber,name,identity,core,position,flags,clock) {
    if(!(player instanceof Uint8Array)||player.length!==ROOT_PARTICIPANT_BYTES)throw new RangeError('R 참가자 생성자의 실제188BYTE 필요');put(player,0,id);put(player,4,subscriber);
    if(name===null||name===undefined)player[0x26]=0;
    else{
        const text=nameBytes(name);if(text.length+1>40)throw new RangeError('R 참가자 이름의 실제40BYTE 범위');player.set(text,0x26);player[0x26+text.length]=0;let at=0x26;
        // 실제 이름에서 제거할 때마다 현재 NUL까지 겹침 이동한다. 뒤의 미작성 영역을 통째로 지우지 않는다.
        while(player[at]){
            if(!REMOVED_NAME_BYTES.has(player[at])){at++;continue;}let end=at;
            // 현재 위치에서 첫 NUL까지만 찾아 겹침 복사에 종단을 포함한다.
            while(player[end])end++;
            player.copyWithin(at,at+1,end+1);
        }
        player[at]=0;
    }
    if(typeof clock!=='function')throw new Error('R 참가자의 실제 CRT 시계 미연결');put(player,0x6c,clock()>>>0);put(player,0x70,0);put(player,0x74,0,1);copy(player,0x4e,identity,6);copy(player,0x54,core,10);put(player,0x64,(((flags&0x1b00)|1)&~0x200)>>>0);copy(player,0x9c,position,8);put(player,0xa4,0);put(player,0xa8,0);
}
