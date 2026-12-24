// 사용자가 입력한 멀티플레이어 서버 IPv4[:포트] 직접 접속의 주소 해석과 선택·로그인 기한·실패 안내 상태다.
// 근거: cpppj client/RootServerEndpoint.cpp ParseMultiplayerServerAddress·UberGump·MetaConnectionRuntime(CP1561), dotnetpj 2.439 ClientDirectMetaServer.
// elecpj 전용이며 webpj 배포물에는 들어가지 않는다. 2026-12-24 EL-MPIP-1에서 추가했다.

// 요청마다 적용하는 실제 벽시계 로그인 기한(초)이다. cpppj·dotnetpj의 15초와 같다.
export const DIRECT_META_LOGIN_SECONDS=15;

// [begin,end) 구간이 비어 있지 않은 십진 숫자만이고 maximum 이하이면 값을, 아니면 null을 돌려준다(부호·공백 불가).
function digits(text,begin,end,maximum) {
    if(end<=begin)return null;let value=0;
    // 숫자만 허용하며 범위를 넘으면 곧바로 실패한다.
    for(let index=begin;index<end;index++){const code=text.charCodeAt(index);if(code<48||code>57)return null;value=value*10+(code-48);if(value>maximum)return null;}
    return value;
}

// 입력 문자열을 DNS 조회 없이 검사·정규화한다. 앞뒤 공백·탭만 허용하고 네 십진 옥텟(첫 옥텟 1..223)과 선택 포트(1..65535, 생략 시 defaultPort)만 받는다.
// 사용: parseMultiplayerServerAddress('127.0.0.1:24780',6800) → {host:'127.0.0.1',port:24780}. 형식 오류는 RangeError를 던지며 호출자는 저장·접속하지 않는다.
export function parseMultiplayerServerAddress(text,defaultPort) {
    if(typeof text!=='string')throw new TypeError('멀티플레이 서버 주소 문자열 필요');
    const value=text.replace(/^[ \t]+|[ \t]+$/gu,'');
    if(!value.length||value.length>=80||value.includes('\0'))throw new RangeError('멀티플레이 서버 주소는 IPv4[:포트] 형식이어야 합니다');
    const colon=value.indexOf(':'),host=colon<0?value:value.slice(0,colon),octets=[];let begin=0;
    // 정확히 네 개의 십진 옥텟 전체를 소비한다.
    for(let index=0;index<4;index++){
        const end=index===3?host.length:host.indexOf('.',begin);
        if(end<0||end<=begin)throw new RangeError('멀티플레이 서버 IPv4 필드가 부족합니다');
        const octet=digits(host,begin,end,255);if(octet===null)throw new RangeError('멀티플레이 서버 IPv4 필드 범위 오류');
        octets.push(octet);begin=end+1;
    }
    if(!octets[0]||octets[0]>=224)throw new RangeError('멀티플레이 서버에는 유니캐스트 IPv4 주소를 입력해야 합니다');
    let port;
    if(colon<0){if(!Number.isInteger(defaultPort)||defaultPort<1||defaultPort>65535)throw new RangeError('멀티플레이 서버 기본 포트 범위 오류');port=defaultPort;}
    else{port=digits(value,colon+1,value.length,65535);if(!port)throw new RangeError('멀티플레이 서버 포트는 1..65535 범위여야 합니다');}
    return {host:octets.join('.'),port};
}

// 직접 접속 한 건의 상태다. 사용: 주소 입력 성공 시 select, State19의 34 요청 자리에서 writeFound, 접속마다 arm, 매 Poll takeExpired, 28 응답 answered, 20 도달 markFailed, 메인 메뉴 takeFailure.
export class DirectMetaServer {
    #endpoint='';#deadline=0;#failure=false; // 정규화한 "host:port"·현재 기한(0이면 없음)·메인 메뉴 안내 예약이다.
    // 정규화한 "host:port"이며 비어 있으면 직접 접속이 아니다.
    get endpoint() { return this.#endpoint; }
    // 직접 접속이 선택돼 있으면 참이다.
    get active() { return this.#endpoint.length>0; }
    // 현재 로그인 기한(벽시계 초)이며 0이면 없다.
    get deadline() { return this.#deadline; }
    // 검사를 통과한 주소를 대상으로 정하고 기한·안내 예약을 지운다.
    select(endpoint) { if(typeof endpoint?.host!=='string'||!Number.isInteger(endpoint.port))throw new TypeError('직접 접속의 해석된 주소 필요');this.#endpoint=endpoint.host+':'+endpoint.port;this.#deadline=0;this.#failure=false; }
    // 기존 UDP 검색을 고를 때 직접 접속 선택을 지운다.
    clear() { this.#endpoint='';this.#deadline=0;this.#failure=false; }
    // 직접 접속이면 이번 접속 요청의 새 로그인 기한을 건다(최초·영역 재접속 모두).
    arm(now) { if(this.active)this.#deadline=now+DIRECT_META_LOGIN_SECONDS; }
    // 로그인 응답(State28)을 받았으므로 사람의 안내창 확인 시간에는 기한을 적용하지 않는다.
    answered() { this.#deadline=0; }
    // 26/27 대기 중 기한이 지났으면 기한을 지우고 참이다. 호출자는 연결11을 끊고 다음 State를 20으로 쓴다.
    takeExpired(phase,now) { if(!this.#deadline||(phase!==26&&phase!==27)||now<this.#deadline)return false;this.#deadline=0;return true; }
    // 실패 State20에 도달했을 때 직접 접속이면 메인 메뉴 안내를 예약한다.
    markFailed() { if(this.active)this.#failure=true; }
    // 예약된 실패 안내를 한 번만 꺼낸다.
    takeFailure() { const pending=this.#failure;this.#failure=false;return pending; }
    // 같은 36 블록(Uint32Array 36칸)에 주소(+8, NUL 종료)와 포트(+0x30)만 쓴다. 검색 결과 없이 기존 36의 실제 접속만 준비한다.
    writeFound(block,defaultPort) {
        if(!this.active)throw new Error('직접 메타 접속의 유효 주소 없음');if(!(block instanceof Uint32Array)||block.length!==36)throw new RangeError('직접 메타 접속의 실제 144BYTE 블록 필요');
        const endpoint=parseMultiplayerServerAddress(this.#endpoint,defaultPort),bytes=new Uint8Array(block.buffer,block.byteOffset,block.byteLength);
        if(endpoint.host.length+1>0x30-8)throw new RangeError('직접 메타 접속의 36 주소 범위 오류');
        // 주소 문자를 한 바이트씩 쓰고 NUL로 끝낸다.
        for(let index=0;index<endpoint.host.length;index++)bytes[8+index]=endpoint.host.charCodeAt(index);
        bytes[8+endpoint.host.length]=0;block[0x30/4]=endpoint.port>>>0;
    }
}
