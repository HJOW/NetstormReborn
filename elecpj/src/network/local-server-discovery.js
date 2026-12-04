// CPP RawLocalServerDiscovery의 같은 Client 토큰/두 기한·CRT·144BYTE State를 빌린다. OS 열기/실제 UI는 선택한 caller 장치다.
import {ClientLocalStateGlobals} from '../../../webpj/www/core/client-local-state-globals.js';

// 선택한 경계에서만 실제 장치를 요구해 앞선 Native 쓰기를 보존한다.
function need(hooks,name) { if(typeof hooks?.[name]!=='function')throw new Error('로컬 서버 검색의 실제 장치 미연결:'+name);return hooks[name]; }
// 선언 길이와 별개인 실제 BYTE 물리에서 little endian DWORD를 읽는다.
function read(packet,at) { if(!(packet instanceof Uint8Array)||at>packet.length||packet.length-at<4)throw new RangeError('66h 검색 수신의 실제 DWORD 부족');return new DataView(packet.buffer,packet.byteOffset,packet.byteLength).getUint32(at,true); }
// 원문 고정 State 블록의 같은 물리만 선택한다. 미선택 블록은 조회하지 않는다.
function block(state,name) { const value=state?.[name];if(!(value instanceof Uint32Array)||value.length!==36)throw new RangeError('검색 State의 실제144BYTE 부족:'+name);return value; }
// double의 signed64 절삭 하위DWORD다. FISTP 무효 값은 하위0이며 게임 난수는 건드리지 않는다.
function seed(value) { return !Number.isFinite(value)||value< -9223372036854775808||value>=9223372036854775808?0:Number(BigInt.asUintN(32,BigInt(Math.trunc(value)))); }
// 같은 CRT를 한 번만 소비하고 별도 double 저장 경계의0.500~0.599초를 반환한다.
function retry(random) { return (random.next()%100)*0.001+0.5; }

// 사용: localServerDiscoveryGlobals(현재 실제 local). 새 토큰/타이머를 만들거나 초기화하지 않는다.
export function localServerDiscoveryGlobals(local) {
    if(!(local instanceof ClientLocalStateGlobals))throw new TypeError('검색의 실제 Client local 전역 필요');const token=local.localServerToken(),search=local.localServerSearchEnd(),again=local.localServerRetryEnd(); // 원문 세 주소를 같은 수명으로 빌린다.
    return{get token(){return token.value;},set token(value){token.value=value;},get searchEnd(){return search.value;},set searchEnd(value){search.value=value;},get retryEnd(){return again.value;},set retryEnd(value){again.value=value;}};
}

