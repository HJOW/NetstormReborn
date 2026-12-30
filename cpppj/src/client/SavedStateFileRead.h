// 저장상태 reader를 실제 Client의 사용자 파일/Player/메타데이터 물리에 연결한다.
#pragma once
#include <cstdint>
#include <span>
// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 SavedStateReadPurpose 형식이 있다.
namespace netstorm::client {
class Client; // 현재 Player/이름/Core/State 소유자가 동기 읽기보다 오래 살아야 한다.
enum class SavedStateReadPurpose { Apply,Inspect }; // Apply는 실제 재접속에 반영하고 Inspect는 독립 출력에서 원래 반환값만 조회한다.
std::int32_t ReadClientSavedState(Client& client,SavedStateReadPurpose purpose=SavedStateReadPurpose::Apply); //004b5890의 파일/부분 읽기·signed 저장시각 계약을 유지하며 안내 조회는 현재 Fort를 바꾸지 않는다.
std::int32_t ReadClientSavedStateImage(Client& client,std::span<const std::uint8_t> image,SavedStateReadPurpose purpose=SavedStateReadPurpose::Apply); // 검증된976BYTE를 같은 Native reader에 공급한다. Inspect는 Player/메타데이터/복구 전역을 반영하지 않는다. 잘못된 구조는 invalid_argument다.
}
