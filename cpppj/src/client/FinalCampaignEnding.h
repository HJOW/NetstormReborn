// 11.01 최종 승리 안내와 엔딩의 단일 수명·새 누름 입력을 관리한다.
#pragma once
#include "client/InputEvent.h"
#include "client/VFXDraw.h"
#include <array>
#include <functional>
#include <optional>
#include <string_view>

namespace netstorm::client { // 게임/검사가 공유하는 최종 엔딩 경계다.
struct FinalEndingContext { // 저장 값 대신 이번 실행의 실제 미션 문맥을 공급한다.
    std::string_view mission; // 현재 Guide 이름이다.
    bool campaign{},demo{},testBattle{},editor{},lan{}; // 공식 일반 캠페인만 허용하는 현재 모드다.
};
class FinalCampaignEnding { // 미션 교체 때 Reset하고 성공 안내 생성 뒤 Arm한다.
public:
    void Arm(FinalEndingContext context,std::string_view section); // 실제 생성된 승패 안내만 전달한다.
    bool Confirm(const InputEvent& event,const std::function<IndexedImage()>& load); // 무장한 성공 확인에서만 그림을 한 번 읽는다.
    bool Input(const InputEvent& event); // 모든 입력의 누름/뗌을 추적하며 엔딩의 새 종료 누름만 true다.
    IndexedImage Fit(int width,int height) const; // 화면 전체의 최근접 불투명 인덱스 그림을 만든다.
    void Reset(); // 교체/종료 때 원본 그림과 무장을 함께 반납한다.
    bool Active() const { return active_; } // 전용 화면과 입력이 활성 상태인지 읽는다.
    bool Armed() const { return armed_; } // 성공 안내 확인을 기다리는지 읽는다.
    bool Shown() const { return shown_; } // 이번 미션에서 이미 한 번 호출했는지 읽는다.
private:
    bool armed_{},active_{},shown_{}; // 확인 대기·표시·단일 호출 잠금이다.
    std::array<bool,5> down_{}; // 왼쪽/오른쪽/Esc/Enter/Space의 현재 누름을 보존한다.
    std::optional<IndexedImage> image_; // 엔딩 표시 동안만 소유하는 원본 첫 GIF 그림이다.
};
}
