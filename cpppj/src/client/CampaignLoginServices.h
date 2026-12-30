// 실제 미션 로그인에 필요한 현재 설정/시계/표시 장치만 빌린다.
#pragma once
#include "o/RawMissionSettingsPacket.h"
#include "o/RawSavedStateWrite.h" // 일반 재접속 저장은 실제 사용자 FILE 장치만 빌린다.
#include "client/CampaignTransportServices.h"
#include <optional>
#include <functional>
#include <string_view>
namespace netstorm::o { enum class LocalMissionProgress; } // 진행 종류만 빌리며 상태 분배기를 서비스에 소유하지 않는다.
// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 CampaignLoginServices 형식이 있다.
namespace netstorm::client {
// 미션 로그인에 필요한 설정, 시계, 표시 장치를 호출자에게서 빌려 담는 구조체이다.
struct CampaignLoginServices {
    std::function<void(std::uint32_t,std::span<const std::uint8_t>)> metaBattleDescription; //일반71h도 실제 현재 CS 자식/가상88·특정 전투 표시를 선택한다.
    std::function<void(std::uint32_t,std::span<const std::uint8_t>)> metaBattleOptions; //일반67h도 현재 CS가 비영이면 같은0042c920/실제음향·NSInfo를 선택한다.
    bool frameLoginTimer{}; // 실제 Client만 원문439ae3 위치에서 타이머를 호출하며 독립 Session은 기존 Pump 호출을 유지한다.
    std::function<std::int32_t(std::string_view,std::int32_t)> configInt; //현재 원본 설정값과 누락 기본값이다.
    std::function<double()> wallSeconds; //정지와 무관한 원본 현재 벽시각이다.
    std::function<double()> gameSeconds; // 시간 동기화 응답의 실제 현재 게임시각이며 고정된 Frame.game 사본을 쓰지 않는다.
    std::function<std::uint32_t()> clock; //원본 CRT clock의 현재32비트다.
    std::function<void()> refresh; //같은 실제 UI/SP 표시의 현재 원문 재수집을 요청한다.
    std::function<bool()> playerUiBusy; // 역사적 필드명이며 원문00449200의 실제 전투 종료 관문을 조회한다. 메뉴 존재 여부로 대신하지 않는다.
    std::function<void(std::uint32_t,std::uint32_t,std::uint32_t)> playerNotice; //현재 Player 표시 사건을 실제 UI에 전달한다.
    std::function<void(std::uint32_t,bool,std::uint32_t,std::span<const std::uint8_t>)> observePacket; //선택검사전용현재sender/boss/local과수신바이트의읽기전용관측이다.
    std::function<void(std::string_view)> log; //로그인/전송의 원본 진단과 상태를 실제 로그에 남긴다.
    std::uint32_t* requestPhase{}; //실제 ClientAudio의005c85ac 결과DWORD를 빌리며 독립fixture는 기존 지역fallback을 쓴다.
    std::function<void()> initializeRenderer; // State7의 Zone 설치/반납 뒤 실제4993c0을 호출한다. 실제 앞선 Player 정리를 채택한 미션에는 필수이며 독립 상태8 검사만 생략할 수 있다.
    std::function<void(std::uint32_t)> uiMode; // State7의2/State13의3을 현재 명령으로 실제466280/Gump Route에 보낸다. 단순 화면 갱신으로 대신하지 않는다.
    std::function<void()> battlePalette; // State7의 다음8 예약/진행 안내 뒤 현재 battlePal을 조회하고 실제4b6100에 적용한다.
    std::function<void()> closeProgress; // 실제 State13/로그인 타이머의4c8dc0을 같은 현재 안내 serial/공통 Kill에 연결한다.
    std::function<void()> startingProgress; // State7의 인자20/즉시8 예약 뒤 전투 팔레트보다 앞서 현재 미션 진행 안내를 만든다. 실제 Client에는 필수다.
    std::function<void()> creatingIslands; // 중앙섬 metadata의 번역 안내를 같은 현재 transient HTML 창에 재설정한다.
    std::function<void(o::LocalMissionProgress,std::int32_t)> progress; // State7/8/9·송신 뒤 안내를 실제 번역/공유 HTML 창으로 전달한다.
    std::function<void()> initializeChat; //0048fb30의 저장게임 복원 뒤 같은 Client의 실제0042e050을 재실행한다.
    std::function<void(std::uint32_t,std::uint32_t)> removeChat; //00444ff0의현재subscriber/채널mask해제를같은Client100기록에연결한다.
    std::function<void()> selectReconnectFort; // 일반 State7의 재접속 표식 뒤00460980 현재 이름 선택이다. 파일 Reload로 대신하지 않는다.
    std::optional<CampaignTransportServices> transport; // 명시 LAN/공통 전송만 주입하며 없으면 기존 내부 미션 양끝을 사용한다.
    std::function<void(std::uint32_t)> attachCommander; // 비서버 State13의 실제 Commander 연결이며 누락은 해당 선택 위치에서 명시 거부한다.
    std::function<void(std::uint32_t)> queueAlliance; // 팀 구성의 packed owner/target을 원문02000122의 실제 일반 입력 고리에 두 번 같은 인자로 예약한다.
    std::function<void(std::uint32_t,std::uint32_t,std::uint32_t)> status; // 종류/Player/parameter의 실제 표시1/빈문자열 MessageBoard 안내다.
    std::function<void()> abortBattle; // 로그인 타이머 Abort가 같은004b6350/사용자 저장 파일 삭제를 실행한다.
    std::function<std::string(std::string_view)> translate; // 일반 대기 화면의 원문 조각을 현재 표시 부호화로 번역한다.
    std::function<double()> frameWallSeconds; //0055b4d8의 현재 프레임 벽시각이며 새 wall getter 호출로 바꾸지 않는다.
    std::function<std::uint32_t(std::string_view)> showTimerProgress; //cf570의 실제 반환 serial을005c85b0에 저장하도록 돌려준다.
    std::function<void()> closeTimerProgress; //005c85b0만4c8d90으로 닫으며 공통 transient serial과 합치지 않는다.
    std::optional<o::SavedStateWriteHooks> reconnectFile; // 실제 Client만 같은 사용자 홈 경로/VFS/FILE을 제공하며 미션의 자연 반환에는 요구하지 않는다.
    std::function<void(std::int32_t,std::int32_t,std::int32_t)> clearStatus; //State15의종류1/player0/표시0/parameter0을 같은 실제 MessageBoard에 전달한다.
    std::function<void()> reconnectUi; //67h의 현재 battle&&!mission&&saved 관문 뒤004c7880 전체 HUD 재생성을 수행한다.
};
}
