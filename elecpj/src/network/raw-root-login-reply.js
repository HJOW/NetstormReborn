// CPP RawRootLoginReply의 47BYTE 존·기존3BYTE 친구 위치와 엄격한10.71 compact 구별을 이식한다.
// 선택한 현재 폭만 검사한다. 미선택 분기에 packet/World/장치를 먼저 요구하지 않는다.
function read(bytes,at,width=4) { if(!(bytes instanceof Uint8Array)||!Number.isInteger(at)||at<0||at>bytes.length||width>bytes.length-at)throw new RangeError('Root0Fh의 실제 필드 물리 부족');let value=0;for(let byte=0;byte<width;byte++)value|=bytes[at+byte]<<(8*byte);return value>>>0; } // x86 낮은 BYTE부터 읽는다.
// 지정 폭만 덮고 앞선 부분 쓰기와 나머지 저장소를 유지한다.
function write(bytes,at,value,width=4) { if(!(bytes instanceof Uint8Array)||!Number.isInteger(at)||at<0||at>bytes.length||width>bytes.length-at)throw new RangeError('Root0Fh의 실제 기록 쓰기 부족');for(let byte=0;byte<width;byte++)bytes[at+byte]=value>>>(8*byte); } // 하위 BYTE/WORD/DWORD만 쓴다.
// 원문 char를 부호 확장한다.
function signed(bytes,at) { return read(bytes,at,1)<<24>>24; }
// 서버 문자열 개수/길이에만 network WORD 순서를 적용한다.
function networkWord(bytes,at) { return read(bytes,at,1)<<8|read(bytes,at+1,1); }
// 현재 도달한 실제 효과만 요구한다.
function need(hook) { if(typeof hook!=='function')throw new Error('Root0Fh의 실제 수신 장치 미연결');return hook; }
// 제공 R10.71의 version·양수 존·비음수 친구·정확한 선언 길이가 모두 맞을 때만3BYTE를 선택한다.
function compact1071(packet) { if(read(packet,4,2)!==10||read(packet,6,2)!==71||signed(packet,10)<=0||signed(packet,11)<0)return false;const length=read(packet,12)+20+read(packet,10,1)*3+read(packet,11,1)*5;return length===read(packet,2,2)&&length<=packet.length; }
// Client 지연 복제의 좁은 호환 경계에서 이미 완성된 실제10.71 응답을 구별한다. 원문 송신 observer는 별도로 유지한다.
export function isCompact1071RootLoginReply(packet) { return compact1071(packet); }
// 송신 방향은 진단 복귀 뒤 현재 필드를 재조회해47BYTE 길이의 하위WORD만 확정한다.
export function observeRootLoginReply(packet,sending,assertion) {
    if(!sending)return;if(read(packet,12)===0xffffffff)need(assertion)('rootServerLen != (int)-1',0x3ac);if(read(packet,10,1)===255)need(assertion)('numChals != (char)-1',0x3ad);if(read(packet,11,1)===255)need(assertion)('numFriendsInChal != (char)-1',0x3ae);write(packet,2,read(packet,12)+20+signed(packet,10)*47+signed(packet,11)*5,2);
}
// globals는 같은 state5블록·zones51×144BYTE·refresh의 실제 mutable box다. hooks는 선택 순서대로만 호출한다.
export function receiveRootLoginReply(packet,globals,hooks) {
    if(!need(hooks.version)(read(packet,4,2),read(packet,6,2))){globals.state.next[0]=12;globals.state.next[0x50/4]=0;return;}need(hooks.clearZones)();need(hooks.checksum)(read(packet,16));const count=networkWord(packet,20);let cursor=22;
    for(let index=0;index<count;index++){ // 전체 저장 길이까지 소비하되 복사는255BYTE까지만 한다.
        if((read(packet,12)|0)<=cursor-20)break;const length=networkWord(packet,cursor);cursor+=2;const copied=Math.min(length,255);let text='';for(let byte=0;byte<copied;byte++)text+=String.fromCharCode(read(packet,cursor+byte,1));need(hooks.server)(text.split('\0')[0]);cursor+=length; // 원문 지역256BYTE의 마지막NUL과 같은 첫NUL 의미다.
    }
    need(hooks.saveServers)();const compact=compact1071(packet),stride=compact?3:47;let records=1;
    for(let index=0;index<signed(packet,10);index++){ // 존 번호가 아닌 기록1부터 같은 순서로 쓴다.
        const source=20+read(packet,12)+index*stride,target=(index+1)*144;write(globals.zones,target,signed(packet,source));write(globals.zones,target+4,signed(packet,source+1));write(globals.zones,target+8,signed(packet,source+2));if(!compact){write(globals.zones,target+132,read(packet,source+43));for(let byte=0;;byte++){const value=read(packet,source+3+byte,1);write(globals.zones,target+92+byte,value,1);if(!value)break;}}records++; // 이름도 strcpy처럼 실제 순서로 부분 복사한다.
    }
    for(let index=0;index<signed(packet,11);index++){ //47BYTE 존이어도 원문 친구 위치는3BYTE 존 개수 기반이다.
        const source=20+read(packet,12)+signed(packet,10)*3+index*5;if(source<0)throw new RangeError('Root0Fh의 실제 패킷 앞 친구 위치');for(let zone=0;zone<records;zone++){const target=zone*144;if(read(globals.zones,target)!==(signed(packet,source)>>>0))continue;for(let slot=0;slot<16;slot++){if(read(globals.zones,target+12+slot*4))continue;write(globals.zones,target+12+slot*4,read(packet,source+1));break;}break;} // 빈0번 포함 첫 일치/첫 빈 친구만 선택한다.
    }
    if(globals.state.phase[0]===23){globals.state.next[0]=24;globals.state.next[0x34/4]=signed(packet,9)>>>0;}else globals.refresh.value=(globals.refresh.value+1)>>>0;
}
