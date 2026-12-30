// 검사 관찰 콜백을 사용하지 않고 현재 클라이언트의 실제 서비스를 빌린다.
#include "client/CampaignClientServices.h"
#include "o/AiDifficulty.h" //11차: 난이도 설정 키와 값 규칙을 쓴다.
#include "client/DifficultyUnlockPersistence.h" // 잠긴 양끝 저장값은 보통으로 해석한다.
#include "client/ClientMetaBattleDescription.h" //일반71h도 같은 실제 Client의 설명/표시 장치를 빌린다.
#include "client/NativeMetaBattleOptions.h" //일반 로그인67h도 실제 CS 수신 자식과 같은 현재 장치를 사용한다.
#include "client/MissionFortRequest.h"
#include "client/ClientGameplayGlobals.h"
#include "client/ClientKencloudGlobals.h"
#include "client/ClientHtmlWindowGlobals.h"
#include "client/CurrentAllocationBytes.h"
#include "client/SoloMapCatalog.h"
#include "client/RawCampaignMissionStartBindings.h"
#include "client/GameWorld.h"
#include "client/UberGump.h"
#include "client/ClientAudio.h"
#include "client/ClientMain.h"
#include "client/ClientDiagnostics.h"
#include "client/ClientBuildReplay.h" // Session과 실제 Kernel 재생기가 같은 전역을 공유한다. //31h ht와 실제 Frame이 동일한 장기 진단 전역을 공유한다.
#include "client/ClientConstructionGlobals.h" // 같은 Native 건설 상태/물리/전역을 모든 설치 경로에 결합한다.
#include "client/ClientLocalStateGlobals.h"
#include "client/ClientColorSortInput.h" // 같은 Client의 공통 현재 색표 소유자를 빌린다.
#include "client/ClientChatRuntime.h"
#include "client/ClientStaticStrings.h"
#include "client/ClientSpGlobals.h"
#include "client/ClientConnectionGlobals.h"
#include "client/RawButtonControls.h"
#include "client/RawMenuControls.h"
#include "client/WarningMessages.h" // 일반 로그인/동맹의 실제 종류9/7 안내도 같은 MessageBoard를 사용한다.
#include "client/RawBattleLeave.h" // 로그인 Abort도 같은 Native 상태 예약/부분 효과를 공유한다.
#include "client/SavedStateFiles.h" // 실제 사용자 저장 namespace의!state.dat 삭제 장치다.
#include "client/ClientLanRecovery.h" // 실제 writer는 Client별 세대/반납을 사용한다.
#include "client/SavedStateFileWrite.h" // 일반 로그인 완료의!state.dat도 같은 사용자 경로/VFS 쓰기를 사용한다.
#include "client/RawChatChannels.h"
#include "client/DisplayTextInput.h" // 확장 AI 기본 이름은 Player의 고정 BYTE 칸에서 문자 단위로 제한한다.
#include "client/ScriptCommand.h"
#include "o/OriginalText.h"
#include <algorithm>
#include <array>
#include <bit>
#include <ctime>
#include <cstdio>
#include <cstdlib>
#include <cstring>
#include <iostream>
#include <limits>
#include <stdexcept>
#include <utility>
#include <type_traits>
#ifdef _WIN32
#ifndef NOMINMAX
#define NOMINMAX //Win32의max매크로가표준numeric_limits와충돌하지않게한다.
#endif
#include <windows.h>
#endif

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 MakeSoloMapCatalogClientEffects, MakeCampaignMissionStartEffects, MakeCampaignSubscriberClientServices 등 함수가 있다.
namespace netstorm::client {
// 이 파일 안에서만 쓰는 도우미다: CurrentBridgeScratchBytes, CurrentRicochetScratchBytes.
namespace {
// 초기화하지않은현재caller8BYTE를자기프로세스읽기로복사하고C++미정값연산을피한다.
void CurrentBridgeScratchBytes(std::span<std::uint8_t> bytes) {
    if (bytes.size()!=8) throw std::invalid_argument("AI 검색 caller 입력8BYTE 크기 오류");
#ifdef _WIN32
    std::array<std::uint8_t,8> current;SIZE_T read{};
    if (!ReadProcessMemory(GetCurrentProcess(),current.data(),bytes.data(),bytes.size(),&read) || read!=bytes.size()) throw std::runtime_error("AI 검색 현재 caller8BYTE 조회 실패");
#else
    throw std::logic_error("AI 검색 현재 caller8BYTE의 Windows 경계 미설치");
#endif
}
// 원본 반사점의 미기록8BYTE를 현재 스택에서 복사한다. 원본32비트 스택 주소/배치의 일치는 보장하지 않는다.
// 자기 프로세스 읽기로 C++ 미정값 연산을 피하며 유효 좌표나0을 만들어 넣지 않는다.
void CurrentRicochetScratchBytes(std::span<std::uint8_t> bytes) {
    if (bytes.size()!=8) throw std::invalid_argument("아이스 반사 현재 지역점8BYTE 크기 오류");
#ifdef _WIN32
    std::array<std::uint8_t,8> current;SIZE_T read{};
    if (!ReadProcessMemory(GetCurrentProcess(),current.data(),bytes.data(),bytes.size(),&read) || read!=bytes.size()) throw std::runtime_error("아이스 반사 현재 지역점8BYTE 조회 실패");
#else
    throw std::logic_error("아이스 반사 현재 지역점8BYTE의 Windows 경계 미설치");
#endif
}
}
// 같은 Client의 실제 타입 수/언어/미정 할당을 파일 목록에 제공한다.
SoloMapCatalogEffects MakeSoloMapCatalogClientEffects(Client& client,std::function<std::string()> currentName) {
    if (!currentName) throw std::invalid_argument("맵 목록의 실제 현재 사용자 이름 미연결");
    SoloMapCatalogEffects effects;effects.typeCount=[&client] { return static_cast<std::int32_t>(client.Assets().TypeTable().Types().size()); };
    effects.allocationBytes=CurrentAllocationBytes;effects.userName=std::move(currentName);
    effects.translate=[&client](std::string_view source) { const auto bytes=o::EncodeDisplayText(client.Translate(o::DecodeDisplayText({reinterpret_cast<const std::uint8_t*>(source.data()),source.size()})));return std::string(bytes.begin(),bytes.end()); };return effects;
}
//실제 힙 입력과 게임 시계/화면/카메라·현재 Session의 전체 세계 간헐천 생성을 연결한다.
CampaignMissionStartEffects MakeCampaignMissionStartEffects(Client& client,GameWorld& world,std::function<void()> refreshCommandGump) {
    if (!refreshCommandGump) throw std::invalid_argument("미션 Start의 현재 명령 Gump 조회 미연결");
    CampaignMissionStartEffects effects;
    effects.settingsBytes=[](std::uint32_t,std::span<std::uint8_t> bytes) { CurrentAllocationBytes(bytes); };
    effects.gameSeconds=[&client] { return client.Time().game; };
    effects.refreshSp=[&client] { client.GetRenderer().InvalidateAll();if (client.Menu()) client.Menu()->Refresh(); };
    effects.refreshCommandGump=std::move(refreshCommandGump);
    effects.randomGeysers=[&world] { world.Session().GenerateWorldGeysers(); }; //randGeysers는 전체 부모이며 기본 local 생성 하나로 대신하지 않는다.
    effects.prepareWorld=[&world] { world.Session().BuildSkirmishWorld();world.BuildKeepIslandWorld(); }; // 21차 캠페인도 같은 지점에서 시작 배치를 놓는다. // 12차 스커미시: 계획이 있을 때만 MP 규칙으로 섬을 만든다(일반 미션은 계획이 없어 아무 일도 하지 않는다).
    effects.resetCamera=[&world] { world.ResetCampaignCamera(); };
    effects.unknownAbilityAssertion=[](std::string_view name) { std::clog<<"미션 AI의 원본 능력 이름 진단: "<<name<<'\n'; };
    effects.unknownAbilityLog=[](std::string_view name) { std::clog<<"미등록 미션 AI 능력: "<<name<<'\n'; };
    return effects;
}
// ID의같은DWORD를실제ReadInt에넘기며시간/등록설정은도달할때만읽는다.화면/음향을요구하지않는다.
CampaignSubscriberServices MakeCampaignSubscriberClientServices(Client& client) {
    static_assert(sizeof(std::uint32_t)==4 && sizeof(std::int32_t)==4 && alignof(std::uint32_t)==alignof(std::int32_t)); //원문DWORD폭/대응형의정렬을확인한다.
    static_assert(std::is_same_v<std::make_signed_t<std::uint32_t>,std::int32_t> && std::is_same_v<std::make_unsigned_t<std::int32_t>,std::uint32_t>); //서로대응하는signed/unsigned형에만허용되는같은객체alias다.
    CampaignSubscriberServices result; //이서비스가빌린Client는전체Session보다오래살아야한다.
    result.readRegistered=[&client](auto key,std::uint32_t& value) { return client.Configuration().ReadInt(key,reinterpret_cast<std::int32_t&>(value)); }; //사본없이기존ReadInt가Config.Get복귀뒤현재ID를다시비교한다.
    result.configure=[&client](auto expression) { static_cast<void>(ApplyScriptConfig(expression,client.Configuration())); }; //00441580의기존토큰/Config.Set/변경callback을그대로재사용한다.
    result.clock=[] { return static_cast<std::uint32_t>(std::clock()); }; //GameClock/벽시각이아닌실제CRT clock경계다.
    result.assertion=[](auto line) { std::clog<<"Subscriber 원본 진단 줄: "<<static_cast<std::uint32_t>(line)<<'\n'; };return result;
}
// Player SetAlliance의 실제 채널 수정과004410f0(defaultAiName)의 현재 원본 바이트를 같은 Client에 연결한다.
void BindCampaignAiClientServices(Client& client,CampaignAiServices& ai) {
    ai.names.language=[&client] { return static_cast<std::uint32_t>(client.LanguageNumber()); }; //원본현재언어0/1의이름번역생략관문을공유한다.
    ai.names.translate=[&client](std::string_view source) { const auto bytes=o::EncodeDisplayText(client.Translate(source));return std::string(bytes.begin(),bytes.end()); };
    ai.names.substitute=[&client](std::string_view source) { const auto text=client.Configuration().SubstituteLocal(o::DecodeDisplayText({reinterpret_cast<const std::uint8_t*>(source.data()),source.size()}));const auto bytes=o::EncodeDisplayText(text);return std::string(bytes.begin(),bytes.end()); }; //같은현재설정치환과원본좁은문자열을사용한다.
    // 원본 Clear는 채널 BYTE만 지우고 Add는 현재 자기 subscriber의 자연 -1 반환까지 수행한다.
    ai.participation.clearChat=[&client](std::uint32_t channel) { client.ChatChannels().Clear(channel); };
    ai.participation.addChat=[&client](std::uint32_t subscriber,std::string_view name,std::uint32_t channel) {
        static_cast<void>(client.ChatChannels().AddToChannel(subscriber,name,channel));
    };
    // 11차 난이도: 옵션 메뉴가 저장한 difficulty 설정을 AI 생성 시점마다 읽는다. 값이 없으면 0이라 보통이다.
    ai.skirmishPlayers=[&client]()->std::uint32_t { // 12차: 스커미시 실행 중이면 사람 1명+AI 수다.
        auto& config=client.Configuration();
        return config.GetInt("skirmishRun")!=0 ? 1U+static_cast<std::uint32_t>(std::clamp(config.GetInt("skirmishAiCount"),1,7)) : 0U;
    };
    // 아군 정책은 스커미시의 AI별 설정 대신 해금 검사를 거친 메인 Options만 읽는다.
    ai.friendlyDifficulty=[&client] { auto& config=client.Configuration();return AvailableDifficultyValue(static_cast<std::uint32_t>(config.GetInt(std::string(o::kDifficultyConfigKey))),ReadDifficultyUnlocks(config)); };
    ai.difficulty=[&client](std::uint32_t owner,bool enemy)->std::uint32_t {
        auto& config=client.Configuration();
        if (config.GetInt("skirmishRun")!=0 && owner>=2 && owner<=8) return AvailableDifficultyValue(static_cast<std::uint32_t>(config.GetInt("skirmishAi"+std::to_string(owner)+"Diff")),ReadDifficultyUnlocks(config)); // 스커미시는 동맹을 포함해 AI별 해금된 난이도를 쓴다.
        return enemy ? AvailableDifficultyValue(static_cast<std::uint32_t>(config.GetInt(std::string(o::kDifficultyConfigKey))),ReadDifficultyUnlocks(config)) : 0U; // 일반 게임의 옵션 난이도는 적 AI에만 쓴다.
    };
    // 현재 언어 Config/치환 결과를 표시 BYTE로 바꾸고 확장 이름만 Player 이름32BYTE의 NUL 자리를 확보한다.
    ai.defaultName=[&client] {
        const auto bytes=o::EncodeDisplayText(client.Configuration().PathSpec("defaultAiName")); // 현재 언어 교체/설정 변경을 반영한 실제 좁은 바이트다.
        const std::string name(bytes.begin(),bytes.end()); // Player+0xc에서 subscriber+0x2c 직전까지 이름과 NUL을 보관한다.
        return HasExtendedDisplayText(name) ? FilterDisplayText(name,{},31) : name; // 기존 CP1252 복사는 보존하며 확장 토큰을 잘라 다음 필드를 덮지 않는다.
    };
}
// 같은 번역 원문은 다음 번역 조회까지 유지하며 서식 결과는 Client 공유 고리에 둔다.
o::EditorPlayersHooks MakeEditorPlayerClientHooks(Client& client) {
    o::EditorPlayersHooks hooks;auto translated=std::make_shared<std::vector<std::uint8_t>>(); // 첫 Human 복사가 끝난 뒤에만 다음 번역이 같은 버퍼를 재사용한다.
    hooks.translate=[&client,translated](auto key)->std::span<const std::uint8_t> { *translated=o::EncodeDisplayText(client.Translate(key));translated->push_back(0);return *translated; };
    hooks.format=[owner=client.StaticStrings()](auto reservation,auto pattern,auto value) { return owner->FormatInteger(reservation,pattern,value); }; // Source와 output의 별도 Native 수명을 유지한다.
    return hooks;
}
// 원본 time32/번역/설정/음향/입력을 동일 클라이언트의 저장소와 장치에 연결한다.
// State7/13이 호출하는 장치는 사용 시점의 같은 Client 전역/Config/Gump를 조회한다.
void BindCampaignLoginStateClientServices(Client& client,RawButtonControls& controls,CampaignLoginServices& login) {
    if (client.Edition()!=o::OriginalEdition::Patch1078) return; //10.72의 기존 어댑터를10.78 State 몸체로 덮지 않는다. 장치를 연결할 때 자산/창을 먼저 요구하지 않는다.
    login.metaBattleDescription=[&client](auto,auto packet) { ReceiveNativeMetaBattleDescription(*client.ChallengeGlobals(),packet,MakeClientMetaBattleDescriptionHooks(client)); }; //CS 비영 관문은 같은 공통 State 등록에 둔다.
    login.metaBattleOptions=[&client,&controls](auto,auto packet) { NativeMetaBattleOptionsHooks receive;receive.owner=[&client] { return client.GameplayGlobals()->player.battleOwner; };receive.log=[&client](auto text) { client.WriteDiagnosticLog(9,text); };receive.guySound=[&client] { client.WorldAudio().Sounds().PlayByName("guy.wav",0,0,0,0,0); };receive.refreshInfo=[&client,&controls] { if (!controls.Menus()) throw std::logic_error("일반67h의 현재 NSInfo 메뉴 장치 미설치");controls.Menus()->RefreshMetaNsInfo(*client.NsInfoGlobals()); };ReceiveNativeMetaBattleOptions(*client.ChallengeGlobals(),packet,receive); }; //현재 CS 존재 관문은 상위 공통 State 부모에 남긴다.
    login.initializeRenderer=[&client] { client.InitializeNativeRendererView(); };
    login.reconnectUi=[&controls] { controls.RecreateUberRoot(); }; //입력/수신에서 선택된 때만 현재 실제 HUD를 원문 순서로 다시 만든다.
    login.uiMode=[&client,&controls](auto mode) { static_cast<void>(controls.NotifyHudMode(client.LocalStateGlobals()->HudModeCommand(),mode)); }; // 현재 명령·현재 mode·둘째0·숨김 포함1의 실제 캡처/modal/루트 분배다.
    login.battlePalette=[&client] { const auto name=client.Configuration().PathSpec("battlePal");client.ChangeFortPalette({reinterpret_cast<const std::uint8_t*>(name.c_str()),name.size()+1}); }; // 최초 서비스 생성 시의 경로를 캐시하지 않고 NUL을 포함해 기존 전체 부모에 전달한다.
    login.closeProgress=[&controls] { if (!controls.Menus()) throw std::logic_error("로그인 진행 안내의 실제 메뉴 미설치");controls.Menus()->CloseMissionLoading(); }; // 원문처럼 Kill/현재 serial0이며 실제 소멸은 일반 Gump 정리까지 유지한다.
    login.progress=[&client](auto kind,auto remaining) { if (!client.Menu()) throw std::logic_error("현재 로그인 안내의 실제 UberGump 미연결");client.Menu()->ShowLoginProgress(kind,remaining); }; // 생성 시 메뉴/창을 요구하지 않고 원문 진행 안내 시점에 현재 부모를 조회한다.
    login.creatingIslands=[&client] { if (!client.Menu()) throw std::logic_error("중앙섬 생성 안내의 현재 UberGump 미설치");const auto text=o::EncodeDisplayText(client.Translate("Creating Islands."));static_cast<void>(client.Menu()->ShowLoginWaiting({reinterpret_cast<const char*>(text.data()),text.size()})); }; // 일반 전투72h도 미션 전용 설정에 의존하지 않고 같은 실제 transient 창을 갱신한다.
    login.translate=[&client](auto key) { const auto bytes=o::EncodeDisplayText(client.Translate(key));return std::string(bytes.begin(),bytes.end()); }; // 번역 출력은 파일명용 원본 부호화와 섞지 않는다.
    login.frameWallSeconds=[&client] { return client.Time().wall; }; // 원본0055b4d8과 같은 프레임 시각이며 새 wall 효과를 수행하지 않는다.
    login.frameLoginTimer=true; // 실제 Client의 타이머는 수신 폴링이 아닌 입력/연결 감시 뒤439ae3에서 한 번 실행한다.
    login.showTimerProgress=[&client](auto text) { if (!client.Menu()) throw std::logic_error("일반 대기 안내의 실제 UberGump 미연결");return client.Menu()->ShowLoginWaiting(text); };
    login.closeTimerProgress=[&client,&controls] { if (!controls.Menus()) throw std::logic_error("일반 대기 안내의 실제 메뉴 미설치");controls.Menus()->CloseHtmlSerial(client.LocalStateGlobals()->LoginProgressSerial()); };
    login.reconnectFile=MakeSavedStateFileWriteHooks(client); // 실제 open은 writer의 현재 관문/진단 뒤에만 수행한다.
    login.selectReconnectFort=[&client] { if (!client.Menu()) throw std::logic_error("복구 Fort 이름 선택의 실제 UberGump 미설치");client.Menu()->SelectReconnectFortForState(); }; //00460980의 현재 이름/manager 부모이며 파일Reload로 대신하지 않는다.
    login.clearStatus=[&controls](auto kind,auto player,auto parameter) { if (!controls.Warnings()) throw std::logic_error("서버 인수의 실제 MessageBoard 미설치");controls.Warnings()->Remove(kind,player,parameter); }; // 같은 종류/Player/parameter의 표시0이며 새 안내를 만들지 않는다.
}
// 현재 Native 요청을 Init 캡처로 되돌리지 않으며 실제 분모/시각/출처와 제목 물리만 선택 위치에서 바꾼다.
void PrepareCampaignMissionStarting(Client& client,MissionFortLoadRequest& request) {
    auto state=client.LocalStateGlobals()->State();if (client.Edition()!=o::OriginalEdition::Patch1078 || request.consumed || request.starting || request.zone.size()!=86 || state.next[0]!=7 || state.next[32]!=1 || request.next[32]!=1) throw std::logic_error("실제 State7 현재 요청/Zone/새 앞단 계약 오류"); // 창/자산 초기화와 무관한 판본 조회를 사용하며 실제 자료를 앞당겨 요구하지 않는다.
    state.current=state.next;state.next[0]=0;CaptureCampaignMissionStarting(client,request);
}
// 최초144BYTE 복사는 부모에 남기고 실제 현재 요청/기본 분모와 지역 값만 취급한다.
void CaptureCampaignMissionStarting(Client& client,MissionFortLoadRequest& request) {
    const auto state=client.LocalStateGlobals()->State();if (client.Edition()!=o::OriginalEdition::Patch1078 || request.consumed || request.starting || request.zone.size()!=86 || state.current[0]!=7 || state.current[32]!=1 || request.next[32]!=1) throw std::logic_error("실제 현재7/Zone/미캡처 앞단 계약 오류");
    client.GameplayGlobals()->Camera().SelectDenominator(0,client.KencloudGlobals()->WorldRedraw());
    auto& local=*client.LocalStateGlobals();auto& title=reinterpret_cast<std::uint8_t&>(client.HtmlWindowGlobals()->text.background[0]);request.starting=o::CaptureLocalMissionStarting(state.current,local.ZonePending(),title,local.GameTicks(),local.SourceType());
}
// 정리 중 파괴되는 Session을 부모로 쓰지 않고 같은 Client/표면/State 수명을 끝까지 보유한다.
void RunCampaignMissionStarting(Client& client,const std::function<void()>& body,const std::function<void(std::span<const std::uint8_t>,std::uint32_t)>& connect) {
    const auto storage=client.SurfaceStorage();if (client.Edition()!=o::OriginalEdition::Patch1078 || !storage || !body || !connect) throw std::logic_error("실제 미션 부모의 판본/장기 표면/몸체/접속 장치 계약 오류");
    auto& local=*client.LocalStateGlobals();auto& game=*client.GameplayGlobals();o::LocalMissionStateHooks hooks;hooks.logState=[](auto value) { std::clog<<"State "<<value<<'\n'; };hooks.wallSeconds=[&client] { return client.WallSeconds(); };hooks.connectServer=connect; // 원문8의 접속은 몸체가 설치한 현재 World를 호출 순간에 다시 조회한다.
    hooks.progress=[&client](auto kind,auto remaining) { if (!client.Menu()) throw std::logic_error("State7/즉시8의 현재 로그인 안내 부모 미설치");client.Menu()->ShowLoginProgress(kind,remaining); }; // 일반 LAN은 missionPost0이므로 Session 교체 뒤 같은 즉시8에서도 실제 공통 안내를 표시한다.
    hooks.invalidState=[](auto value) { throw std::logic_error("미션 부모의 선택된 다른 Native 상태 미연결:"+std::to_string(value)); };
    o::RawLocalMissionState parent(client.Edition(),local.State(),o::LocalMissionStateGlobals{game.Server(),game.Boss(),storage->ownerMode.battle,game.world.missionPost,local.SavedGame(),storage->links.mission,local.Simulconnect(),storage->ownerMode.challenge,game.player,local.ZonePending(),local.GameTicks(),local.SourceType(),local.CdPresent(),local.Blocks()[2][33],local.MetaRefresh(),local.MetaRebuild(),reinterpret_cast<std::uint8_t&>(client.HtmlWindowGlobals()->text.background[0]),local.BattleByte(),local.ConnectEnd(),local.ActivityEnd(),client.Time().game,client.Time().wall},std::move(hooks));parent.PollStarting(body);
}
// 실제 Client의 장기 소유자/입력/음향과 UI를 같은 Session 서비스에 조립한다.
RawCampaignSessionServices MakeCampaignClientServices(Client& client,RawButtonControls& controls,CampaignClientUi ui) {
    if (!ui.refreshWindowTitle || !ui.tell || !ui.removeMessage)
        throw std::invalid_argument("실제 캠페인 클라이언트 UI 경계 누락");
    auto& audio=client.WorldAudio(); // noAudio도 같은 실제 이름표/비활성 재생 계층을 사용한다.
    auto& player=audio.Sounds(); // 반환한 콜백이 빌리는 장기 실제 SoundPlayer다.
    RawCampaignSessionServices services; // 게임 규칙 경계는 실제 세션의 명시 누락 판정을 유지한다.
    services.cameraCommit=[&client](const CampaignCameraCommitContext&) { if (!client.Menu()) throw std::logic_error("즉시 카메라의 실제 UberGump 미설치");client.Menu()->CommitCameraNow(); }; //같은 Session/Client owner의497960 전체를 호출하며 명시 독립 장치로 우회하지 않는다.
    services.cameraScreenSize=[&client] { return ScreenPoint{client.GetScreen().Width(),client.GetScreen().Height()}; }; // 수신 직전의 같은 논리 Screen을 읽으며 FSR 출력 픽셀이나 도킹 영역을 사용하지 않는다.
    services.developerQueue=[&client](auto code,auto first,auto second) { client.Input().PushCommand(code,std::bit_cast<std::int32_t>(first),std::bit_cast<std::int32_t>(second)); }; // 같은 원문 명령 정규화/큐 용량/소비 순서를 유지한다.
    services.developerHighlight=[&client](float x,float y) { client.HighlightDeveloperPoint(x,y); }; // 같은 현재 Screen/카메라/파일 팔레트를 지연 조회한다.
    services.buildReplay=client.DiagnosticGlobals().buildReplay;services.developerSelectObject=[&client](auto sid) { if (!client.Menu()) throw std::logic_error("재생 선택의 실제 UberGump 미설치");client.Menu()->SelectBuildReplayObject(sid); }; // 직접 Select의force0/activate1 부모를 사용한다.
    services.developerRecordLabel=[&client](auto label) { RecordDeveloperBuildLabel(client,label); }; // 같은 실제 기록 stream과 현재 실패점/배치 시각을 사용한다.
    services.developerQueryDirectDraw=[&client] { QueryDeveloperDirectDraw([&client](auto text) { client.WriteDiagnosticLog(29,text); }); }; // 드라이버 열거의 실제 NULL 반환과 현재 시스템 버전만 읽는다.
    services.developerHeapTrace=[&client](auto enabled) { client.DiagnosticGlobals().heapTrace=enabled; }; // 현재 Client의 원문 플래그만 바꾸며 Frame 이후 소비 위치를 유지한다.
    services.developerTraceObject=[&client](auto sid) { client.TraceObject(sid); }; // F7/선택 trace와 같은44dab0 전체 몸체를 사용한다.
    services.requestFortEdit=[&client] { if (!client.Menu()) throw std::logic_error("신전 이탈의 실제 Uber/Fort 상태 부모 미연결");client.Menu()->RequestFortEditState(); }; // 일반 입력 c2와 동일한 즉시004b3560 부모를 사용한다.
    services.mapView=[&controls] { return controls.MapViewRect(); }; //초기 Reset 전에도 현재 도킹의 같은005ca9cc 영역을 사용한다.
    services.chatGlobals=client.ChatWindowGlobals();services.chatReceive=std::move(ui.receiveChat); // 수신 마스크/무시 상태와 실제 UI는 같은 Client/현재 게임을 빌린다.
    services.nsInfoGlobals=client.NsInfoGlobals(); // 신전/Descend/State 요청이 옵션과 같은 현재 서버 선택을 빌린다.
    services.challengeGlobals=client.ChallengeGlobals(); // 같은 CS owner를 World/Session에 대여하며 NULL을 생성으로 바꾸지 않는다.
    services.subscriberGlobals=client.SubscriberGlobals(); // Init/Chat/모든 Session이 같은 두 DWORD를 수명째 빌린다.
    services.playerRecords=client.PlayerRecords(); // 실제 Player/factory를 Client 수명에 소유하고 Session 대여 중 재할당하지 않는다.
    services.connectionRegistry=client.ConnectionGlobals(); //실제 로컬 연결도 State 정리와 같은 장기22/32칸을 사용한다.
    services.htmlWindowGlobals=client.HtmlWindowGlobals(); //같은 Client HTML 배경 첫BYTE를 로컬 State7 시작과 공유한다.
    services.spGlobals=client.SpGlobals(); // 공통004391ed에서 구성한 같은 SP/추적 전역을 재초기화 없이 빌린다.
    services.coreDataGlobals=client.CoreDataGlobals(); // 원문 Core 선택/캐시·Login 패킷·Chat이 같은 장기 슬롯을 직접 사용한다.
    services.gameplayGlobals=client.GameplayGlobals(); // 초기 HUD와 같은 실제 현재 Player/커서/검색/미션 전역이다.
    services.kencloudGlobals=client.KencloudGlobals(); // 섬/지역 도장이 같은 실제0059a8b0에 월드 다시 그리기를 요청한다.
    services.processKernel=&client.GetKernel(); // 모든 실제 Form/경로/Regular와 번개가 같은 원문 전역 Kernel을 사용한다.
    services.surfaceStorage=client.SurfaceStorage(); // 현재 Core의 Pool/해시/TYPE/spot을 같은 실제 Client 물리에 연결한다.
    if (services.surfaceStorage->UsesNativeTransmissionDevices()) { services.constructionGlobals=client.ConstructionGlobals();services.constructionGlobals->Bind(services.surfaceStorage,services.gameplayGlobals,services.buildReplay); } // 결합은 기존 상태/Player/World를 재초기화하지 않는다.
    services.surfaceStorage->Processes().BindDevices(client.ProcessKernelOwner(),client.FrameClockOwner()); // 이미 pin한 같은 실제 장치만 확인하며 현재 시각을 복사하지 않는다.
    services.colorSortInput=client.ColorSortInput(); // 실제 Client의 같은 고정 초기입력 소유자를 반드시 전달한다.
    services.ownerColorTables=client.ColorSortInput()->OwnerTables(); // 모든 표시/건설 캡처가 같은 현재 owner 표를 빌린다.
    services.screenPalette=[&client] { return client.GetScreen().Palette(); }; // Screen 재생성 뒤에도 그때의 현재 팔레트를 조회한다.
    services.randomGlobals=client.RandomGlobals(); // Session교체/Subscriber/파편/Seed/지형이같은Client의실제CRT를사용한다.
    services.localStateGlobals=client.LocalStateGlobals(); // 메뉴/Editor에서 사용한 같은 State와00544d58 기한을 로그인도 직접 빌린다.
    services.connectionActivityGlobals=client.ConnectionActivityGlobals(); // Login/Editor가 같은 실제22프레임/22벽시각과 Zone 간극을 빌린다.
    services.connectionFrameNumber=[&client] { return static_cast<std::uint32_t>(client.Time().number); }; // 프레임을 생성 시 캡처하지 않고 실제Receive의 원문 시점에 하위DWORD를 읽는다.
    services.removeConnectionStatus=[remove=ui.removeMessage](std::uint32_t kind,std::uint32_t player) { remove(static_cast<std::int32_t>(kind),static_cast<std::int32_t>(player),0); }; // 아래 섬 warningEvent의 move 전에 실제 WarningMessages.Remove 장치를 소유 복사한다.
    services.fortTechnologyUi=[&client] { RefreshClientChatRankPrefix(client,client.Assets(),*client.SurfaceStorage()); }; // 같은 실제 Chat/Core/아이콘을 기존 Fort Technology 부모의0042f540 위치에서 갱신한다.
    services.editorPlayerUi=MakeEditorPlayerClientHooks(client); // 실제 기존 Editor 설치가 요구할 번역/공유 고리 장치다.
    services.templateStateBytes=CurrentAllocationBytes; // 원본이 쓰지 않는 State 바이트를 임의0 대신 현재 호스트 할당 입력에서 받는다.
    // 실제 커서 비용과 같은 Gump 트리/게임 시계에 Cast/Drop 금액 표시를 붙인다.
    services.carrierDropPopup=[&controls](std::int32_t cost,std::int32_t x,std::int32_t y,std::uint32_t reference) { auto* menus=controls.Menus();if (!menus) throw std::logic_error("Cast/Drop 비용표시 실제Gump미설치");menus->ShowSp(cost,x,y,reference); };
    services.ai.allocationBytes=CurrentAllocationBytes; // 실제 AI 생성자가 보존하는 바이트의 현재 힙 입력이다.
    services.ai.bridgeScratchBytes=CurrentBridgeScratchBytes; //검색의실제caller초기8BYTE는힙할당입력과별도로공급한다.
    services.ai.blockingGumpOpen=[&controls] { return controls.BlockingGumpOpen(); }; // 데모 로컬 준비가 같은 실제 Gump 직계 목록을 읽는다.
    services.ai.assertion=[](std::string_view text) { std::clog<<"AI 원본 진단: "<<text<<'\n'; }; // 원본 진단 후 계속하는 경계를 기존 장치 로그로 전달한다.
    services.production.allocationBytes=CurrentAllocationBytes; // Deck 생성자도 초기화하는 5DWORD 이외의 입력을 보존한다.
    services.production.effects.configInt=[&client](std::string_view key) {
        std::int32_t value{};client.Configuration().ReadInt(key,value);return value;
    };
    services.production.effects.modeAssertion=[] { std::clog<<"생산 재계산 원본 진단: inFortMode || inBattleMode\n"; };
    // 원본 _time32의 지원 범위만 허용한다. 날짜를 DWORD로 감아 다른 난수 시드로 바꾸지 않는다.
    services.unixSeconds=ClientCurrentUnixSeconds; // 공통 시작과 같은 실제 time32 장치를 매 원문 선택 위치에서 호출한다.
    services.subscriber=MakeCampaignSubscriberClientServices(client); //실제Subscriber의같은등록Config/clock/진단을빌린다.정상ID는선택하지않는다.
    auto you=std::make_shared<std::vector<std::uint8_t>>(); // 원본 부모가 NUL까지 복사하는 동안 유지할 번역 바이트다.
    // 번역은 요청 시 다시 조회한다. 설치 사이에 바뀐 언어를 이전 문자열로 고정하지 않는다.
    services.install.translateYou=[&client,you]() -> std::span<const std::uint8_t> {
        *you=o::EncodeDisplayText(client.Translate("You"));you->push_back(0);return *you;
    };
    // 원본 strcpy 입력의 첫 NUL까지만 UTF-8 설정 저장소에 넣고 뒤의 물리 바이트는 무시한다.
    services.install.setConfig=[&client](std::string_view key,std::span<const std::uint8_t> bytes) {
        const auto end=std::find(bytes.begin(),bytes.end(),std::uint8_t{}); // 좁은 문자열의 실제 종료 위치다.
        if (end==bytes.end()) throw std::invalid_argument("캠페인 설정 문자열 NUL 누락");
        client.Configuration().Set(key,o::DecodeDisplayText(bytes.first(static_cast<std::size_t>(end-bytes.begin()))));
    };
    services.install.refreshWindowTitle=std::move(ui.refreshWindowTitle); // 월드 설치 중 현재 미션 제목도 갱신한다.
    // 원본 0047d890의 사건을 같은 실제 Gump 트리로 분배한다. 생산 노드 자체의 구현은 별도다.
    services.ownership.refreshProduction=[&controls] { controls.RefreshProduction(); };
    services.editorIslandGreen=[&client] { return client.GetScreen().Colors().basic[2]; }; // 원본 최초 bitmap 분류가 현재 화면의 녹색005acd20을 그대로 읽는다.
    services.assets.postPop.refreshProduction=services.ownership.refreshProduction; // 신전 PostPop도 동일한 사건을 보낸다.
    // Player 부모 통지는 현재 등록표와 대상 가상+28을 직접 사용한다.
    services.playerContent.gump=[&controls](std::uint32_t id) { return controls.RegisteredGump(id); };
    services.gumpNotice=controls.ObjectNotice(); // 같은등록표와기본/메뉴의가상+4가부모삭제를지연Kill로받는다.
    services.playerContent.handle=[&controls](std::uint32_t token,std::uint32_t event,std::uint32_t form,std::uint32_t reason) {
        static_cast<void>(controls.HandleGump(token,event,form,reason));
    };
    // 원본의 철자가 theammode이며 각 요청마다 기본값 1에서 현재 설정을 읽는다.
    services.ownership.themeMode=[&client] {
        std::int32_t value=1; // 설정 누락 시 원본이 유지하는 기본값이다.
        client.Configuration().ReadInt("theammode",value);return std::bit_cast<std::uint32_t>(value);
    };
    services.requestMusic=[&audio](std::string_view name) { audio.RequestMusic(name); }; // 희생 wrapper도 같은 실제 장면 음악 상태를 사용한다.
    services.soundNames=&audio.Names(); // TYPE 소리와 보호막 프로세스가 공유하는 유일한 이름표다.
    // 정지와 무관한 실제 벽시계 및 실제 장치의 재생·정지·재생 여부를 사용한다.
    services.sound=MakeSoundProcessHooks(player,[&client] { return client.WallSeconds(); });
    // 원본 공통 preDestroy의 전역 재생 인자(반복0/음량0/좌우0/우선1/한도0)를 유지한다.
    services.unitLost=[&player](o::Sid) { player.PlayByName("unitLost.wav",0,0,0,1,0); };
    // 내용물 너겟 삭제는 같은 실제 입력 큐와 위치 효과음을 사용한다.
    services.contentLifetime.localNotice=[&client](std::uint32_t command) { client.Input().PushCommand(command,0,0); };
    services.contentLifetime.sound=[&player](float x,float y) { player.PlayNameAt(x,y,"guy.wav",0); };
    services.priest.shield=MakePriestShieldNoticeHooks(player,{}); // 원본 안내 소리의 우선 인자 1을 유지한다.
    // 00493d30은 004a89c0으로 인자 없는 Tell 키를 포맷한다. Xlat으로 섹션 이름을 바꾸지 않는다.
    services.priest.shield.translate=[](std::string_view key) { return std::string(key); };
    services.factoryTell=ui.tell; //Factory 자금/진행 중 안내도같은실제Tell설정/창/게임시계를사용한다.
    services.priestTakenName=[&client](std::uint32_t owner,std::string_view currentName) {
        o::PlayerIdentityRecord record;o::RawPlayerIdentity::Initialize(record,0);
        for (std::size_t byte=0;byte<4;++byte) record[byte]=static_cast<std::uint8_t>(owner>>(8*byte)); //00484480의 owner DWORD만 입력하며 같은 현재 Player/Chat 순서로 조회한다.
        if (!ResolveClientChatIdentity(client,*client.SurfaceStorage(),currentName,record)) return std::string("SOMEONE");
        const auto end=std::find(record.begin()+8,record.begin()+48,std::uint8_t{}); // 원문 이름40BYTE의 NUL까지 읽고 손상 시 호스트 범위 밖을 읽지 않는다.
        if (end==record.begin()+48) throw std::logic_error("포획 안내 Player 이름 NUL 누락");return std::string(record.begin()+8,end);
    }; // 안내 호출 중 현재 Session 이름과 Client의 실제 기록만 빌린다.
    services.newTechnology.name=[&client](auto type) { const auto types=client.Assets().TypeTable().Types();if (type>=types.size()) throw std::out_of_range("기술 획득 이름의 현재 TYPE 범위");return client.Translate(types[type].description); }; //원문49af80의 현재 언어 표시 이름이다.
    services.newTechnology.configure=[&client](auto key,auto value) { client.Configuration().Set(std::string(key),std::string(value)); }; //같은 UTF-8 Config와 실제 변경 통지를 사용한다.
    services.newTechnology.format=[](auto pattern,std::int32_t value) { //원문4a89c0의 지역256BYTE 그림 서식이며 공유 임시 고리로 바꾸지 않는다.
        std::array<char,256> bytes{};const std::string format(pattern);const auto count=std::snprintf(bytes.data(),bytes.size(),format.c_str(),value);
        if (count<0 || static_cast<std::size_t>(count)>=bytes.size()) throw std::out_of_range("기술 획득 그림의 실제 지역256BYTE 서식 범위");return std::string(bytes.data());
    };
    services.newTechnology.tell=ui.tell; //현재 미션과 공통 Tell이 같은 NewTech 섹션/정지 수명을 사용한다.
    services.priest.shield.tell=std::move(ui.tell); // 실제 Tell이 안내 창과 게임 시계 정지를 처리한다.
    services.refreshSp=[&client] { if (client.Menu()) client.Menu()->RefreshStormPower(); }; // 원본43dad0의 같은 실제 예산 serial 재부착이며 금액/Idle/전체 화면을 다시 쓰지 않는다.
    services.hit.general.warningEvent=[remove=std::move(ui.removeMessage)] { remove(12,0,0); }; // 원본 섬 경고는 종류12 삭제 뒤 음향·Tell 순서다.
    services.priest.fallSound=MakePriestFallSound(player); // 사제 낙하의 현재 위치/파일명/반복 없음이다.
    // Vortex PostPop의 TYPE+74 전역 재생은 반복·음량·좌우·우선·한도가 모두 0이다.
    services.assets.postPop.playImpactSound=[&player](std::uint32_t sound) { player.Play(sound,0,0,0,0,0); };
    //4538f0의 중복 워크샾 경고는 채널4의 원본 문구/정수 좌표를 같은 현재 trace 장치에 기록한다. 별도 경고창을 만들지 않는다.
    services.assets.factory.warnDuplicate=[&client](o::Sid,std::int32_t x,std::int32_t y) {
        client.WriteDiagnosticLog(4,"WARNING!  Extra workshop destroyed at ("+std::to_string(x)+","+std::to_string(y)+")\n");
    };
    // 실제 총 명령을 원본 마스크/순서가 복원된 단일 입력 큐에 추가한다.
    services.assets.queueCommand=[&client](std::uint32_t command,std::int32_t first,std::int32_t second) {
        client.Input().PushCommand(command,first,second);
    };
    // Missile ctor/충돌과 Path Step은 실제 위치 한 번 재생에 반복 0·우선 0을 넘긴다.
    services.archer.missile.firingSound=services.archer.missile.impactSound=
        [&player](float x,float y,std::uint32_t sound) { player.PlayOnceAt(x,y,sound,0,0); };
    services.archer.ricochetPointBytes=CurrentRicochetScratchBytes; // 같은 Session의 변위0 반사에 현재 스택 바이트를 공급한다.
    services.motion.path.stepSound=[&player](o::Sid,float x,float y,std::uint32_t sound) {
        player.PlayOnceAt(x,y,sound,0,0);
    };
    // 원본 Player 진단 그룹과 문자열을 실제 프로세스 로그 스트림에 순서대로 출력한다.
    services.player.log=[&client](std::uint32_t group,std::string_view text) { client.WriteDiagnosticLog(std::bit_cast<std::int32_t>(group),text); }; // 같은 Client 필터/들여쓰기/실제FILE 수명을 기존 Player·AI 로그에도 사용한다.
    auto constructionDevices=MakeClientConstructionDevices(client); //독립 typed 서비스도 Native와 같은 실제 설정/시계/표시/진단 몸체를 사용한다.
    services.construction.configInt=std::move(constructionDevices.configInt);services.construction.wallSeconds=std::move(constructionDevices.wallSeconds);
    services.construction.refresh=std::move(constructionDevices.refresh);services.construction.negativeQuantity=std::move(constructionDevices.negativeQuantity);services.construction.boundsAssertion=std::move(constructionDevices.boundsAssertion); //비용/Tell은 기존 서비스의 실제 UI 대여 계약을 보존한다.
    BindCampaignAiClientServices(client,services.ai); // 장치 없는 검사와 실제 GUI 월드가 동일한 장기 Client 경계를 사용한다.
    CampaignLoginServices login; //실제Client의현재설정/시계/표시를원본로컬로그인에연결한다.
    login.requestPhase=&audio.ResultState(); //Login Timer/State3/SceneMusic이 같은005c85ac 결과 DWORD를 빌린다. 새 결과0을 만들어 덮지 않는다.
    BindCampaignLoginStateClientServices(client,controls,login); // 같은 실제 장치를 State7 앞단과 State13 모두에 공급하며10.72의 기존 어댑터를 구별한다.
    login.configInt=[&client](std::string_view key,std::int32_t fallback) { if (key=="gameServerPort") return std::bit_cast<std::int32_t>(client.GameplayGlobals()->GameServerPort());client.Configuration().ReadInt(key,fallback);return fallback; }; //일반 Zone/listener/Serve도 메타와 같은005318e8을 읽고 다른 설정의 기존 계약은 유지한다.
    login.wallSeconds=[&client] { return client.WallSeconds(); };login.clock=[] { return static_cast<std::uint32_t>(std::clock()); };
    login.gameSeconds=[&client] { return client.GameSeconds(); }; // 서버 시간 응답은 요청 처리 순간의 같은 실제 보정/정지 시계를 읽는다.
    login.refresh=[&client] { client.GetRenderer().InvalidateAll(); };
    login.initializeChat=[&client] { InitializeClientChatManager(client); }; // 현재 Core/manager·명령표·Config를 실제 원문 수명으로 재구성한다.
    login.removeChat=[&client](auto subscriber,auto mask) { client.ChatChannels().RemoveFromChannel(subscriber,mask); }; // 일반2bh의실제이탈채널만제거하고이름/다른채널을남긴다.
    login.playerUiBusy=[&client,&controls] { if (client.Edition()!=o::OriginalEdition::Patch1078) return controls.Menus() && controls.Menus()->HasMenus();if (!client.SurfaceStorage()->ownerMode.battle || client.GameplayGlobals()->world.missionPost || client.LocalStateGlobals()->ScriptBreak()) return false;return client.GameplayGlobals()->RequireSession().BattleFinished(); }; // 패치는 원문449200 종료 관문을 사용하고 CD는 기존 어댑터를 유지한다. 역사적 필드명으로 동작을 추측하지 않는다.
    login.playerNotice=[&client](std::uint32_t kind,std::uint32_t owner,std::uint32_t value) { std::clog<<"Player UI "<<kind<<' '<<owner<<' '<<value<<'\n';client.GetRenderer().InvalidateAll(); };
    services.recoverySession=client.LanRecovery().NewSession();if(services.recoverySession)login.reconnectFile=services.recoverySession->Hooks(client); // Client 없는 독립/구판은 원래 factory를 유지한다.
    login.log=[](std::string_view text) { std::clog<<text; };services.reconnectFile=login.reconnectFile;services.localLogin=std::move(login); //이미 구성한 같은 파일 장치를 메타의 비로그인 Session에도 보존하며 새 FILE을 열지 않는다.
    services.localLogin->queueAlliance=[&client](auto packed) { const auto value=std::bit_cast<std::int32_t>(packed);client.Input().PushCommand(0x02000122U,value,value); };
    services.localLogin->status=[&controls](auto kind,auto owner,auto parameter) { auto* messages=controls.Warnings();if (!messages) throw std::logic_error("일반 전투의 실제 MessageBoard 미연결");messages->BattleStatus(static_cast<std::int32_t>(kind),static_cast<std::int32_t>(owner),static_cast<std::int32_t>(parameter)); };
    services.localLogin->abortBattle=[&client] { auto& local=*client.LocalStateGlobals();auto& game=*client.GameplayGlobals();auto& surface=*client.SurfaceStorage();PrepareBattleAbortState({local.State(),local.AbortPending(),client.WorldAudio().ResultState(),game.world.missionPost,game.world.editor,surface.ownerMode.challenge,surface.ownerMode.battle},[&client] { static_cast<void>(DeleteSavedStateFile(client.GameDirectory(),client.StaticStrings()->FileNames(),client.UserSavedStateFile())); }); };
    return services;
}
}
