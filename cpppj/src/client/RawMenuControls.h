// 실제 Client Gump 트리에서 원본 메뉴·장식·제목·Slider와 StyleText를 함께 소유한다.
#pragma once
#include "client/Gump.h"
#include "client/RawKnowledgeMenu.h" //기존지식카드와명시Storm/World선택을같은공통트리에붙인다.
#include "client/MenuGumpControls.h"
#include "client/MenuGumpWidgets.h"
#include "client/MenuGumpInput.h"
#include "client/MenuGumpDraw.h"
#include "client/StoneButtonGump.h"
#include "client/QuickHelpControl.h"
#include "client/QuickHelpHtml.h"
#include "client/QuickHelpList.h" //같은 전용 Help의 실제 HTML 스트림/지역 BaseFile 출력 부모다.
#include "o/GumpFormHost.h"
#include "platform/Json.h" // MCP 창·메뉴 조회 결과다.
#include <memory>
#include <span>
#include <filesystem>

namespace netstorm::o { class ConfigInterface; } // 내장 설명도 현재 Client의 같은 설정 등록부를 빌린다.
// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 RawMenuExternalGumps, RawMenuTree, RawMenuHooks 등 형식이 있다.
namespace netstorm::client {
class GameAssets; // 메인 메뉴 지식 창의 유닛 에너지 정의를 제공한다.
class RawCampaignSession; // 현재 지식 창도 같은 세션의 실제 기술/제외/생산 상태를 빌린다.
class RawImage;class MetaImageGump;struct MetaImageGumpNode; // 같은 공통 트리의 전용 동적 Image 파생이다.
class MetaImageList;struct MetaImageListNode; // 실제21개 후보의 목록 파생과 같은 공통 저장소다.
struct RawNsInfoContext; // 전체 NSInfo 생성의 실제 Client 전역과 문자열 수명이다.
struct ProductionHintState; //생산/메타 안내가 같은 종류/팔레트/마지막 serial 전역을 빌린다.
struct NativeMetaDisplayHooks;struct ClientNsInfoGlobals; //메타 표시도 같은 Gump/NSInfo 공용 장치를 빌린다.
struct NativeMetaSceneHooks; //전체원격존장면도기존한줄TextGump/serial/객체부착을공유한다.
struct NativeMetaParticipantCreateHooks; //참가자 이름표는 일반Text와 다른 실제d8 titleWidgets를 사용한다.
struct NativeMetaObjectInputHooks; //메타+ac도 같은 controlled 생성/제목/행/객체 부착 장치를 빌린다.
struct RawTextEntryContext;class RawTextEntryControls; // 같은 실제 편집 버퍼/Console 조립 계층이다.
struct RawChatWindowContext;class ChatWindow;class HudChatGeometry; // 전체 Chat 공장과 같은 실제 자식 기하다.
struct RawHtmlWindowContext;class HtmlWindowGump; // 실제 HTML 부모의 전역/본문·수명 처리기다.
struct SaveFortNameDialogContext;struct SaveFortNameDialogNode; // 원본 이름 입력 부모와 같은 편집 작업본 장치다.
struct RawMovieContext;class RawMovieControls; // 실제 영상의 singleton/공통 수명 조립이다.
struct RawBackgroundGifContext;class RawBackgroundGifControls; // 새 Uber의 실제 BackgroundGif 자식이다.
struct EditorIslandWindowContext;struct EditorIslandWindowNode; // 실제 섬 추가 창의 현재 필드와 Session 대여다.
struct MapListWindowContext; // 커스텀 맵 목록 창이 빌리는 행과 동작이다.
struct MultiplayerOptionsWindowContext;struct MultiplayerOptionsWindowNode; // 일반 State6의 실제 옵션 창과 현재 이름/입력 큐 장치다.
// 같은 수집/정렬/클립 안에서 생산 패널의 원본 파생 Draw를 호출한다.
struct RawMenuExternalGumps {
    std::function<TextGumpNode*(std::uint32_t)> text; // 같은 TextGump/StyleText가 읽는 외부 텍스트 노드다.
    std::function<bool(std::uint32_t)> owns; // 공통 등록표의 현재 생산 노드인지 판정한다.
    std::function<void(std::uint32_t,GumpPixelTarget&,GumpGlyphColorState&,GumpBackgroundDraw&)> draw; // 현재 실제 픽셀/색/배경 문맥이다.
};
// 돌 버튼이 이미 사용하는 단일 트리의 실제 처리기다. 원본 상태/등록표 사본을 생성하지 않는다.
struct RawMenuTree {
    GumpCreateState& create; // 공통 등록표와 루트다.
    GumpLifetimeState& life; // 같은 overlay/idle/삭제 목록이다.
    const GumpCreate& factory; // 같은 노드를 등록하는 실제 기본 생성자다.
    const GumpCollection& collection; // 공통 위치/경계/수집이다.
    const GumpTree& tree; // 공통 부착/분리 처리기다.
    const GumpLifetime& lifetime; // 공통 자식 우선 수명이다.
    const GumpEvents& events; // 공통 재귀 통지다.
    const GumpInput& input; // 공통 focus/overlay 입력이다.
    const StoneButtonGump& stones; // Slider 화살표의 원본 돌 버튼 생성자다.
    std::function<GumpBackgroundNode*(std::uint32_t)> background; // 공통 돌 버튼이 소유한 배경을 조회한다.
    std::function<std::uint32_t()> token; // 공통 단조 증가 호스트 식별값을 확보한다.
    std::function<GumpCreateNode*(std::uint32_t)> node; // 모든 파생 종류의 동일 기본 노드다.
    std::function<void(std::uint32_t,float,float,std::uint32_t,std::uint32_t)> attach; // 현재 파생 가상 부착이다.
    std::function<void()> changed; // 같은 Client의 표시 변경을 요청한다.
    std::function<void(std::uint32_t,bool)> baseRedraw; //같은 기본 Gump의 실제 token/인수를 전달한다. 파생 Redraw의 가상 분배는 호출자가 유지한다.
    std::function<void(ScreenRect,std::uint32_t)> invalidate; //원문 파생이 이미 계산한 사각형/flags를 현재 Renderer에 전달한다.
    void Invalidate(ScreenRect rect,std::uint32_t flags) const { if (invalidate) invalidate(rect,flags);else changed(); } //장치 없는 독립 표시에서는 기존 변경 요청을 유지한다.
    void RedrawBase(std::uint32_t nodeToken,bool erase) const { if (baseRedraw) baseRedraw(nodeToken,erase);else changed(); } //기본 요청 장치가 없는 독립 표시에서는 기존 변경 통지를 유지한다.
};
// 게임 명령/설정/음향/커서는 현재 Client가 공급한다. 메뉴 입력은 원본 토큰과 전체 DWORD를 보존한다.
struct RawMenuHooks {
    std::function<void(std::uint32_t,std::uint32_t,std::uint32_t)> command; // command,등록ID,인자다.
    std::function<void(std::string_view,std::int32_t&)> readInt; // 현재 Menu 색 설정 조회다.
    std::function<void(std::string_view)> sound; // 원본 openGump/openSubGump 음향이다.
    std::function<InputEvent(std::uint32_t)> poll; // 실제 현재 마우스 폴링이다.
    std::function<void(std::uint32_t)> cursor; // 실제 커서 리소스 선택이다.
    std::function<o::GumpFormHost&()> objectForms; // 매Form효과에서현재Session의같은호스트를조회한다. 메뉴보다먼저Session을반납하지않는다.
    std::function<double()> gameSeconds; // 비용 표시의0055b4d0 현재 게임 시각이다. 벽시계와 구별한다.
    std::function<double()> wallSeconds; //메타 객체 안내의4초 만료도 현재 Client 벽시계를 사용한다.
    std::function<std::string(std::string_view)> translate; //공통 안내 wrapper가 필요로 하는 원문 번역/표시 바이트다.
};
// 전용 Help가 읽는 현재 Client 경계다. 창/파서/다중 줄/그림은 같은 실제 Gump 처리기를 사용한다.
struct RawHelpHooks {
    HtmlTextParserGlobals* globals{}; // Tell과 같은 원본 단락 억제 전역이다.
    HtmlTextParserHooks html; // 같은 Config 조건/명령/그림 효과이며 링크만 창의 소유 영역에 연결한다.
    std::function<std::string(std::string_view)> translate,config,substitute; // 현재 언어/파일 설정과 원본 바이트 치환이다.
    std::function<std::optional<std::string>(std::string_view)> load; // 현재 VFS 파일의 바이트와 실패를 구별한다.
    std::function<std::string(std::uint32_t)> text,typeName,description; // 실제 호스트 문자열/현재 TYPE 이름·설명이다.
    std::function<std::optional<std::string>()> helpWord; // 0054db38 현재 캐시(NULL과 빈 문자열 구별)이며 특수 토큰 61000002가 해석 시점에 읽는다. 비어 있으면 기존 번역 "Help"를 쓴다(M7.1).
    std::function<std::uint32_t(std::string_view)> storeText; // 입력 큐와 같은80칸 문자열 고리다.
    std::function<QuickHelpTypeInfo(std::uint32_t)> type; // 실제 Session/TYPE/AST 후처리의 현재 값이다.
    std::function<std::int32_t(std::uint32_t)> hitPoints,helpFrame; // 실제 최대HP/TYPE+120이다.
    std::function<std::int32_t(std::string_view)> lookup; // 실제 타입 이름 조회의 signed 결과다.
    std::function<std::uint32_t(std::int32_t,std::int32_t,std::int32_t)> nearestColor; // 현재 화면 논리 팔레트의 실제 RGB 검색이다.
    std::function<void(std::uint32_t,std::string_view,std::string_view)> queue; // Back의 현재 문자열 두 인자를 예약한다.
    std::function<void(std::string_view)> script,external; // 원본 링크의 cmd/외부 프로토콜 효과다. 미복원 외부 경계는 명시 거부한다.
    std::function<void(std::uint32_t)> learn; // 실제 기술 학습 효과다. 미연결을 성공으로 숨기지 않는다.
    std::function<bool()> scripted,battle,challenge; // 현재 스크립트 깊이/기본 주제 선택 모드다.
    std::function<std::string()> scriptName; // 현재 스크립트 복귀 이름이다.
};
// 가상 분배만 조립한다. 개별 생성/배치/입력/출력의 계산은 기존 원본 몸체를 그대로 사용한다.
class RawMenuControls {
public:
    void BindCommonButtons(RawMenuExternalGumps hooks); //공통 돌 버튼/자식 배경을 같은 수집·정렬·Draw에 연결한다. 별도 HUD 외부 등록 번호나 개수를 만들지 않는다.
    // 공유 트리/자산/글꼴은 메뉴보다 오래 살아야 한다. 생성 중 게임/창을 실행하지 않는다.
    RawMenuControls(RawMenuTree tree,const GameAssets& assets,FontStore& fonts,RawMenuHooks hooks);
    // 공통 트리의 자식 삭제가 끝난 뒤 해제한다.
    ~RawMenuControls();
    RawMenuControls(const RawMenuControls&)=delete; // 고정 주소를 참조하는 훅을 복사하지 않는다.
    RawMenuControls& operator=(const RawMenuControls&)=delete; // 같은 저장소/처리기를 유지한다.
    // 외부 UI의 수집과 입력 처리를 공통 Gump 트리에 연결한다.
    void SetExternalGumps(RawMenuExternalGumps hooks);
    void SetExternalGumps(std::uint32_t slot,RawMenuExternalGumps hooks); // 독립 월드 UI가 같은 수집/정렬/클립을 공유하며 슬롯별로 수명을 반납한다.
    std::uint32_t RegisterExternalGumps(RawMenuExternalGumps hooks); // 고정 슬롯과 별개인 단조 증가 소유 토큰을 발급한다. 새/이전 HUD의 동시 출력을 허용한다.
    void UnregisterExternalGumps(std::uint32_t registration); // 해당 소유자의 출력만 반납한다. 다른 HUD나 기존 고정 슬롯은 보존한다.
    std::uint32_t BaseHandle(std::uint32_t token,std::uint32_t event,std::uint32_t first,std::uint32_t second) const; // 외부 파생도 같은 기본 우클릭 Help로 위임한다. // 생산 패널의 현재 저장소를 같은 출력 계층에 연결/해제한다.
    const TextGump& TextBackend() const; // 수량/예산도 기존 원본 한 줄 글자 처리기를 공유한다.
    void BindMetaDisplayGumps(NativeMetaDisplayHooks& hooks) const; //실제노드/Push/문자·스크롤/가상Attach/등록ID조회만현재메타장치에연결한다.객체/Renderer/번역장치는호출자가연결한다.
    void BindMetaParticipantGumps(NativeMetaParticipantCreateHooks& hooks); //실제d8 이름표 생성/선택1/스크롤0만 연결하며 조회로 새 Gump를 만들지 않는다.
    void KillRegisteredGump(std::uint32_t id); //선행 FindGump가 찾은 실제 등록ID의 현재 Gump를 공통00466480으로 Kill한다.
    void RedrawRegisteredGump(std::uint32_t id); //현재 FindGump 결과가 있을 때만 같은 실제 가상Redraw(false)를 호출한다.
    void SetDisplayOnly(std::uint32_t token,std::uint32_t serial,bool enabled) const; // 신규 안내의 원본 플래그를 유지하며 공통 입력의 표시 전용 식별자만 등록/해제한다.
    void BindMetaSceneGumps(NativeMetaSceneHooks& hooks); //같은TextGump생성/Clear/Append/Fit/serial/객체부착과현재NSInfo의TYPE/SHP장치를연결한다.실제World/카메라장치는호출자가공급한다.
    std::uint32_t CreateMetaText(std::int32_t width,std::int32_t height,std::uint32_t font,std::uint32_t color); //같은등록표에new(a4)/TextGump를생성한다.미부착실패노드도공통Cleanup이소유한다.
    std::uint32_t CreateMetaName(std::int32_t width,std::int32_t height,std::uint32_t font,std::uint32_t color); //같은new(d8)/다중줄/버퍼·Slider를생성하여메타참가자이름표로사용한다.
    void CloseMetaDisplayGumps(); //같은메타공장에서생성한등록/미등록노드만공통자식우선수명으로정리한다.
    ProductionHintState& HintState(); //현재 UI의 생산/메타 안내가 같은 원문 전역을 사용하며 생산 패널이 다시 생성해도 보존한다.
    void ShowObjectNote(std::uint32_t object,ScreenPoint point,std::string_view translated); //472ad0의 이미 번역된 문구/실제 투영점을 같은 안내 파생/객체 Form/현재 루트에 붙인다.
    void RefreshMetaNsInfo(ClientNsInfoGlobals& globals) const; //같은기존NSInfo 슬롯으로0047cab0 Push/재조회/Attach를실행한다.
    void OpenMetaParticipant(std::uint32_t participant,ScreenPoint point); //004785f0의두전체메뉴경로를같은실제Client/controlled트리/객체Form에연결한다.활성관문은caller가판정한다.
    void BindMetaObjectInput(NativeMetaObjectInputHooks& hooks); //기존 controlled 공장만 연결하며 바인딩으로 메뉴/객체를 생성하거나 이전 팝업을 닫지 않는다.
    void OpenMetaSailMenu(std::uint32_t parameter,ScreenPoint point,const std::function<std::string(std::string_view)>& translate); //4d9e86의 실제 fancy/한 항목과 현재 크기 기준 가운데 배치·object0 부착이다.
    const StyleText& StyleBackend() const; // 생산 글자도 같은 실제 조각·글꼴·그림 파서를 공유한다.
    void SetHelpText(std::uint32_t token,std::string_view text); //464ed0의 실제 소유 문자열을 같은 노드의 textPointer에 설치한다.
    void SetHelpWord(std::uint32_t token,std::string_view text); //464f80의 실제 소유 도움말 키를 alternateTextPointer에 설치한다.
    void MeasureText(std::span<const char> bytes,const std::array<std::uint32_t,8>& context,std::int32_t& width,std::int32_t& height,std::uint32_t limit) const; // 공통 돌 버튼 Fit도 같은 원본 글꼴 측정기를 사용한다.
    void DrawCurrentText(std::span<const char> bytes,ScreenPoint position,const std::array<std::uint32_t,8>& context) const; //현재 WithDrawing/WithTextDrawing 안에서 같은 실제 글꼴/색 상태로 원문 길이-1 글자를 출력한다.
    void WithTextDrawing(std::span<std::uint8_t> pixels,int pitch,int height,ScreenRect clip,const std::function<void()>& body); //선택용 임시 표면에 같은 글꼴/색 장치를 빌리고 정상·예외 모두 이전 activeText를 복원한다.
    const GumpBackgroundCreate& BackgroundBackend() const; // 실제 TYPE/SHP를 읽는 같은 배경 생성기다.
    std::uint32_t CreateMetaImage(RawImage& image); //0047f2a0의 기본 등록/비소유 Image 연결만 수행하고 부착은 호출자가 결정한다.
    MetaImageGumpNode* MetaImageNode(std::uint32_t token) const; // 목록/창이 같은 파생 기하/색표 필드를 사용한다.
    const MetaImageGump& MetaImageBackend() const; // 같은 실제 Resize/Attach/Draw 처리기를 빌린다.
    std::uint32_t CreateImageList(std::int32_t columns); //0047ccb0: 실제 목록을 등록하고 부착은 호출자에게 맡긴다.
    MetaImageListNode* ImageListNode(std::uint32_t token) const; // 실제 ID/자식/선택/셀 기하를 빌린다.
    const MetaImageList& ImageListBackend() const; // 같은 목록 Add/Attach/Handle/Remove 몸체다.
    std::uint32_t ShowEmbeddedTell(std::string_view name,o::ConfigInterface& config,std::function<std::optional<std::string>(std::string_view)> mission={}); //004c8f60: 실제 HtmlBody/다중 줄 자식을 생성하고 serial을 반환한다. 팝업/phase/모달을 만들지 않는다.
    void CloseEmbeddedTells(); // 미부착/파싱 실패 부모도 같은 등록표의 Kill/Cleanup으로 반납한다.
    std::uint32_t ShowEditorIslandWindow(EditorIslandWindowContext context); //00480090→실제 Attach(0,0,root,2)→00466600 모달 등록이다.
    const EditorIslandWindowNode* EditorIslandWindow(std::uint32_t token) const; // 같은 창/현재 Image·목록·입력 상태를 읽는다.
    std::uint32_t EditorIslandWindowCount() const; // Kill과 구별되는 원본00593154 참조 수다.
    void CloseEditorIslandWindows(); // 상태 이탈 시 부모/루트 드래그와 부분 생성 자식을 먼저 반납한 뒤 후보 소유권을 해제한다.
    std::uint32_t CreateNsInfo(RawNsInfoContext context); // 실제 전체 숨김 NSInfo와 필수 Player8/Battle/문자/버튼을 생성한다.
    std::uint32_t NsInfoRoot() const; // 같은 현재 전역 토큰의 실제 생존 여부만 조회한다.
    void CloseNsInfo(); // 미부착/부분 생성도 같은 공통 자식 우선 수명으로 정리한다.
    RawTextEntryControls& EnableTextEntry(RawTextEntryContext context); // 실제 편집 노드의 생성/입력/Draw를 같은 공통 장치에 연결한다.
    RawTextEntryControls* TextEntryControls() const; // 설치된 실제 처리기만 조회한다.
    std::uint32_t ShowSaveFortNameDialog(SaveFortNameDialogContext context,std::uint32_t fortMode=1,std::uint32_t canCancel=1,std::optional<std::string_view> initial={}); // 실제 공통 모달/문자 입력/두 버튼을 생성한다.
    std::uint32_t ShowHtmlInputDialog(SaveFortNameDialogContext context,std::uint32_t mode,std::string_view title,std::string_view continuation); //HTML $Input의원문mode/제목/후속Tell섹션을같은실제모달로작성한다.
    std::uint32_t ShowScenarioInputDialog(SaveFortNameDialogContext context,std::string_view title,std::string_view initial,std::int32_t maximum,bool multiline); // 일반 TextEntry 입력으로만 Scenario 필드를 편집한다. initial은 표시 BYTE다.
    std::uint32_t ShowMapListWindow(MapListWindowContext context); // 메인 메뉴 Edit의 맵 목록 창을 연다. 검색 칸, 한 열 목록, 화살표 페이지 버튼이 있다. (2027-01-01 CP1609)
    bool MapListOpen() const; // 맵 목록 창이 떠 있는지다. 위에 다른 창이 겹쳐 있어도 참이다.
    void CloseMapListWindow(); // 떠 있는 맵 목록 창을 닫는다. 없으면 아무것도 하지 않는다.
    std::uint32_t ShowSendMoneyDialog(SaveFortNameDialogContext context,std::uint32_t target); // 현재 숫자 창의 확정 장치와 대상은 모달 수명 동안 유지한다.
    std::uint32_t ShowBattleDescriptionDialog(SaveFortNameDialogContext context,std::optional<std::string_view> initial); //실제 설명 편집/71h 확정 장치를 같은 공통 모달 수명으로 유지한다.
    std::uint32_t ShowMultiplayerOptions(MultiplayerOptionsWindowContext context); //004cc4d0/004cc970/004ccf30의 실제 장식/네 행/돌 버튼을 같은 공통 모달에 생성한다.
    void RefreshMultiplayerOptions(std::uint32_t token); // 현재 같은 창의 이름/설정/자식 크기를 다시 읽고 재부착한다.
    const SaveFortNameDialogNode* SaveFortNameNode(std::uint32_t token) const; // 검사도 실제 파생/자식 필드를 그대로 읽는다.
    void CloseSaveFortNameDialogs(); // Session 장치 반납 전에 현재 부모와 부분 생성 자식을 공통 수명으로 정리한다.
    void CloseTextEntries(); // 화면 교체에서 미부착/부분 생성도 같은 공통 수명으로 반납한다.
    std::uint32_t CreateChatWindow(RawChatWindowContext context); // 실제 네 자식·편집/로그·공유128줄 버퍼와 명령 등록 공장이다.
    std::uint32_t ChatWindowRoot() const; // 원문 현재 전역의 실제 생존만 읽는다.
    bool ChatContainsRecipient(std::string_view name) const; //같은현재Chat포인터/Console입력으로42e9e0을실행한다.없는Chat을빈문자열로대체하지않는다.
    bool OpenChatInput(const InputEvent& event); //현재 입력줄이 숨겨진 문자 Enter에서 표시 뒤 ToggleBottomGump(0,1)을 같은 부모로 Bubble한다.
    void ToggleChatInput(); //프레임말0042f210을 실제 현재 Console과 공통 트리에 실행한다.
    void ShowChatWindow(); //0042e410의 현재 Chat→부모 표시 사건이다. 입력줄 자체는 바꾸지 않는다.
    std::uint32_t ChatMessageColor() const; // 현재 팔레트005b5dd8 색을 문맥 생성 직전에 읽는다.
    const ChatWindow* ChatBackend() const;const HudChatGeometry* ChatGeometryBackend() const; // 같은 실제 본체를 빌린다.
    void AppendChatLog(std::uint32_t token,std::string_view text,std::span<const std::uint32_t> context={}); // 원문42eca0의 현재 자식/스크롤과 부모 문맥 저장·복원으로 실제 로그를 추가한다.
    void PrintChat(std::string_view text); //0042f100의 서식 완료 문자열을 현재 Chat에 추가한다.현재0이면 자식/장치를 요구하지 않는다.
    void ForwardDiagnosticChat(std::uint32_t enabled,std::string_view format); // 원문434f40의 현재 색·Chat 전역/인자 없는 서식을 같은 실제 공장에 전달한다.
    std::uint32_t InvokeChatCommand(std::uint32_t callback); // 실제 clear/quit callback의 원문 효과다. 미지원 콜백은 거부한다.
    void CloseChatWindows(); // 부분 생성/미부착 자식과 모든 실제 Chat root를 공통 수명으로 반납한다.
    RawMovieControls& EnableMovies(RawMovieContext context); // 실제 디코더/PCM/현재 Client를 같은 공통 Gump 트리에 연결한다.
    RawMovieControls* Movies() const; // 생성된 영상 소유자만 읽으며 파일/장치를 열지 않는다.
    void CloseMovies(); // 실제 end 뒤 공통 Kill/Cleanup으로 singleton을 반납한다.
    RawBackgroundGifControls& EnableBackgroundGifs(RawBackgroundGifContext context); // 실제 VFS/설정과 GIF 공장을 같은 UI에 설치한다.
    RawBackgroundGifControls* BackgroundGifs() const; // 설치한 실제 GIF 처리기를 빌린다.
    std::uint32_t CreateHtmlWindow(RawHtmlWindowContext context,std::uint32_t width,std::uint32_t height); // 같은 Client/공통 등록표에 실제 전체 저장소를 생성한다.
    const HtmlWindowGump* HtmlBackend() const; // 복원된 부모의 본문/버튼/입력·수명을 빌린다.
    std::uint32_t ProcessHtmlMetadata(std::uint32_t token,std::span<char> buffer); // 실제 부모/메뉴 스택/80칸 고리에 원문 메타를 적용한다.
    std::uint32_t ShowHtmlWindow(RawHtmlWindowContext context,std::string_view source,std::uint32_t suppress,std::uint32_t width,std::uint32_t height); // 원문 전체 생성의 최종serial 또는0이다. 창 없는 첫 파서 효과도 보존한다.
    std::string ResolveHtmlWindowLink(std::uint32_t token) const; // Kill 뒤 Cleanup 전까지 실제 부모8192BYTE를 읽고 반납된 링크는 거부한다.
    void ActivateHtmlWindowLink(std::uint32_t token); // 실제 부모 링크를 같은 Help/cmd/외부 요청 분배기에 전달한다. 선택 외부 경계의 실패를 보존한다.
    void ActivateHelpLinkText(std::string_view text); // URL 일반 입력의 현재 고리 문자열도 같은4a00c0 분배기를 사용하며 부모 링크 토큰으로 가장하지 않는다.
    void CloseHtmlWindows(); // 미부착/부분 생성도 같은 공통 수명으로 반납한다.
    // 떠 있는 메시지 창(맨 위가 첫째)과 펼친 메뉴를 값으로 돌려준다. 읽기만 하며 상태를 바꾸지 않는다.
    // argument는 명령의 둘째 인자를 언어와 무관한 글자로 바꾼다(글자가 아니면 빈 값). 사용: UberGump의 MCP 조회. 2026-12-29 CP-MCP-1·4에서 추가했다.
    platform::Json DescribeWindows(const std::function<std::string(std::uint32_t,std::uint32_t)>& argument) const;
    // 보이는 메뉴의 항목 목록을 JSON으로 조회하며 argument로 명령 인자를 글자로 바꾼다.
    platform::Json DescribeMenus(const std::function<std::string(std::uint32_t,std::uint32_t)>& argument) const;
    bool HtmlWindowsOpen() const; // 실제 부착된 전체 HTML 부모의 visible/dead를 현재 저장소에서 읽는다. Kill 뒤 인스턴스 수와 구별한다.
    std::uint32_t HtmlMenuColumns() const; // 검사 보고에서 현재 최상위 모달 HTML에 실제 부착된 직계 메뉴 열을 센다. Fit이 소비한 메타 카운터와 구별한다.
    void RequestCloseHtmlWindows(); // 실제 전체 부모를 Kill만 하며 OnExit와 반납은 같은 후반 Cleanup까지 남긴다.
    void CloseBackgroundGifs(); // 미부착/부분 생성도 같은 공통 수명으로 반납한다.
    ButtonGumpNode* BaseButton(std::uint32_t token) const; // 실제 특수 Button 파생도 공통 입력 처리기에 빌린다.
    QuickHelpPopupState& PopupState() const; // 지식 카드 표식과 전용 Help Back이 공유할 같은 실제 저장소다.
    void EnableHelp(RawHelpHooks hooks); // 현재 Client 경계를 같은 공통 트리에 한 번 연결한다.
    void CreateHelpList(QuickHelpListContext context); //004c63e0의 같은 전용 부모/파서/지역 파일이며 기본 메뉴를 추가하지 않는다.
    std::uint32_t OpenHelp(std::uint32_t topic=0,std::int32_t mode=1,std::uint32_t learnType=0); // 실제 전용 창 재사용/모달/요청이다.
    // 원본cf570의 전체 HTML 생성/현재 부모 재갱신을 같은 Client 전역과 실제 공장에 연결한다.
    std::uint32_t ShowMissionLoading(RawHtmlWindowContext context,std::string_view message,std::function<std::string()> cancelText); // Cancel 번역은 기본 버튼이 필요한 분기에서만 조회한다.
    void CloseMissionLoading(); // 실제 transient serial을 찾아 Kill하며 프레임 Cleanup까지 저장소를 유지한다.
    void CloseHtmlSerial(std::uint32_t& serial); //4c8d90: 인자의 현재 serial을 찾아 Kill한 뒤 같은 DWORD만0으로 만든다.
    bool MissionLoadingOpen() const; // 같은 현재 transient serial의 실제 안내 노드가 있는지만 조회한다. Kill/등록/소멸을 성공 플래그로 대신하지 않는다.
    std::optional<ScreenRect> MissionLoadingBounds() const; // 살아 있는 원본 부모의 현재 화면 경계다.
    bool HelpOpen() const; // 현재 serial/등록/visible/dead를 조회한다.
    void InvalidateHelpLanguage(); // 실제언어알림에서기존도움말창을닫고성공본문캐시를반납한다. 다음열기는같은FILE/생성부모를다시쓴다.
    void CloseHelp(); // Session 해제 전에 같은 창과 지연 삭제 큐를 정리한다.
    // 공통 기본 생성/가상 분배에서 현재 파생 노드를 직접 조회한다. 없는 토큰은 nullptr다.
    GumpCreateNode* Node(std::uint32_t token) const;
    // 현재 파생 저장소로 끌기/문자 입력 제외와 오른쪽 태그 적중 여부를 조회한다.
    bool LongPressExcluded(std::uint32_t token) const;
    bool LongPressRightTag(std::uint32_t token,ScreenPoint point) const; // 오른쪽 태그 조각 위에서만 참이다.
    // token에 해당하는 돌 버튼 노드를 돌려준다.
    StoneButtonGumpNode* Button(std::uint32_t token) const;
    // token에 해당하는 배경 노드를 돌려준다.
    GumpBackgroundNode* Background(std::uint32_t token) const;
    // 공통 트리가 호출하는 실제 파생 가상 동작이다. 기본 노드에는 위임하지 않는다.
    void Attach(std::uint32_t token,float x,float y,std::uint32_t parent,std::uint32_t mode) const;
    // token 노드의 실제 파생 처리기에 사건을 넘기고 결과를 돌려준다.
    std::uint32_t Handle(std::uint32_t token,std::uint32_t event,std::uint32_t first,std::uint32_t second) const;
    // token 노드와 자식들에게 사건을 방송한다.
    void Broadcast(std::uint32_t token,std::uint32_t event,std::uint32_t first,std::uint32_t second) const;
    // token 노드의 주기 idle 동작을 실행한다.
    void Idle(std::uint32_t token) const;
    // token 노드의 다시 그리기를 요청하며 erase면 지우고 그린다.
    void Redraw(std::uint32_t token,bool erase) const;
    // token 노드를 파생 종류에 맞는 scalar 삭제로 없앤다.
    void DeleteScalar(std::uint32_t token,std::uint32_t flags) const;
    // token 노드의 저장 자원을 반납한다.
    void Release(std::uint32_t token);
    // 이전 sticky 메뉴를 닫고 실제 controlled 생성/작성/부착을 실행한다. builder는 루트 메뉴를 한 칸 남겨야 한다.
    void Open(ScreenPoint point,const std::function<void(const MenuGumpWidgets&,const MenuGumpControls&,const MenuGump&)>& builder);
    // builder가원본객체부착까지마치고루트메뉴토큰(거부시0)을반환한다. controlled스택은0칸이어야한다.
    // 원본Open/위치의계산을반복하거나마우스점에다시부착하지않는다.
    void OpenAttached(const std::function<std::uint32_t(const MenuGumpWidgets&,const MenuGumpControls&,const MenuGump&)>& builder,bool closeExisting=true);
    // 004cebf0의 Help/Options 팝업이다. builder는 실제 메뉴를 꺼내 반환하며, 작성 뒤 클릭한 버튼의 현재 위치·깊이·모달을 적용한다.
    std::uint32_t OpenMainMenuPopup(std::uint32_t button,bool options,const std::function<std::uint32_t(const MenuGumpWidgets&,const MenuGumpControls&,const MenuGump&)>& builder);
    void SetMainMenuModal(std::uint32_t token); // 메인 메뉴 바탕을 입력을 막는 창으로 등록한다. 이름 창이나 맵 목록이 열려 있으면 맨 아래에 넣어 그 창이 계속 입력을 받게 한다. (2027-01-01 CP1609)
    void SetGumpModal(std::uint32_t token,bool enabled); //실제 메인 부모도466600의 같은 기존 모달 최소 깊이/표를 사용한다.
    void SetMainMenuSerial(std::uint32_t serial); //005cad28은 원문 메인 생성자가 쓰고 Quick Help의 대체 모달 허용 조회가 같은 값을 읽는다. Kill 때 지우지 않는다.
    std::uint32_t CreateCheatMenu(const std::function<std::string(std::string_view)>& translate,const std::function<std::uint32_t()>& command); //ESC의 직접 new0xb90→번역/명령조회→단일 항목 생성이다. controlled 칸을 추가하지 않는다.
    // 실제 루트 직계 sticky 팝업을 Kill하고 같은 삭제 큐를 정리한다.
    void Close();
    // 원본00466710처럼 현재 루트 팝업을 Kill만 한다. callback 반환 전에는 노드/등록을 해제하지 않는다.
    void RequestClosePopups();
    // 실제 메뉴 생성 전에 현재 파일 팔레트의 색 전역을 공급한다.
    void SetPalette(const PaletteColorTable& palette);
    void BindColorMaps(std::function<const std::array<ColorMap,9>&()> current); // 같은 Client의 현재9표를 그림/도움말 Draw 시점에 빌린다. 독립 메뉴만 기존 계산을 유지한다.
    // 현재 Client 픽셀에 원본 수집/정렬/Draw를 실행한다. 배경/그림/글자 모두 실제8비트 클립을 공유한다.
    void Draw(std::span<std::uint8_t> pixels,int pitch,int height,const PaletteColorTable& palette,const GumpShadeMaps& maps,std::optional<ScreenRect> clip={});
    std::int32_t CollectDrawing(ScreenRect clip,std::span<o::RenderCollectionEntry> output,std::int32_t limit) const; //원문 현재 dirty 안의 같은 Gump 트리를 수집하며 별도 정렬/출력을 하지 않는다.
    using DrawingToken=std::function<void(std::uint32_t)>; //WithDrawing 본문이 살아 있는 동안만 같은 픽셀 문맥으로 현재 UI 토큰을 그린다.
    void WithDrawing(std::span<std::uint8_t> pixels,int pitch,int height,const PaletteColorTable& palette,const GumpShadeMaps& maps,ScreenRect clip,const std::function<void(const DrawingToken&)>& body); //현재 장치를 한 번 대여하고 통합 목록의 UI 항목만 같은 원문 분배기에 보낸다.
    // 검사/자동 입력은 실제 저장 항목과 배치를 읽는다. label은 스타일 명령을 포함한 원문 바이트다.
    std::optional<ScreenPoint> Point(std::string_view label) const;
    // 현재 메뉴에 배치된 조작 요소 목록을 돌려준다.
    std::vector<GumpControl> Controls() const;
    // 열려 있는 메뉴가 있는지 돌려준다.
    bool HasMenus() const;
    std::uint32_t MenuInstances() const; //00593024의 같은 현재 MenuGump 인스턴스 전체DWORD다.
    // 같은 controlled/Gump/StyleText에 실제 전체 지식 카드를 작성하고 원본 네 줄에 부착한다.
    bool OpenKnowledge(RawCampaignSession& session,std::function<std::string(std::string_view)> translate,std::uint32_t language,KnowledgeMenuKind kind=KnowledgeMenuKind::Storm);
    // 메인 메뉴에서 미션 없이 같은 Storm 지식 카드를 연다. 보유 정보가 없으므로 모든 유닛을 활성으로 표시한다(2026-12-30 CP1593, 사용자 요청 CP-KNOW-1).
    // 사용: menus.OpenMainMenuKnowledge(assets,types,신전TYPE,번역,언어번호). types는 Client가 메뉴 전에 만든 장기 TYPE 표다. 카드를 만들었으면 참이다.
    bool OpenMainMenuKnowledge(const GameAssets& assets,std::span<const o::RiftTypeRecord> types,std::uint32_t templeProduct,std::function<std::string(std::string_view)> translate,std::uint32_t language);
    void AppendTechnology(RawCampaignSession& session,std::uint32_t target,std::function<std::string(std::string_view)> translate,std::optional<std::int32_t> theme={}); //실제 HTML의 전체/원소별 기술 목록을 같은 controlled 열에 작성한다.
    void AppendThemeTechnology(RawCampaignSession& session,std::uint32_t target,std::int32_t theme,std::function<std::string(std::string_view)> translate); //기존 HTML의 현재 열에 원문 원소별 기술 행을 추가한다. 별도 지식 창/루트를 열지 않는다.
    // 저장한 카드 토큰의 현재 등록/visible/dead를 직접 읽는다. 별도 열림 bool을 두지 않는다.
    bool KnowledgeOpen() const;
    void DescribeMenuItems(std::uint32_t token,platform::Json& output,const std::function<std::string(std::uint32_t,std::uint32_t)>& argument) const; // 메뉴 하나의 항목을 조회 결과 배열에 더한다(2026-12-29 CP-MCP-4).
    // 실제 비용 표시를 같은 루트/StyleText/idle/수명에 생성한다. 원본 커서의 reference는0이다.
    std::uint32_t ShowSp(std::int32_t cost,std::int32_t x,std::int32_t y,std::uint32_t reference=0);
    // 메뉴 또는 비용 표시 중 현재 실제 표시 노드가 있는지 원본 visible/dead로 읽는다.
    bool HasOverlay() const;
    // 원본004662b0의 같은 지연 삭제 큐를 정리한다. Client는 비정지 프레임의 Idle 전에 호출한다.
    void CleanupFrame();
    // 모든 부모가 visible인 실제 메뉴/자식 안인지 읽는다. 하위 메뉴를 루트 사각형으로 자르지 않는다.
    bool Contains(ScreenPoint point) const;
    // 현재 메뉴 상태를 검사용 보고 문자열로 만든다.
    std::string Report() const;
private:
    KnowledgeMenuHooks KnowledgeWriter(KnowledgeMenuState& state,std::span<const o::RiftTypeRecord> types,std::function<std::string(std::string_view)> translate,std::uint32_t language); // 미션과 메인 메뉴가 함께 쓰는 카드 작성 장치다(2026-12-30 CP1593).
    bool KeepKnowledge(std::vector<std::uint32_t> tokens); // 작성한 카드를 현재 지식 창으로 기록한다(2026-12-30 CP1593).
    struct Impl; // 안정된 파생 노드/StyleText/버퍼와 현재 Draw 문맥의 소유자다.
    std::unique_ptr<Impl> impl_; // 공통 트리와 Client보다 먼저 해제한다.
};
}
