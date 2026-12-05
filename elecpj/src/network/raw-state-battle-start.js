// RawStateBattleStart.cpp의1a/1b observer·현재/다음 상태 쓰기와 직접 Run 인계를 보존한다.
const CONNECTED_ASSERT='currState.state == S_META_CHAL_CONNECTED || currState.state == S_META_CHAL_CONNECTED_MONITOR',STATE_FILE='.\\State.cpp',OBSERVER_FILE='\\Ns\\O\\_p_packets.cpp'; // 원문 진단 식/파일 정체성을 그대로 전달한다.
// 실제 선택된 장치만 요구하며 앞서 끝난 원문 쓰기는 되돌리지 않는다.
function need(hook){if(typeof hook!=='function')throw new Error('전투 시작 수신의 실제 장치 미연결');return hook;}
// 선택한 BYTE/WORD/DWORD만 실제 span 범위에서 읽는다. NULL은 소비 위치에서 물리 부족이다.
function read(bytes,at,width){if(!(bytes instanceof Uint8Array)||at>bytes.length||width>bytes.length-at)throw new RangeError('전투 시작 수신의 실제 읽기 물리 부족');let value=0;for(let index=0;index<width;index++)value|=bytes[at+index]<<(8*index);return value>>>0;} // 낮은 지정 BYTE부터 현재 값을 조합한다.
// 인접 필드를 보존하고 해당 접근의 실제 범위만 검사한다.
function put(bytes,at,value,width){if(!(bytes instanceof Uint8Array)||at>bytes.length||width>bytes.length-at)throw new RangeError('전투 시작 수신의 실제 쓰기 물리 부족');for(let index=0;index<width;index++)bytes[at+index]=(value>>>(8*index))&255;} // 원문 낮은 BYTE 순서의 쓰기다.
// 같은 현재 State의 DWORD 뷰만 받으며 생성/초기화를 대신하지 않는다.
function wordView(words,index){if(!(words instanceof Uint32Array||words instanceof Int32Array)||index>=words.length)throw new RangeError('전투 시작의 실제 State DWORD 물리 부족');return words;}
// 진단/외부 효과 뒤 같은 DWORD를 현재 위치에서 다시 읽는다.
function word(words,index){return wordView(words,index)[index]>>>0;}
// 같은 DWORD 한 칸만 저장하며 unsigned 폭을 보존한다.
function store(words,index,value){wordView(words,index)[index]=value>>>0;}
// 원문 %08X.%X.c.dat이며 현재 subscriber를 별도의 cached/활성 값으로 바꾸지 않는다.
function recordName(battle,subscriber){return battle.toString(16).toUpperCase().padStart(8,'0')+'.'+(subscriber>>>0).toString(16).toUpperCase()+'.c.dat';}

// 방향0은 NULL/짧은 입력도 읽지 않는다. 진단 복귀 뒤 현재 BYTE14로 실제 WORD 길이를 쓴다.
export function observeBattleStartZone(packet,sending,hooks){if(!sending)return;if(read(packet,14,1)===255)need(hooks.assertion)('numClients != (unsigned char)-1',OBSERVER_FILE,0x48f);put(packet,2,read(packet,14,1)*71+15,2);}

// globals의 checking/카운터/port/subscriber/기록은 같은 현재 DWORD getter/setter다. State 뷰는 참조로 고정한다.
export function receiveBattleStartZone(packet,globals,hooks){
    const {phase,next}=globals.state;
    if(globals.checking&&word(phase,0)!==29&&word(phase,0)!==33)need(hooks.assertion)(CONNECTED_ASSERT,STATE_FILE,0xdef);
    store(next,21,0x636f6c7a);store(next,22,0x2a2c6c61);store(next,23,word(next,23)&0xffffff00);
    store(next,0,7);store(next,31,globals.gamePort);store(next,32,need(hooks.duplicate)(packet));globals.zonePending=(globals.zonePending+1)>>>0;
    if(globals.recordRequested){const name=recordName(read(packet,10,4),globals.subscriber);need(hooks.openRecord)(name);}
    need(hooks.disconnect)(10);need(hooks.disconnect)(11);
}

// server/예약은 모든 진단·패킷 접근보다 먼저 검사한다. 주소는 NUL도 한 BYTE씩 실제 현재 블록에 쓴다.
export function receiveBattleStartPeer(packet,globals,server,hooks){
    if(server||globals.zonePending)return;
    const {phase,current}=globals.state;
    if(globals.checking&&word(phase,0)!==29&&word(phase,0)!==33)need(hooks.assertion)(CONNECTED_ASSERT,STATE_FILE,0xe39);
    if(globals.recordRequested){const name=recordName(read(packet,4,4),globals.subscriber);need(hooks.openRecord)(name);}
    wordView(current,0);const bytes=new Uint8Array(current.buffer,current.byteOffset,current.byteLength);let offset=0,value;
    do{value=read(packet,8+offset,1);put(bytes,0x54+offset,value,1);offset++;}while(value); // 사전 문자열 검사/20BYTE 절삭 없이 실제 범위 실패 전까지 복사한다.
    store(current,31,globals.gamePort);store(current,0,7);need(hooks.run)();
}