// version1/type66/길이12와 현재 명령/값 두 DWORD를 작성한다.
export function makeLocalServerDiscoveryPacket(command,value) { const packet=new Uint8Array([1,0x66,12,0,0,0,0,0,0,0,0,0]),view=new DataView(packet.buffer);view.setUint32(4,command,true);view.setUint32(8,value,true);return packet; }
// 원문 R의 같은 가변12BYTE를 세 번 전달한다. 장치 존재 선택은 caller에 남긴다.
export function announceLocalServer(basePort,broadcast) { const packet=makeLocalServerDiscoveryPacket(1,basePort);for(let attempt=0;attempt<3;attempt++){if(typeof broadcast!=='function')throw new Error('로컬 서버 공지의 실제 송신 장치 없음');broadcast(packet);} } // 반복마다 같은 packet을 실제 송신한다.
// 초기/재검색은 호출 시점의 현재 토큰을 읽는다. 바인딩/송신 성공은 합성하지 않는다.
export function broadcastLocalServerDiscovery(globals,hooks) { const packet=makeLocalServerDiscoveryPacket(0,globals.token);need(hooks,'broadcast')(packet); }
// 동기 Native 경계다. 비동기 호스트는 실제 open 완료 뒤 이 장치의 동기 경계를 연결해야 한다.
export function beginLocalServerDiscovery(globals,random,hooks) { need(hooks,'open')();random.setState(seed(need(hooks,'wall')()*1000));let token=0;for(let byte=0;byte<4;byte++)token=((token<<8)|(random.next()&255))>>>0;globals.token=token;broadcastLocalServerDiscovery(globals,hooks); } // 네 rand의 첫 lowBYTE가 최상위가 된다.
// 34/35는 같은 순서의 장치를 동기 원문과 비동기 OS에서 함께 사용한다.
function* searchSteps(state,globals,random,starting) {
    if(starting){
        yield ['progress'];yield ['open'];random.setState(seed((yield ['wall'])*1000));let token=0;
        for(let byte=0;byte<4;byte++)token=((token<<8)|(random.next()&255))>>>0; // 같은 CRT의 네 lowBYTE를 순서대로 사용한다.
        globals.token=token;yield ['broadcast',makeLocalServerDiscoveryPacket(0,globals.token)];globals.searchEnd=(yield ['wall'])+5;
        const delay=retry(random);globals.retryEnd=delay+(yield ['wall']);yield ['palette'];block(state,'immediate')[0]=35;return;
    }
    if(globals.retryEnd<=(yield ['wall'])){yield ['broadcast',makeLocalServerDiscoveryPacket(0,globals.token)];const delay=retry(random);globals.retryEnd=delay+(yield ['wall']);}
    if(globals.searchEnd!==0&&globals.searchEnd<=(yield ['wall'])){globals.searchEnd=0;if(!(yield ['serverWindowExists'])){block(state,'immediate')[0]=37;block(state,'next')[0]=35;return;}globals.searchEnd=4+(yield ['wall']);}
    block(state,'next')[0]=35;
}
// 동기 원문 대조에서는 Promise를 거부해 완료되지 않은 장치 뒤의 쓰기를 막는다.
function runSearch(body,hooks) { let step=body.next();while(!step.done){const [name,...args]=step.value,result=need(hooks,name)(...args);if(result&&typeof result.then==='function')throw new TypeError('동기 검색에 비동기 장치');step=body.next(result);}return step.value; } // 장치 순서와 선택 오류를 그대로 전파한다.
// 실제 비동기 장치 완료 뒤에는 같은 owner와 현재 State를 검사한 후에만 재개한다.
async function runSearchAsync(body,hooks,assertCurrent) { let step=body.next();while(!step.done){const [name,...args]=step.value;let result=need(hooks,name)(...args);if(result&&typeof result.then==='function'){result=await result;if(typeof assertCurrent!=='function')throw new Error('비동기 검색의 현재 수명 검사 미연결');assertCurrent();}step=body.next(result);}return step.value; } // 각 실제 대기 뒤에만 수명을 다시 검사한다.
// progress→open/첫 송신→두 기한→팔레트→즉시35 순서의 동기 원문 대조다.
export function startLocalServerSearch(state,globals,random,hooks) { return runSearch(searchSteps(state,globals,random,true),hooks); }
// 먼저 재송신을 검사하고 만료 때만 실제 서버 존재를 묻는다.
export function continueLocalServerSearch(state,globals,random,hooks) { return runSearch(searchSteps(state,globals,random,false),hooks); }
// 실제 비동기 open/송신/팔레트가 끝나야 다음 상태를 기록한다.
export function startLocalServerSearchAsync(state,globals,random,hooks,assertCurrent) { return runSearchAsync(searchSteps(state,globals,random,true),hooks,assertCurrent); }
// 실제 비동기 재송신과 서버 존재 조회가 끝나야 다음 상태를 기록한다.
export function continueLocalServerSearchAsync(state,globals,random,hooks,assertCurrent) { return runSearchAsync(searchSteps(state,globals,random,false),hooks,assertCurrent); }
// 명령1은 현재36을 먼저 쓴 뒤 주소/포트/Run을 선택한다. 다른 명령은 signed 토큰 경쟁만 처리한다.
export function receiveLocalServerDiscovery(state,globals,sender,packet,hooks) {
    if(read(packet,4)===1){block(state,'current')[0]=36;const text=need(hooks,'peerAddress')(sender);if(typeof text!=='string')throw new TypeError('66h 실제 현재 주소 문자열 필요');const address=new TextEncoder().encode(text),current=block(state,'current'),bytes=new Uint8Array(current.buffer,current.byteOffset,current.byteLength);if(address.length>=bytes.length-8)throw new RangeError('66h 검색 주소의 현재 State 물리 초과');bytes.set(address,8);bytes[8+address.length]=0;current[0x30/4]=read(packet,8);need(hooks,'processState')();return;}
    if((read(packet,8)|0)<(globals.token|0))globals.searchEnd=need(hooks,'wall')()+12;
}
