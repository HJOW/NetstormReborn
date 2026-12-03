// R의 원격 명령 세션 전역과 이벤트를 호스트 포인터 절삭 없이 표현한다. 근거: RemoteCommand.h.

// 원문 callback 인자0/1/실제 행 포인터의 의미를 분리한 같은 enum 순서다.
export const ROOT_REMOTE_COMMAND_EVENT=Object.freeze({Started:0,Ended:1,Line:2});
// socket 포인터가 없는 세션의 uintptr INVALID_SOCKET이다. 실제 Node 소켓 token과 구별한다.
export const ROOT_REMOTE_INVALID_SOCKET=0xffffffffffffffffn;
// 별개 세션마다 최초 BSS0 버퍼를 한 번만 만들고 재시작 때 지우지 않는다.
export function createRootRemoteCommandState() { return{
    negotiation:0, // 현재 IAC0/1/2 상태 DWORD다.
    subnegotiation:0, // 비영이면 일반 입력을 막는 독립 DWORD다.
    command:0, // 마지막 협상 명령 BYTE이며 다음 상태 분기와 별개다.
    output:new Uint8Array(4800), // 같은 현재 송신 물리이며 consume 뒤 tail도 보존한다.
    line:new Uint8Array(160), // callback에 직접 빌리는 mutable 현재 행이다.
    lineLength:0, // 현재 행 길이 DWORD이며 signed159 관문을 적용한다.
    outputLength:0, // 현재 출력 길이 DWORD이며 실제4800BYTE와 구별한다.
    masking:0, // 비영 마스킹 선택이며 Start에서만0으로 만든다.
    maskCharacter:0x2a, // 최초 '*'이며 Start에서 재설정하지 않는다.
    userData:0n, // uintptr 사용자 값이며 Number로 절삭하지 않는다.
}; }
