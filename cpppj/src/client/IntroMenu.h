// 원본 Intro 존재 감지와 PlayIntro 일반 입력을 실제 Native 영상 상태에 연결한다.
#pragma once
#include "client/InputEvent.h"
#include "o/RawLocalMissionState.h"
#include <functional>
#include <string>
#include <string_view>

namespace netstorm::client { // 메인 메뉴 표시와 일반 입력이 같은 감지/요청 부모를 사용한다.
inline constexpr std::uint32_t kPlayIntroCommand=0x020000d8U; //00543248의 PlayIntro→00542a54 초기 명령 DWORD다.
std::uint32_t DetectIntroMovie(std::uint32_t& available,const std::function<std::string()>& path,const std::function<std::uint32_t(std::string_view)>& probe); //00435de0: 0쓰기→현재 introMovie→비어 있지 않으면 존재 조회→비영이면1쓰기다.
// 현재 언어의 영상(<언어>intro2x.smk)이 없으면 같은 폴더의 영어 영상 경로를, 그 밖에는 받은 경로를 그대로 돌려준다.
// 영어·독일어와 다른 이름의 사용자 지정 영상은 바꾸지 않는다. 표시 감지와 State39 재생이 함께 쓴다. (2026-12-26 CP1584: 사용자 결정 D14. 원본 CD에는 영어·독일어 영상만 있다)
std::string ResolveIntroMovie(std::string path,const std::function<std::uint32_t(std::string_view)>& probe);
bool DispatchPlayIntroInput(const InputEvent& event,o::LocalMissionStateStorage state); //004d8xxx→004b3520: release는 소비만 하고 나머지는 next39/next+8c=1을 쓴다.
}
