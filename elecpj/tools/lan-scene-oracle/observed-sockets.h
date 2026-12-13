// 검사 실행본의 실제 Winsock 반환값을 읽으며 제품 소켓/시계의 결과를 바꾸지 않는다.
#pragma once
#ifndef WIN32_LEAN_AND_MEAN
#define WIN32_LEAN_AND_MEAN // 관측 헤더도 구형 Winsock 선언을 가져오지 않는다.
#endif
#include <winsock2.h>
#include <cstdint>

// 실제 socket 생성의 인수·반환 핸들을 한 번 기록한다.
SOCKET ObservedLanSocket(int family,int kind,int protocol);
// 실제 닫기 반환과 같은 핸들의 수명 끝을 기록한다.
int ObservedLanCloseSocket(SOCKET socket);
// 실제 접속 주소와 동기/진행 중 결과를 기록한다.
int ObservedLanConnect(SOCKET socket,const sockaddr* address,int size);
// 실제 bind 주소/반환을 기록한다.
int ObservedLanBind(SOCKET socket,const sockaddr* address,int size);
// 실제 listen backlog와 반환을 기록한다.
int ObservedLanListen(SOCKET socket,int backlog);
// 실제 비차단 설정의 입력/출력과 반환을 기록한다.
int ObservedLanIoctlSocket(SOCKET socket,long command,u_long* value);
// 실제 accept 반환/원격 주소만 기록하며 새 연결을 만들지 않는다.
SOCKET ObservedLanAccept(SOCKET socket,sockaddr* address,int* size);
// 원래 select의 입력/출력 집합과 대기 인수·반환을 기록한다.
int ObservedLanSelect(int ignored,fd_set* read,fd_set* write,fd_set* error,const timeval* timeout);
// 실제 부분 수신 길이·수신 BYTE·would-block/EOF를 기록한다.
int ObservedLanReceive(SOCKET socket,char* bytes,int size,int flags);
// 실제 송신 요청 BYTE·양수 소비 길이·오류를 기록한다.
int ObservedLanSend(SOCKET socket,const char* bytes,int size,int flags);
// 원래 MOD 제한 장치가 요청한 GetTickCount64의 같은 반환만 기록한다.
ULONGLONG ObservedLanMilliseconds();

namespace netstorm::client { // 현재 주루프의 읽기 위치이며 Client/World를 소유하지 않는다.
// 같은 실제 프레임 경계 뒤의 번호/phase를 저장하며 시계를 조회하지 않는다.
void SetObservedSocketFrame(std::uint32_t frame,std::uint32_t phase);
}
