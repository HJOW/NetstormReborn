// NSInfo 전체 생성에 같은 실제 Client 전역/물리와 공유 문자열 고리를 빌린다.
#pragma once
#include "client/ClientNsInfoGlobals.h"
#include <functional>
#include <memory>
namespace netstorm::o { class RawPlayerIdentity; } //메타공장이실제Client기록을빌리는조회몸체를반환한다.
// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 RawNsInfoContext 형식이 있다.
namespace netstorm::client {
struct PlayerMenuHooks; //실제Client의주소/Chat/현재전역을기존전체Player메뉴에연결한다.
struct BattleOptionMenuText; //실제선택문자열과현재Xlat저장소의포인터정체성이다.
class ClientGameplayGlobals;class RawSurfaceStorage; // 초기 HUD와 Session의 실제 장기 저장소다.
class ClientChallengeGlobals; //메타목록/패널이같은실제CS할당을빌리며별도참가자사본을만들지않는다.
// NSInfo 창을 만들 때 빌리는 전역, 저장소, 문자열 고리를 묶은 구조체이다.
struct RawNsInfoContext {
    std::shared_ptr<ClientNsInfoGlobals> globals; // 같은 current/zone/서버 목록과 이름80BYTE다.
    std::shared_ptr<ClientChallengeGlobals> challenge; //실제메타분기에서만필수인같은Client CS owner다.일반생성은없어도기존관문으로반환한다.
    std::shared_ptr<ClientGameplayGlobals> gameplay;std::shared_ptr<RawSurfaceStorage> storage; // 현재 known/메타모드를 값 사본 없이 조회한다.
    std::function<std::uint32_t(std::uint32_t)> read; //같은현재배경/fortGump·팔레트색/metadataMode를실제사용시조회한다.
    std::function<std::string(std::string_view)> translate; // 실제 현재 번역을 원본 글꼴 바이트로 제공한다.
    std::function<std::string(std::string_view)> substitute; //실제메타제외TYPE설명의441740(80,0,0,0)설정치환을현재Config에연결한다.
    std::function<std::uint32_t(std::string_view)> storeText;std::function<std::string_view(std::uint32_t)> text; // 실제80칸 형식 문자열 고리의 같은 수명이다.
    std::function<void(std::uint32_t,std::int32_t,std::int32_t,std::uint32_t)> constructButton; // 공통 ButtonGump::ConstructBase를 RawButtonControls가 연결한다.
    std::function<void(std::uint32_t,bool)> enabled; //같은Button가상+3c의현재활성화/Redraw다.
    std::function<void(std::uint32_t,std::uint32_t)> value; //같은Button가상+40의기본/돌버튼현재값쓰기다.
    std::function<o::RawPlayerIdentity()> identity; //실제현재Player/CS/Chat과Client이름을빌리는같은식별자공장이다.
    std::function<void(PlayerMenuHooks&)> playerMenuHooks; //같은현재번역/주소/신뢰도/Chat와미션허용조건을연결한다.UI작성은메뉴소유자가연결한다.
    std::function<void(std::uint32_t)> center; // 현재 SID를 같은 Session의 433ba0와 실제 즉시 카메라 적용에 전달한다.
    std::function<void(const std::function<void(std::span<std::uint8_t>)>&)> status; // 현재 메타 전송 owner를 소비 시점에 조회하며 실제 헤더/11번 송신을 사용한다.
    std::function<void()> kickoffSound; // 현재 실제 음향의 chalKickedoff.wav 우선순위1 재생이다.
    std::function<void(std::uint32_t,std::span<const std::uint8_t>,std::uint32_t)> sendData; // 현재 실제 메타 전송 owner의67h 자료 송신이며 옵션87BYTE도 같은 장치에 전달한다.
    std::function<std::uint32_t(std::uint32_t)> menuType; //현재Session의실제TYPE별칭만선택시조회한다.별도메뉴상수사본을만들지않는다.
    std::function<bool(std::uint32_t)> globallyExcluded; //52f7e0의같은현재87BYTE전역옵션을읽는다.편집중인전투옵션과구별한다.
    std::function<BattleOptionMenuText(std::int32_t,std::uint32_t)> optionChoice; //현재선택getter/원문주소·실제Xlat정체성/원본글꼴BYTE를같은Client에서읽는다.
};
}
