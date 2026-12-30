// CPP RawSavedStateWrite(004b54e0·004b6730)의 현재 전역 조회·976BYTE 순차 쓰기/부분 실패를 옮긴다. 실제 파일 수명은 hooks가 제공한다.
// globals의 restoreOwner/restoreSubscriber/loginEnd는 같은 Client의 {value} 참조이며 previousHandle은64BYTE 실제 물리다.
// 선택한 장치는 동기 호출만 허용하며 미선택 파일/이름/Player 조회를 앞당기지 않는다.
// 전투 주기 저장·로그인 재접속 저장·일반 LAN 전투가 같은 웹 공용 부모를 빌리며, 실제 battle/update/session 공유를 위해 elecpj/src/network/raw-saved-state-write.js가 이 모듈을 다시 내보낸다.
// (2026-12-06 WB04-E1780: elecpj에 이식, 2026-12-09 WB04-E1857: 웹 공용으로 이동, elecpj 사본은 재내보내기로 유지)
function call(effect,...args){if(typeof effect!=='function')throw new Error('저장상태 writer 실제 장치 미연결');const result=effect(...args);if(result&&typeof result.then==='function'){void Promise.resolve(result).catch(()=>{});throw new TypeError('저장상태 writer의 실제 장치는 동기 호출이어야 합니다.');}return result;}
// 현재 뷰의 지정 폭만 확인하고 byteOffset 바깥의 보호 영역을 사용하지 않는다.
function physical(bytes,at,width){if(!(bytes instanceof Uint8Array)||at<0||width<0||at>bytes.length||width>bytes.length-at)throw new RangeError('저장상태 writer 실제 물리 범위');return bytes.subarray(at,at+width);}
// 같은 Player 레코드에서 비정렬 little-endian DWORD를 읽는다.
function read(bytes,at){const view=physical(bytes,at,4);return new DataView(view.buffer,view.byteOffset,4).getUint32(0,true);}
// NUL 한BYTE까지 순서대로 복사하며 실패 전의 대상 BYTE를 되돌리지 않는다.
function copy(target,source){for(let at=0;;at++){const value=physical(source,at,1)[0];physical(target,at,1)[0]=value;if(!value)return;}} // 원문의 실제 물리 끝에서만 중단한다.
// 원문 _ftol의 signed64 정수부와 하위DWORD, 범위 밖 indefinite 하위0을 보존한다.
function truncate(value){return!Number.isFinite(value)||value>=2**63||value<-(2**63)?0:Number(BigInt(Math.trunc(value))&0xffffffffn);}

// 004b54e0의 실제 순서를 실행한다. open 실패 전에는 close하지 않고 닫는 장치의 예외도 중복 호출하지 않는다.
export function writeSavedState(globals,hooks){
    if(call(globals.missionPost)||!call(globals.playerKnown))return;
    call(hooks.diagnose);call(hooks.open,2,1);let active=true; // 실제 열기가 정상 복귀한 뒤에만 파일 반납 책임을 갖는다.
    const close=()=>{active=false;call(hooks.close);},write=(bytes)=>{call(hooks.write,bytes,-1);}; // 개별 쓰기의 반환값으로 성공/실패 분기를 합성하지 않는다.
    const dword=(value)=>{const bytes=new Uint8Array(4);new DataView(bytes.buffer).setUint32(0,value,true);write(bytes);}; // 각 현재 DWORD를 독립 지역4BYTE에 보관해 동기 기록한다.
    try{
        if(call(globals.checking))for(const byte of call(hooks.currentFort)){if(!byte)break;if(byte===46){call(hooks.assertion,"!(strchr(curFort,'.'))",0xf79);break;}} // 확인용 이름 조회와 실제 쓰기용 조회는 원문처럼 분리한다.
        dword(0xa004e);const name=new Uint8Array(256);copy(name,call(hooks.currentFort));write(name);
        const owner=call(globals.localOwner)>>>0;globals.restoreOwner.value=owner;dword(owner);globals.restoreSubscriber.value=call(globals.mySubscriber)>>>0;copy(globals.previousHandle,call(globals.handle));
        dword(truncate(call(hooks.wallSeconds)));dword(truncate(Math.fround(call(hooks.localSp))));let serverCount=0;
        // 플레이어 1~8 의 기록을 저장 형식으로 쓰면서 서버 플래그 수를 센다.
        for(let player=1;player<9;player++){
            const records=call(globals.players);if(!(records instanceof Uint8Array)||records.length!==1620)throw new RangeError('저장상태 writer 실제9 Player 누락');const row=physical(records,player*180,180);
            dword(player);dword(read(row,0x2c));write(physical(row,12,30));write(physical(row,0x30,30));dword(read(row,0x50));dword(read(row,0x58));write(physical(row,0x6c,10));if(row[0x50]&8)serverCount++;
        } // 현재 base는 매 Player마다 재조회하고 현재 레코드 뷰는 일곱 개별 쓰기 동안 유지한다.
        if(call(globals.checking)&&serverCount>1)call(hooks.assertion,'serverCount <= 1',0xfa3);
        for(let field=0;field<3;field++)dword(call(globals.tail?.[field])); // 현재 세 tail DWORD는 각 쓰기 직전에 독립 조회한다.
        dword(globals.loginEnd.value!==0?1:0);close();
    }catch(error){if(active)close();throw error;} // 실제 부분 파일/전역은 보존하고 같은 파일만 반납한다.
}

// 004b6730은 현재 battle에서만 벽시각을 조회하고 저장 정상 복귀 뒤 다시 읽어10초를 예약한다.
export function pollSavedStateWrite(battle,deadline,wallSeconds,save){
    if(!call(battle))return;const now=call(wallSeconds);if(deadline.value<=now){call(save);deadline.value=call(wallSeconds)+10;}
}

// Native 저장 시도 관찰의 예외는 실제 본문의 정상 반환/예외를 바꾸지 않는다. JS에는 CRT/Win32 TLS 오류 상태가 없다.
export function observeSavedStateWrite(hooks,body){
    const observe=(effect,...args)=>{if(!effect)return;try{const result=effect(...args);if(result&&typeof result.then==='function')void Promise.resolve(result).catch(()=>{});}catch{/* 관찰 실패는 원문 파일/전역 진행을 바꾸지 않는다. */}}; // 잘못된 비동기 관찰의 거절도 Native 오류로 전파하거나 유실하지 않는다.
    observe(hooks.observationBegin);
    try { call(body); }
    catch (error) {
        if (cancelled(error)) { observe(hooks.observationEnd,false);return; } // guard 취소는 이전 Native 파일과 열기 뒤 복원 전역을 보존하며 성공으로 관측하지 않는다.
        observe(hooks.observationEnd,false);throw error;
    }
    observe(hooks.observationEnd,true);
}

// 이 파일의 CRT 열기 직전 guard만 만들 수 있는 취소다. 일반 Native 예외와 혼동하지 않는다. (CPP SavedStateGuardCancelled)
export class SavedStateGuardCancelled extends Error {
    // 취소 사유 메시지와 guard 취소 표시를 가진 오류를 만든다.
    constructor(message='저장상태 쓰기 전 guard 취소'){super(message);this.name='SavedStateGuardCancelled';this.savedStateGuardCancelled=true;}
}
// guard 취소인지 판정한다. 같은 모듈 인스턴스가 아니면 표시로 판정한다.
function cancelled(error){return error instanceof SavedStateGuardCancelled||(error!==null&&typeof error==='object'&&error.savedStateGuardCancelled===true);}
