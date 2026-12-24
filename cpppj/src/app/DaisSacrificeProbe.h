// CLI 검사에서만 격리한 두 참가자의 희생 마지막 구간을 준비한다.
#pragma once
#include <string>
namespace netstorm::client { class Client; } // 실제 앱 전역과 현재 Session을 소유한다.
namespace netstorm::app { // 제품 메뉴에는 노출하지 않는 유한 시험 준비 경계다.
std::string PrepareLanRankSacrifice(client::Client& client); // 실제 전투/두 참가자/격리 저장을 확인한 뒤 포획 내용물·선택 보상·제단24를 기존 생성/송신 장치로 준비한다.
}
