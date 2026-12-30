// 새로 쓰는 코드. 원본 게임·화면을 시작하지 않는 콘솔 출력 지원.
#include "platform/Console.h"
#include <cstdio>
#include <stdexcept>
#if defined(_WIN32)
#include <fcntl.h>
#include <io.h>
#endif
// Windows와 파일·로그·모드처럼 게임 밖 장치를 다루는 네임스페이스다. 이 파일에는 UseBinaryStdout 함수가 있다.
namespace netstorm::platform {
// 원본 바이트를 검증기로 보낼 때 CRLF 변환이 끼어들지 않게 한다.
void UseBinaryStdout() {
#if defined(_WIN32)
    if (_setmode(_fileno(stdout), _O_BINARY) == -1) throw std::runtime_error("Unable to set binary stdout");
#endif
}
}
