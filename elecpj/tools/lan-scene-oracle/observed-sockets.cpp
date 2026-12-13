// 실제 OS 호출을 한 번 실행한 결과와 같은 게임 시각 기록 위치를 UTF-8 TSV에 남긴다.
#include "observed-sockets.h"
#include "platform/UserDataRoot.h"
#include <algorithm>
#include <cstdlib>
#include <cstdio>
#include <fstream>
#include <limits>
#include <stdexcept>
#include <string>

namespace netstorm::client { // 시각 테이프의 이미 소비한 위치만 읽는다.
std::uint64_t PeekObservedTimeCalls(); // OS 시계/프레임 전진을 실행하지 않는다.
}
namespace { // 검사 프로세스의 한스레드 IO 관측 수명이다.
std::uint32_t currentFrame{},currentPhase{(std::numeric_limits<std::uint32_t>::max)()}; // 첫 캡처 전 phase는 미설치 표지다.
// 관측 파일 쓰기가 호출자의 Winsock 오류 상태를 바꾸지 않도록 원래 값을 복원한다.
class ErrorPreserver {
    int error_{WSAGetLastError()}; // 실제 OS 호출 직후의 원래 스레드 오류다.
public:
    ~ErrorPreserver() { WSASetLastError(error_); } // 정상/예외 복귀 모두 같은 오류를 보존한다.
    int Error() const { return error_; } // 실패 반환에 동반한 실제 코드만 빌린다.
};
// 실제 입력/수신 BYTE를 대소문자나 코드 페이지 변환 없이 표현한다.
std::string Hex(const void* bytes,std::size_t size) {
    if(!size)return "-";if(!bytes)throw std::invalid_argument("실제 소켓 관측 BYTE 누락");
    constexpr char digits[]="0123456789abcdef"; // TSV의 고정 16진 숫자다.
    const auto* source=static_cast<const unsigned char*>(bytes);std::string result;result.reserve(size*2); // 요청/반환 길이만 읽는 지역 문자열이다.
    for(std::size_t index=0;index<size;++index) { result.push_back(digits[source[index]>>4]);result.push_back(digits[source[index]&15]); } // 현재 실제 버퍼의 지정 범위만 읽는다.
    return result;
}
// select 집합의 원래 순서/핸들을 읽으며 정렬하거나 FD 플래그를 수정하지 않는다.
std::string SetText(const fd_set* values) {
    if(!values)return "-";std::string result="["; // null과 명시한 빈 집합을 구별한다.
    for(u_int index=0;index<values->fd_count;++index) { if(index)result+=",";result+=std::to_string(values->fd_array[index]); } // 실제 집합 크기만 소비한다.
    return result+"]";
}
// read/write/error 세 입력 또는 세 결과의 대응을 유지한다.
std::string Sets(const fd_set* read,const fd_set* write,const fd_set* error) { return SetText(read)+"/"+SetText(write)+"/"+SetText(error); }
// SOCKET의 실제 INVALID_SOCKET만 -1로 쓰며 성공 핸들은 자르지 않는다.
std::int64_t SocketResult(SOCKET value) { return value==INVALID_SOCKET ? -1:static_cast<std::int64_t>(value); }
// 기존 자료를 덮지 않고 정상 마감 표지와 전체 관측 수를 남긴다.
class SocketTable {
    std::ofstream file_; // 같은 격리 실행의 UTF-8 ASCII TSV다.
    std::uint64_t sequence_{}; // socket API 호출의 실제 프로세스 내 순서다.
public:
    SocketTable() {
        const auto* isolated=std::getenv("NETSTORM_USER_DATA"); // 사용자 실제 경로 사용을 먼저 거부한다.
        if(!isolated||!*isolated)throw std::runtime_error("소켓 관측에는 사용자 데이터 격리가 필요합니다");
        const auto user=netstorm::platform::UserDataRoot::Resolve();netstorm::platform::UserDataRoot::EnsureDirectory(user.Diagnostics()); // 제품과 같은 경로 정책만 사용한다.
        const auto output=user.Diagnostics()/L"lan-scene-sockets.tsv"; // 현재 실행만 소유하는 새 원시 파일이다.
        if(std::filesystem::exists(output))throw std::runtime_error("기존 소켓 관측은 덮어쓰지 않습니다");
        file_.exceptions(std::ios::badbit|std::ios::failbit);file_.open(output,std::ios::binary);file_<<"netstorm_socket_table\t1\n";
    }
    ~SocketTable() { try { file_<<"end\t"<<sequence_<<'\n';file_.close(); } catch(...) { std::fputs("LAN 소켓 관측 마감 실패\n",stderr); } } // 불완전 종료를 완성 자료와 구별한다.
    // 반환값/오류/인수/바이트는 실제 호출의 결과이며 추가 OS 시각을 읽지 않는다.
    void Record(const char* operation,SOCKET socket,std::int64_t result,int error,const std::string& arguments,const std::string& bytes="-") {
        file_<<++sequence_<<'\t'<<currentFrame<<'\t'<<currentPhase<<'\t'<<netstorm::client::PeekObservedTimeCalls()<<'\t'<<operation<<'\t'<<socket<<'\t'<<result<<'\t'<<error<<'\t'<<arguments<<'\t'<<bytes<<'\n';
    }
};
// 실제 첫 TCP 동작부터 정상 종료까지 한 기록기를 공유한다.
SocketTable& Table() { static SocketTable table;return table; }
}
namespace netstorm::client { // 실제 프레임 표와 같은 위치를 공유한다.
void SetObservedSocketFrame(std::uint32_t frame,std::uint32_t phase) { currentFrame=frame;currentPhase=phase; } // getter로 빌린 값만 저장한다.
}
SOCKET ObservedLanSocket(int family,int kind,int protocol) { const auto result=::socket(family,kind,protocol);const ErrorPreserver error;Table().Record("socket",0,SocketResult(result),result==INVALID_SOCKET?error.Error():0,std::to_string(family)+","+std::to_string(kind)+","+std::to_string(protocol));return result; } // 실제 생성 한 번의 결과다.
int ObservedLanCloseSocket(SOCKET socket) { const auto result=::closesocket(socket);const ErrorPreserver error;Table().Record("close",socket,result,result==SOCKET_ERROR?error.Error():0,"-");return result; } // 반납 순서도 같은 스트림에 남긴다.
int ObservedLanConnect(SOCKET socket,const sockaddr* address,int size) { const auto result=::connect(socket,address,size);const ErrorPreserver error;Table().Record("connect",socket,result,result==SOCKET_ERROR?error.Error():0,std::to_string(size),Hex(address,static_cast<std::size_t>(size)));return result; } // 실제 endpoint를 보존한다.
int ObservedLanBind(SOCKET socket,const sockaddr* address,int size) { const auto result=::bind(socket,address,size);const ErrorPreserver error;Table().Record("bind",socket,result,result==SOCKET_ERROR?error.Error():0,std::to_string(size),Hex(address,static_cast<std::size_t>(size)));return result; } // 실제 바인드 결과다.
int ObservedLanListen(SOCKET socket,int backlog) { const auto result=::listen(socket,backlog);const ErrorPreserver error;Table().Record("listen",socket,result,result==SOCKET_ERROR?error.Error():0,std::to_string(backlog));return result; } // 원래 상한을 변경하지 않는다.
int ObservedLanIoctlSocket(SOCKET socket,long command,u_long* value) { const auto before=*value;const auto result=::ioctlsocket(socket,command,value);const ErrorPreserver error;Table().Record("ioctl",socket,result,result==SOCKET_ERROR?error.Error():0,std::to_string(command)+","+std::to_string(before)+","+std::to_string(*value));return result; } // 원래 비차단 입력/출력이다.
SOCKET ObservedLanAccept(SOCKET socket,sockaddr* address,int* size) { const auto capacity=*size;const auto result=::accept(socket,address,size);const ErrorPreserver error;Table().Record("accept",socket,SocketResult(result),result==INVALID_SOCKET?error.Error():0,std::to_string(capacity)+","+std::to_string(*size),result==INVALID_SOCKET?"-":Hex(address,static_cast<std::size_t>((std::min)(capacity,*size))));return result; } // 성공한 원격 주소만 읽는다.
int ObservedLanSelect(int ignored,fd_set* read,fd_set* write,fd_set* errors,const timeval* timeout) {
    const auto before=Sets(read,write,errors),wait=timeout?std::to_string(timeout->tv_sec)+","+std::to_string(timeout->tv_usec):"-"; // 원래 요청한 집합과 timeout 사본이다.
    const auto result=::select(ignored,read,write,errors,timeout);const ErrorPreserver error;Table().Record("select",0,result,result==SOCKET_ERROR?error.Error():0,std::to_string(ignored)+";"+wait+";"+before,Sets(read,write,errors));return result;
}
int ObservedLanReceive(SOCKET socket,char* bytes,int size,int flags) { const auto result=::recv(socket,bytes,size,flags);const ErrorPreserver error;Table().Record("recv",socket,result,result==SOCKET_ERROR?error.Error():0,std::to_string(size)+","+std::to_string(flags),result>0?Hex(bytes,static_cast<std::size_t>(result)):"-");return result; } // EOF/오류의 미작성 버퍼는 읽지 않는다.
int ObservedLanSend(SOCKET socket,const char* bytes,int size,int flags) { const auto result=::send(socket,bytes,size,flags);const ErrorPreserver error;Table().Record("send",socket,result,result==SOCKET_ERROR?error.Error():0,std::to_string(size)+","+std::to_string(flags),Hex(bytes,static_cast<std::size_t>(size)));return result; } // 실제 요청 전체와 소비 길이를 구별한다.
ULONGLONG ObservedLanMilliseconds() { const auto result=::GetTickCount64();const ErrorPreserver error;Table().Record("milliseconds",0,static_cast<std::int64_t>(result),0,"-");return result; } // 원래 MOD 장치의 실제 조회 한 번만 실행한다.
