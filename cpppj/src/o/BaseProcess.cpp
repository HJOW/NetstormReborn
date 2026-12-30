// 원본 BaseProcess.cpp. 기반 클래스 표 005019ec의 슬롯 6은 빈 실행 메서드다.
#include "o/BaseProcess.h"
// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 BaseProcess 형식의 함수 본문이 있다.
namespace netstorm::o {
// 프레임마다 호출되지만 기반 클래스 자체에는 갱신 동작이 없다.
void BaseProcess::RunFrame() {}
}
