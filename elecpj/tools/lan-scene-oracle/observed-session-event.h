// 같은 Session 덤프 요청의 현재 내용물 UI 사건만 읽기 위해 검사 실행본에서 사용한다.
#pragma once
#include <cstdint>
#include <string>
namespace netstorm::client { // 제품 상태를 쓰지 않는 요청 단위 관측이다.
class RawCampaignSession;
void BeginObservedSessionEvent(); // 같은 MCP 요청의 관측을 시작하고 이전 결과를 지운다.
void RecordObservedSessionEvent(const RawCampaignSession* session,std::uint32_t event); // 덤프가 실제 Session을 읽을 때 현재 사건을 보관한다.
void CancelObservedSessionEvent() noexcept; // 덤프 예외가 나도 요청 수명을 닫는다.
std::string FinishObservedSessionEvent(); // 요청 범위를 닫고 존재 여부와 현재 DWORD를 반환한다.
}
