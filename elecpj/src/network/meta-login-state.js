// CPP MetaConnectionRuntime::Run20~27의 실제 현재 상태와 접속 준비 순서를 공유한다.
import {LocalMissionParentResult} from '../../../webpj/www/core/raw-local-mission-state.js';

// hooks는 현재 Client의 장치이며 OS 대기 뒤 같은 명령인지 검사한 다음에만 다음 상태를 쓴다.
export async function runMetaLoginStateAsync(state,selected,hooks,assertCurrent) {
    if(selected<20||selected>27||state.current[0]!==selected)throw new Error('메타 로그인의 실제 현재20~27 계약');
    assertCurrent();
    switch(selected) {
    // 직접 서버 접속 실패는 주소·포트 확인 안내로 바꾼다(hooks.direct, 2026-12-24 EL-MPIP-1, cpppj CP1561).
    case 20:hooks.progress(hooks.direct?.()?'Multiplayer server connection failed. Check the address and port.':'Failed to connect.');state.next[0]=3;break;
    case 21: {
        hooks.progress('Contacting Root Server.');const endpoint=hooks.rootEndpoint(state.current[0x44/4]|0); // 원문80BYTE 지역 중 첫79BYTE를 현재 NSInfo가 채운다.
        await hooks.connect(endpoint,0,0);assertCurrent();state.next[0]=22;break;
    }
    case 22: {
        const status=hooks.status(10),open=hooks.open(10); // 조회 순서와 현재10을 보존한다.
        if(!open||status<0){hooks.disconnect(10);hooks.progress('Root Server login failure.');hooks.request(20);}
        else if(!status)state.next[0]=22;
        else{hooks.rootLogin(10);hooks.request(23);}break;
    }
    case 23:hooks.progress('Root Server connected. Awaiting login reply.');break;
    case 24:hooks.request(25);break;
    case 25: {
        hooks.progress('Contacting Challenge Server.');const endpoint=hooks.challengeEndpoint(state.current[0x44/4]|0); // Root 문자열 getter와 실제 servers 배열 선택을 구별한다.
        await hooks.connect(endpoint,0,1);assertCurrent();state.next[0]=26;break;
    }
    case 26: {
        const status=hooks.status(11),open=hooks.open(11); // 준비 전 논리 소켓과 현재 OS 상태를 각각 읽는다.
        if(!open||status<0){hooks.disconnect(11);state.next[0]=hooks.direct?.()?20:38;} // 직접 접속은 자동 로컬 서버 전환(38) 없이 실패(20)로 간다(2026-12-24 EL-MPIP-1).
        else if(!status)state.next[0]=26;
        else{hooks.challengeLogin();hooks.progress('Challenge Server connected. Awaiting login reply.');hooks.request(27);}break;
    }
    case 27:break; // 원문은 로그인 응답을 만들지 않고 공통 확정으로 직행한다.
    }
    assertCurrent();return LocalMissionParentResult.Commit;
}
