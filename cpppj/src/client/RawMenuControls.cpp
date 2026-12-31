// 원본 메뉴 계층의 실제 처리기를 단일 Client 등록표·트리·입력·표면에 조립한다.
#include "client/RawMenuControls.h"
#include "client/DisplayTextInput.h" // 입력agent의유효4BYTE판별을HTML공장도공유한다.
#include "client/HelpLinkPolicy.h" //원래 토큰/접두 비교를 Help와 전체 HTML 링크가 함께 사용한다.
#include "client/TraceChat.h" // 원문 진단 전달도 같은 실제 Chat 공장을 빌린다.
#include "client/TellFileMenus.h"
#include "client/DrawSort.h"
#include "client/GumpFormBinding.h"
#include "client/FloatingSpGump.h"
#include "client/ProductionHintGump.h" //메타 객체 안내도 기존4초 TextGump 파생 본체를 공유한다.
#include "client/RawKnowledgeMenu.h"
#include "client/RawObjectMenuInfo.h" //원문 번역 원소 이름표를 공유한다.
#include "client/TechnologyListMenu.h" //HTML 기술 목록의 행도 같은 controlled 메뉴에 작성한다.
#include <cstdio> //원문의 고정256BYTE 기술 행 서식을 같은 두 printf 인자로 구성한다.
#include "client/RawCampaignSession.h"
#include "client/QuickHelpWindow.h"
#include "client/MissionLoadingMessage.h"
#include "client/MissionGuideInput.h"
#include "client/QuickHelpRequest.h"
#include "client/GumpHelp.h"
#include "client/SpriteColorMaps.h"
#include "client/ImageGump.h"
#include "client/MetaImageGump.h"
#include "client/MetaImageList.h"
#include "client/EmbeddedTell.h"
#include "client/EditorIslandWindow.h"
#include "o/RawFortTerritorySave.h"
#include <iostream>
#include "client/ProductionColorMaps.h"
#include "client/RawNsInfoContext.h"
#include "client/ClientGameplayGlobals.h"
#include "client/HudNsInfoCreate.h"
#include "client/HudNsInfoMeta.h" //메타루트/참가자순서도같은CS·공통문자/트리를사용한다.
#include "client/HudPlayerButtonDraw.h" //같은특수버튼의배경/단색/원색그림전체Draw다.
#include "client/NativeMetaPlayerMenu.h" //같은controlled메뉴의자기/다른참가자부착을실행한다.
#include "client/NativeMetaParticipantCreate.h" //실제 참가자 이름표도 같은 titleWidgets/StyleText를 사용한다.
#include "client/NativeMetaObjectInput.h" //메타+ac도 같은 현재 controlled/Gump 장치를 사용한다.
#include "client/RawCameraView.h" //빈 공간 항해 메뉴의 원문 FTOL 하위 DWORD를 공유한다.
#include "client/NativeNsInfoInput.h" //루트 입력도 실제 정렬표/CS·공통 메뉴/카메라·송신을 사용한다.
#include "client/NativePlayerInfoInput.h" //두 자기 버튼/슬롯 변경/추방 확인도 전체 원문 입력을 사용한다.
#include "client/NativeBattleInfoInput.h" //같은실제옵션/메뉴/송신·재부착으로BattleInfo입력부모를실행한다.
#include "client/NativeBattleInfoMenus.h" //다섯메뉴도같은현재TYPE/지식/번역정체성과controlled스택을사용한다.
#include "client/AiTypeRequiredEnergy.h" //492960의TYPE+a0마나복사는기존현재AST후처리장치를공유한다.
#include "client/RawPlayerMenu.h" //World없는메타도기존전체Player메뉴본문을사용한다.
#include "client/ClientSubscriberGlobals.h" //메뉴선택때현재subscriber를실제장기슬롯에서읽는다.
#include "o/RawPlayerNotification.h" //원문참가자기술합계는현재TYPE기반공통몸체를재사용한다.
#include "o/RawChatManagerPrefix.h" //메타참가자의랭크도같은현재icon B/C의기존몸체를사용한다.
#include "client/NativeMetaDisplay.h"
#include "client/NativeMetaScene.h"
#include "client/RawTextEntryControls.h"
#include "client/RawChatWindowContext.h"
#include "client/RawBackgroundGifControls.h"
#include "client/RawMovieControls.h"
#include "client/RawHtmlWindowContext.h"
#include "client/HtmlWindowFit.h"
#include "client/HtmlWindowMetadata.h"
#include "client/HtmlWindowFactory.h"
#include "client/TellMapMenus.h"
#include "client/ClientDotCommandGlobals.h"
#include "client/TextEntryStorage.h"
#include "client/SaveFortNameDialog.h"
#include "client/FortSelection.h" // 맵 목록 창이 고른 맵을 여는 명령 번호다.
#include "client/MapListWindow.h"
#include "client/NativeMetaBattleDescription.h" //설명 형제 창의 실제 CopyText/LF 확정을 공통 모달에 연결한다.
#include "client/MultiplayerOptionsWindow.h" // State6의 일반 옵션도 기존 공통 자식과 입력/수명을 재사용한다.
#include "client/HtmlInputDialog.h" //실제HTML입력확인은후속Tell을사용한다.
#include "client/EditorFiles.h"
#include <cctype>
#include <cstring> // 원문 Unnamed의 대소문자 무시 비교를 같은 CRT 문자열로 실행한다.
#include <cstdio>
#include <set>
#include "o/OriginalText.h"
#include "o/ConfigInterface.h" //HTML숫자모드의원문atol호출경계를공유한다.
#include "platform/Utf8Path.h" // 이름 확인에 넘길 한글 경로를 UTF-8로 다룬다.
#include <algorithm>
#include <bit>
#include <sstream>
#include <limits>
#include <stdexcept>
#include <tuple>

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 RawMenuControls 형식이 있다.
namespace netstorm::client {
// 이 파일 안에서만 쓰는 도우미다: MenuReportText, Find.
namespace {
// 원본 글꼴 바이트를 UTF-8 표시 문자열로 복원한 뒤 TSV의 줄/칸 경계만 정리한다.
std::string MenuReportText(std::string_view bytes) {
    auto text=o::DecodeDisplayText({reinterpret_cast<const std::uint8_t*>(bytes.data()),bytes.size()});
    std::replace(text.begin(),text.end(),'\n',' ');std::replace(text.begin(),text.end(),'\r',' ');std::replace(text.begin(),text.end(),'\t',' ');return text;
}
// 안정된 map의 파생 포인터만 반환한다. 기본 노드 복사본을 만들지 않는다.
template<class T> T* Find(const std::map<std::uint32_t,std::unique_ptr<T>>& nodes,std::uint32_t token) {
    const auto it=nodes.find(token);return it==nodes.end() ? nullptr : it->second.get();
}
}
// 실제 노드/조각·버퍼/처리기는 고정 주소에서 서로 참조한다.
struct RawMenuControls::Impl {
    std::map<std::uint32_t,std::string> helpStrings;std::uint32_t nextHelpString{0x61100000U}; // 정적61000001..5/기본HTML61010000/전용HTML62000000..6fffffff와 겹치지 않는 공통 소유 문자열 영역이다.
    std::optional<RawNsInfoContext> nsContext; // 같은 Client 전역/물리/문자열 수명을 빌리는 현재 생성 문맥이다.
    PlayerMenuState metaPlayerState; //실제메타Player메뉴의현재명령DWORD와정적버퍼수명이다.메타/Session교체로재초기화하지않는다.
    std::map<std::uint32_t,std::unique_ptr<HudNsInfoNode>> nsRoots;std::map<std::uint32_t,std::unique_ptr<HudPlayerInfoNode>> nsPlayers; // 실제 NSInfo/PlayerInfo 파생 저장소다.
    std::map<std::uint32_t,std::unique_ptr<HudBattleInfoNode>> nsBattles;std::map<std::uint32_t,std::unique_ptr<HudPlayerButtonNode>> nsButtons; // 실제 BattleInfo/특수 버튼이다.
    std::map<std::uint32_t,std::unique_ptr<TextGumpNode>> plainTexts;std::map<std::uint32_t,std::string> nsTranslated; // 같은 실제 한 줄 처리기와 번역 포인터의 현재 바이트다.
    ProductionHintState hintState;std::unique_ptr<ProductionHintGump> objectHint; //생산과 메타가 공유하는 현재 종류/색/마지막 serial 및 같은 안내 처리기다.
    std::map<std::uint32_t,std::unique_ptr<ProductionHintNode>> objectHints; //생산 패널 없이도 같은 기본 등록표에 생존하는 실제b8 안내 노드다.
    std::map<std::uint32_t,std::string> hintStrings;std::uint32_t nextHintString{0x72000000U}; //이 공장이 복제한 문자열의 독립 소유 토큰이며 다른 파생 문자열을 반납하지 않는다.
    std::set<std::uint32_t> metaOwned;bool metaAllocating{}; //메타글자/다중줄 공장의 실제 부분생성 노드만 추적하며 다른메뉴/NSInfo 소유와 구별한다.
    std::unique_ptr<HudNsInfoCreate> nsCreate;std::unique_ptr<HudNsInfo> nsGeometry;bool nsRootAllocation{}; // 같은 Native 생성/일반 부착 몸체와 첫0xd8 할당의 형 문맥이다.
    std::set<std::uint32_t> nsOwned; // 원문 생성 경계가 직접 할당한50노드의 실제 토큰이다. 포인터 대입/부착 전 실패도 소유한다.
    std::unique_ptr<RawTextEntryControls> textEntries; // 같은 공통 수명/클립과 실제 문자 물리를 사용하는 편집 노드다.
    std::map<std::uint32_t,std::unique_ptr<SaveFortNameDialogNode>> saveFortRoots; // 같은 장식/가상 분배가 사용하는 실제0xdc 부모다.
    std::map<std::uint32_t,std::unique_ptr<MultiplayerOptionsWindowNode>> multiplayerRoots; // 원문0xe0 기본 파생의 실제 고정 저장소다.
    std::map<std::uint32_t,MultiplayerOptionsWindowContext> multiplayerContexts;std::set<std::uint32_t> multiplayerOwned; // 현재 창 장치와 부분 생성/미부착 자식의 장기 소유권이다.
    std::map<std::uint32_t,SaveFortNameDialogContext> saveFortContexts; // 각 부모보다 오래 유지하는 현재 작업본/이름 callback이다.
    std::map<std::uint32_t,MapListWindowState> mapLists; // 열려 있는 맵 목록 창의 행·검색·페이지다. 열쇠는 saveFortRoots와 같은 창 토큰이다.
    std::set<std::uint32_t> saveFortOwned; // 원문 포인터 대입 전 실패도 같은 실제 정리 대상으로 보관한다.
    const SaveFortNameDialogContext* saveFortBuilding{};std::unique_ptr<SaveFortNameDialog> saveFortDialog; // 동기 생성 장치와 장기 원문 부모 처리기다.
    std::optional<RawChatWindowContext> chatContext; // 실제 Client 전역과 선택 장치 수명을 빌린다.
    std::map<std::uint32_t,std::unique_ptr<HudChatNode>> chatRoots;std::set<std::uint32_t> chatOwned; // 실제 root와 기본 생성 전 직접 할당도 소유한다.
    std::unique_ptr<ChatWindow> chatWindow;std::unique_ptr<HudChatGeometry> chatGeometry; // 같은 원문 공장/입력/일반 부착 본체다.
    std::unique_ptr<RawMovieControls> movies; // 공통 등록/입력/idle/삭제가 공유하는 실제 영상 소유자다.
    std::unique_ptr<RawBackgroundGifControls> gifWindows; // 같은 실제 기본 노드/소유 GIF/픽셀 조립이다.
    std::optional<RawHtmlWindowContext> htmlContext;std::map<std::uint32_t,std::unique_ptr<HtmlWindowGumpNode>> htmlRoots; // 같은 Client와 실제8192BYTE/20행 저장소다.
    std::set<std::uint32_t> htmlOwned,htmlConstructed;std::unique_ptr<HtmlWindowGump> htmlWindow;std::unique_ptr<HtmlWindowFit> htmlFit; // 직접 할당/완전 생성 여부와 같은 원문 수명/전체 배치 본체다.
    std::unique_ptr<HtmlWindowMetadata> htmlMetadata; // 현재 실제 부모/메뉴/명령 고리의 원문 메타 본체다.
    std::unique_ptr<HtmlWindowFactory> htmlFactory;std::map<std::uint32_t,std::uint32_t> htmlLinkBases;std::uint32_t nextHtmlLinkBase{0x71000000}; // 실제 부모 링크 주소 별칭은 Help/고리와 겹치지 않으며 반납 뒤 재사용하지 않는다.
    std::int32_t modalMinimumDepth{};std::uint32_t modalLowest{}; //466600/464090의 현재 최소 깊이와 실제 선택 노드다.
    RawMenuTree common; // Client 돌 버튼과 같은 공통 상태/처리기다.
    const GameAssets& assets; // 보호 TYPE/SHP를 읽는 같은 자산 저장소다.
    FontStore& fonts; // Client 글꼴 캐시를 공유한다.
    RawMenuExternalGumps commonButtons; //공통 호스트 돌 버튼과 자식 배경의 실제 가상 Draw이며 외부 HUD 소유 등록과 수명을 구별한다.
    std::map<std::uint32_t,RawMenuExternalGumps> external; // 생산/미니맵의 독립 수명도 같은 실제 표면과 가상 Draw를 공유한다.
    std::map<std::uint32_t,RawMenuExternalGumps> ownedExternal;std::uint32_t nextExternal{}; // 기존 슬롯과 분리한 실제 처리기 수명 토큰이며 반납한 번호를 재사용하지 않는다.
    RawMenuHooks hooks; // 실제 설정/명령/음향/마우스 경계다.
    PaletteColorTable palette; // 현재 파일 팔레트의 실제 색 번호다.
    GumpText metrics; // 기존 원본 일반 글자 측정기다.
    GumpDrawState clip; // 전체 메뉴 출력이 공유하는 실제 클립이다.
    GumpGlyphColorState colors; // 글리프/그림/질감이 공유하는 현재 VFX 색표다.
    ColorMap pictureColors{}; // 원본 그림 전용 치환표다.
    std::function<const std::array<ColorMap,9>&()> currentColorMaps; // Client보다 먼저 반납되는 메뉴가 빌리는 현재 파일/재생성9표다.
    StyleTextState fragments; // 항목과 제목의 같은 실제 조각 소유 표다.
    MarkupState pictureState; // 같은 조각 토큰의 실제 그림 파생 자료다.
    StyleTextMarkupState markupState; // 현재 bracket 옵션/맞춤 전역이다.
    MenuGumpState menuState; // 실제 controlled20칸/인스턴스 수다.
    MenuGumpWidgetState widgetState; // 실제 현재 배경/색/객체 Form 전역이다.
    MenuGumpInputState inputState; // 실제 메뉴 식별/하위 요청/닫힘 사건이다.
    MenuGumpDrawState drawState; // 실제 색/배경/체크 그림 전역이다.
    GumpBackgroundDrawState backgroundState; // 실제 현재 배경 선/진단 색이다.
    GumpDecorationState decorationState; // 실제 장식 배경/모서리 전역이다.
    ScrollGumpState sliderState; // 실제 현재 Slider 사건들이다.
    ScrollGumpWidgetState sliderWidgetState; // 실제 Slider/화살표 정렬과 기본 배경이다.
    ScrollingTextGumpWidgetState titleState; // 실제 제목 생성/입력 사건 전역이다.
    std::int8_t backgroundColor{35}; // 원본 기본 배경 식별 BYTE다.
    std::uint32_t popup{}; // 마지막 루트 메뉴 토큰이며 원본 등록표의 생존 여부로 검사한다.
    std::vector<std::uint32_t> knowledge; // 같은 공통 트리에 실제 부착된 지식 카드 토큰이며 수명/열림은 노드에서 읽는다.
    QuickHelpPopupState popupState; // 005ca938/940의 마지막 팝업을 Help Back과 같은 저장소로 공유한다.
    std::map<std::uint32_t,std::function<void(std::string_view)>> helpStreams; //살아 있는 지역 BaseFile callback만 소유하며 실패 뒤 +bc의 stale token은 역참조하지 않는다.
    RawHelpHooks helpHooks; // 실제 Client/현재 Session 경계이며 노드 수명과 별개다.
    QuickHelpWindowState helpState;HtmlBodyGumpState bodyState;QuickHelpHistory helpHistory; // 같은 캐시/전역/전역 이력이다.
    std::uint32_t mainMenuSerial{}; //005cad28의 최초 BSS0이며 최신 실제 메인 생성자의 serial을 보존한다.
    std::map<std::uint32_t,std::unique_ptr<QuickHelpContentNode>> helpWindows; // 실제0xd0 창이다.
    std::map<std::uint32_t,std::unique_ptr<HtmlBodyGumpNode>> helpBodies; // 실제 두8192바이트 부모다.
    std::map<std::uint32_t,std::unique_ptr<StoneButtonGumpNode>> helpButtons; // 공통 ButtonGump가 입력/배경을 처리한다.
    std::map<std::uint32_t,std::unique_ptr<ImageGumpNode>> helpImages; // 실제 ImageGump 자식이다.
    std::map<std::uint32_t,HtmlLinkTextState> helpLinks; // 각 HTML 부모와 같은 수명의 링크 영역이다.
    std::uint32_t nextLinkBase{0x62000000U},imageOwner{}; // 실제 주소 대신 별도 영역 토큰/Help의 비소유 그림 모드다.
    std::vector<std::uint32_t> imageOwners;ScreenPoint imageShadow{5,5}; // 모드8/배율1의 비소유자 표와 안정된 그림자 전역이다.
    std::unique_ptr<QuickHelpWindow> helpWindow;std::unique_ptr<HtmlBodyGump> helpBody;std::unique_ptr<ImageGump> helpImage; // 기존 전체 몸체다.
    ImageGumpHooks activeImage; // Draw 동안 같은 실제 표면에 연결한다.
    std::map<std::uint32_t,std::unique_ptr<MetaImageGumpNode>> metaImages; // 실제0xa8 파생은 창/목록의 Image를 빌린다.
    std::unique_ptr<MetaImageGump> metaImage;MetaImageGumpHooks activeMetaImage; // 같은 공통 생성/부착/출력과 일시 픽셀 문맥이다.
    ColorMap metaDisabled{}; // 원문00556038과 같은 파일 팔레트에서 만든 실제 비활성 색표다.
    std::map<std::uint32_t,std::unique_ptr<MetaImageListNode>> imageLists; // 같은 실제 등록표의21칸 목록 저장소다.
    std::unique_ptr<MetaImageList> imageList;std::function<void(ScreenRect,std::uint32_t)> activeImageListFill; // 실제 목록 몸체와 현재 선택 체크무늬 표면이다.
    std::set<std::uint32_t> embeddedTells; // 내장 설명 부모만 추적하며 자식은 같은 공통 트리가 소유한다.
    std::map<std::uint32_t,std::unique_ptr<EditorIslandWindowNode>> islandRoots; // 원문 실제 장식 창의 고정 저장소다.
    std::map<std::uint32_t,EditorIslandWindowContext> islandContexts; // 각 창과 같은 수명의 실제 Session 장치 대여다.
    std::map<std::uint32_t,std::unique_ptr<RawImage>> islandImages; // 목록/루트 드래그가 빌린 실제 후보 Image 소유자다.
    std::set<std::uint32_t> islandOwned;std::uint32_t islandReferences{},islandPulseId{}; // 상태 정리용 토큰과 원본593154/5ca930의 장기BSS0이다.
    mutable std::array<std::uint32_t,4> lastInput{}; // 실제 파생 가상 입력의 마지막 토큰/사건/좌표를 진단 보고에만 보관한다.
    std::map<std::uint32_t,std::unique_ptr<MenuGumpNode>> menus; // 같은 기본 배경을 가진 실제 메뉴 노드다.
    std::map<std::uint32_t,std::unique_ptr<GumpDecorationNode>> decorations; // 실제 모서리 장식 노드다.
    std::map<std::uint32_t,std::unique_ptr<ScrollingTextGumpNode>> titles; // 실제 버퍼/Slider를 소유하는 제목 노드다.
    std::map<std::uint32_t,std::unique_ptr<ScrollGumpNode>> sliders; // 실제 제목 Slider 노드다.
    std::map<std::uint32_t,std::unique_ptr<ScrollGumpArrowNode>> arrows; // 공통 ButtonGump와 공유하는 화살표다.
    std::map<std::uint32_t,std::unique_ptr<ScrollGumpThumbNode>> thumbs; // 실제 배경 손잡이다.
    std::map<std::uint32_t,std::unique_ptr<GumpBackgroundNode>> backgrounds; // 화살표가 소유하는 실제 배경이다.
    std::map<std::uint32_t,std::unique_ptr<FloatingSpGumpNode>> costs; // 같은 실제 트리의 비용 표시 노드다.
    TextGumpState costTextState; // 한 줄 TextGump의 실제 종류 BYTE45다.
    std::unique_ptr<TextGump> costText; // 같은 조각/클립/기본 생성·수명을 사용하는 한 줄 표시기다.
    std::unique_ptr<FloatingSpGump> costGump; // 원본10.78 비용 표시의 생성/Idle/삭제다.
    GumpBackgroundAssets backgroundAssets; // 실제 모든 TYPE/SHP 헤더다.
    MarkupAssets markupAssets; // 실제 그림 조각 자산/기준점이다.
    GumpBackgroundDrawHooks activeBackground; // Draw 동안만 현재 실제 픽셀 대상에 연결된다.
    MarkupHooks activePicture; // Draw 동안만 현재 실제 그림 출력에 연결된다.
    const GumpTextDraw* activeText{}; // Draw 동안만 살아 있는 실제 글리프 출력기다.
    std::unique_ptr<GumpBackgroundCreate> backgroundCreate; // 공통 기본 생성자에 위임하는 배경 생성기다.
    std::unique_ptr<GumpBackgroundDraw> backgroundDraw; // 기존 실제 배경/질감 분배다.
    std::unique_ptr<GumpDecoration> decoration; // 기존 장식 생성/출력/수명이다.
    std::unique_ptr<Markup> pictures; // 기존 그림 조각 소유/측정/출력이다.
    std::unique_ptr<StyleTextMarkup> markup; // 기존 bracket 파서다.
    std::unique_ptr<StyleText> style; // 기존 문자열 파서/측정/출력/소멸이다.
    std::unique_ptr<StyleTextBufferStore> buffers; // 실제 제목 버퍼의 안정된 저장소다.
    std::unique_ptr<ScrollGump> slider; // 기존 Slider 값/가상 입력/부착이다.
    std::unique_ptr<ScrollGumpWidgets> sliderWidgets; // 기존 Slider/화살표/손잡이 생성/삭제다.
    std::unique_ptr<ScrollingTextGump> title; // 기존 실제 제목 줄 배치/출력이다.
    std::unique_ptr<ScrollingTextGumpWidgets> titleWidgets; // 기존 제목 생성/버퍼/입력/수명이다.
    std::unique_ptr<ScrollingTextGumpMarkup> titleMarkup; // 기존 제목 다중 줄 파서다.
    std::unique_ptr<MenuGump> menu; // 기존 메뉴 프레임/크기/controlled 스택이다.
    std::unique_ptr<MenuGumpLayout> layout; // 기존 메뉴 항목/전체 배치다.
    std::unique_ptr<MenuGumpWidgets> widgets; // 기존 실제 메뉴/장식/제목 생성이다.
    std::unique_ptr<MenuGumpControls> controls; // 기존 원본 항목/체크/제목/하위 메뉴 래퍼다.
    std::unique_ptr<MenuGumpInput> input; // 기존 선택/하위 메뉴/명령/닫기다.

    // 기존GumpFormBinding을그대로재사용하며각효과마다현재호스트/판본을검증한다.
    MenuGumpWidgetHooks FormHooks() {
        if (!hooks.objectForms) throw std::logic_error("현재메뉴 실제GumpFormHost미연결");
        MenuGumpWidgetHooks result;BindMenuGumpForms(common.create,widgetState,result,hooks.objectForms());return result;
    }

    // 모든 가상 훅은 실제 호출 때 현재 파생 저장소를 재조회한다.
    Impl(RawMenuTree supplied,const GameAssets& suppliedAssets,FontStore& suppliedFonts,RawMenuHooks suppliedHooks)
        :common(std::move(supplied)),assets(suppliedAssets),fonts(suppliedFonts),hooks(std::move(suppliedHooks)),metrics(fonts,suppliedAssets.Edition()),backgroundAssets(assets),markupAssets(assets) {
        if (common.create.collection.edition!=assets.Edition() || !common.token || !common.node || !common.attach || !common.changed || !hooks.command || !hooks.readInt || !hooks.sound || !hooks.poll || !hooks.cursor)
            throw std::invalid_argument("실제 메뉴 판본/공통 트리/Client 연결 오류");
        const auto& fort=assets.Find("fortGump");const auto backgroundType=static_cast<std::uint32_t>(fort.block+o::kFirstAssetTypeNumber);
        widgetState.backgroundType=backgroundType;widgetState.backgroundFrame=1;widgetState.objectFormType=3;
        widgetState.currentObjectFormType=[this] { if (!hooks.objectForms) throw std::logic_error("현재 메뉴 Gump TYPE 조회의 실제 Host 미연결");return hooks.objectForms().CurrentType(); }; // 첫 Reference의 인자도 생성 callback보다 먼저 현재 장기/typed Host에서 읽는다.
        helpState.backgroundType=backgroundType;helpState.backgroundFrame=0; //원본4c7160은5411c8의 fortGump TYPE와 프레임0을 Help의 공유 배경 전역에 쓴다.
        std::array<std::uint32_t,256> picturePalette{}; //원본557738 그림 치환표를 만드는 파일 팔레트 RGB다.
        // 일시 날씨 색 대신 이 자산 파일의 팔레트로 공유 그림자 표를 한 번 계산한다.
        for (std::size_t index=0;index<picturePalette.size();++index) { const auto color=assets.Palette().Color(static_cast<std::uint8_t>(index));picturePalette[index]=color.red|(static_cast<std::uint32_t>(color.green)<<8)|(static_cast<std::uint32_t>(color.blue)<<16); }
        pictureColors=BuildSpriteColorMaps(picturePalette).shadow;
        decorationState.backgroundType=backgroundType;decorationState.backgroundFrame=0;decorationState.cornerType=backgroundType;
        sliderWidgetState.defaultType=backgroundType;sliderWidgetState.defaultFrame=1; // Slider 자신의 홈/손잡이 배경은 fortGump 프레임1이다. ScrollingText의 Slider 색 인자는 SetPalette가 현재 팔레트에서 채운다.
        drawState.backgroundType=backgroundType;drawState.backgroundFrame=1;drawState.markerType=backgroundType;
        inputState.requestEvent=0x0200000d;inputState.closedEvent=0x020000be; // PE0054272c/005429ec의 초기 DWORD다.
        sliderState={0x0200002c,0x0200002f,0x0200002e,0x02000036}; // PE005427a8/b4/b0/d0의 현재 사건이다.
        titleState.changeEvent=0x02000036;titleState.stepEvent=0x0200002e;titleState.refreshEvent=0x0200001b;
        titleState.cursorEvent=0x0200003b;titleState.leftTagEvent=0x02000025;titleState.rightTagEvent=0x02000026; // PE005427e4/8c/90의 실제 사건이다.
        // 배경 생성/출력 모두 같은 실제 TYPE/SHP 공급을 사용한다.
        GumpBackgroundCreateHooks bg;bg.node=[this](auto token) { return Background(token); };
        GumpBackgroundDrawHooks bgDraw;bgDraw.node=bg.node;BindGumpBackgroundAssets(bg,bgDraw,backgroundAssets);
        bgDraw.clip=[this](auto rect) { SetGumpDrawClip(clip,rect); };bgDraw.shade=[this](auto amount) { activeBackground.shade(amount); };
        bgDraw.shape=[this](auto request) { activeBackground.shape(request); };bgDraw.fill=[this](auto rect,auto color,auto checker) { activeBackground.fill(rect,color,checker); };bgDraw.line=[this](auto line) { activeBackground.line(line); };
        backgroundCreate=std::make_unique<GumpBackgroundCreate>(common.create,common.factory,backgroundColor,std::move(bg));backgroundDraw=std::make_unique<GumpBackgroundDraw>(common.collection,clip,backgroundState,std::move(bgDraw));
        GumpDecorationHooks dh;dh.node=[this](auto token)->GumpDecorationNode* { if (auto* node=Find(islandRoots,token)) return node;if (auto* node=Find(saveFortRoots,token)) return node;if (auto* node=Find(htmlRoots,token)) return node;return Find(decorations,token); };dh.base=common.node;BindGumpDecorationAssets(dh,assets);
        dh.shape=[this](auto type,auto frame,auto point) { activeBackground.shape({type,frame,point,false}); };dh.invalidate=[this](auto rect) { common.Invalidate(rect,0); }; /*원문465e60→499370은 장식 여백을 포함한 XYWH와 flags0을 전달한다.*/
        decoration=std::make_unique<GumpDecoration>(common.create,decorationState,*backgroundCreate,*backgroundDraw,common.collection,common.lifetime,std::move(dh));
        MarkupHooks ph;BindMarkupAssets(pictureState,ph,markupAssets);ph.color=[this] { if (!activePicture.color) throw std::logic_error("메뉴 그림 실제 Draw 색표 문맥 없음");activePicture.color(); };ph.shape=[this](auto request) { activePicture.shape(request); };pictures=std::make_unique<Markup>(fragments,pictureState,std::move(ph),assets.Edition());
        StyleTextMarkupHooks mh;BindStyleTextMarkupAssets(mh,assets);BindStyleTextMarkupPalette(mh,palette);mh.sound=hooks.sound;markup=std::make_unique<StyleTextMarkup>(fragments,*pictures,markupState,std::move(mh),assets.Edition());
        StyleTextHooks sh;BindStyleTextFonts(sh,metrics);BindStyleTextPalette(sh,palette);BindMarkup(sh,*pictures);sh=markup->Hooks(std::move(sh));
        sh.textDraw=[this](auto bytes,auto point,const auto& context) { if (!activeText) throw std::logic_error("메뉴 글자 실제 Draw 문맥 없음");activeText->Draw(bytes,point,DecodeGumpTextContext(context)); };
        style=std::make_unique<StyleText>(fragments,std::move(sh),assets.Edition());StyleTextBufferHooks bh;BindStyleTextBufferFonts(bh,metrics);BindStyleTextBufferMarkup(bh,*pictures);buffers=std::make_unique<StyleTextBufferStore>(fragments,*style,std::move(bh),[](auto) {});
        costText=std::make_unique<TextGump>(common.create,costTextState,common.factory,common.lifetime,common.collection,clip,*style,
            TextGumpHooks{[this](auto token) -> TextGumpNode* { return Find(objectHints,token) ? Find(objectHints,token) : Find(plainTexts,token) ? Find(plainTexts,token) : Find(costs,token) ? Find(costs,token) : ExternalText(token); },common.node});
        if (assets.Edition()==o::OriginalEdition::Patch1078) {
            ProductionHintHooks objectHintHooks;objectHintHooks.node=[this](auto token) { return Find(objectHints,token); };objectHintHooks.now=[this] { if (!hooks.wallSeconds) throw std::logic_error("객체 안내의 실제 벽시계 미연결");return hooks.wallSeconds(); };
            objectHintHooks.allocate=[this](auto bytes) { return AllocateObjectHint(bytes); };
            objectHintHooks.constructText=[this](auto token) { costText->Construct(token,0,0,6,0); };objectHintHooks.kill=[this](auto token) { common.lifetime.Kill(token);common.changed(); };
            objectHintHooks.duplicate=[this](auto text) { if (nextHintString==0xffffffffU) throw std::overflow_error("객체 안내 문자열 토큰 소진");const auto token=++nextHintString;hintStrings.emplace(token,text);return token; };objectHintHooks.string=[this](auto token)->std::string_view { return hintStrings.at(token); };objectHintHooks.free=[this](auto token) { if (hintStrings.erase(token)!=1) throw std::logic_error("객체 안내 문자열 중복 반납"); };
            objectHintHooks.translate=[this](auto text) { if (!hooks.translate) throw std::logic_error("객체 안내의 실제 번역 미연결");return hooks.translate(text); };objectHintHooks.style=[this](auto token,auto text) { auto& n=*Find(objectHints,token);style->Parse(n.head,text,n.textContext); };objectHintHooks.fit=[this](auto token,auto x,auto y) { costText->Fit(token,x,y); };
            objectHintHooks.idle=[this](auto token,bool enabled) { common.lifetime.SetIdle(token,enabled); };objectHintHooks.bounds=[this](auto token) { return common.collection.Bounds(token); };objectHintHooks.position=[this](auto token) { return common.collection.Position(token); };objectHintHooks.draw=[this](auto head,auto point) { style->Draw(head,point); };objectHintHooks.attach=[this](auto token,float x,float y,auto parent,auto mode) { common.tree.Attach(token,x,y,parent,mode); };objectHintHooks.deleteText=[this](auto token,auto flags) { return costText->DeleteScalar(token,flags); };
            objectHint=std::make_unique<ProductionHintGump>(common.create,hintState,std::move(objectHintHooks));
            FloatingSpGumpHooks fh;fh.node=[this](auto token) { return Find(costs,token); };
            fh.now=[this] { if (!hooks.gameSeconds) throw std::logic_error("비용 표시의 실제 게임 시계 미연결");return hooks.gameSeconds(); };
            fh.allocate=[this](auto bytes) { return Allocate(bytes,3); };fh.constructText=[this](auto token) { costText->Construct(token,0,0,0,0); };
            fh.clearText=[this](auto token) { costText->Clear(token); };fh.fitText=[this](auto token) { costText->Fit(token); };
            fh.styledText=[this](auto token,std::string_view text) { auto& node=*Find(costs,token);style->Parse(node.head,text,node.textContext); };
            fh.idle=[this](auto token,bool enabled) { common.lifetime.SetIdle(token,enabled); };fh.redraw=[this](auto token,bool erase) { Redraw(token,erase); };
            fh.kill=[this](auto token) { common.lifetime.Kill(token); };fh.attach=common.attach;
            fh.reference=[this](auto token,auto object) { widgets->Reference(token,object);auto* node=common.node(token);if (!node) throw std::logic_error("비용 표시 객체 연결 뒤 현재 Gump 없음");node->flags|=0x2000U; }; // 원본464540의4644e0→월드 투영 비트 순서이며 같은 실제 Form/등록표를 쓴다.
            fh.deleteText=[this](auto token,auto flags) { return costText->DeleteScalar(token,flags); };costGump=std::make_unique<FloatingSpGump>(common.create,std::move(fh));
            MetaImageGumpHooks meta;meta.node=[this](auto token) { return Find(metaImages,token); };meta.attach=[this](auto token,float x,float y,auto parent,auto mode) { common.tree.Attach(token,x,y,parent,mode); };
            meta.position=[this](auto token) { return common.collection.Position(token); };meta.color=[this](auto color) { activeMetaImage.color(color); };meta.draw=[this](auto request) { activeMetaImage.draw(request); };
            metaImage=std::make_unique<MetaImageGump>(common.create,common.factory,std::move(meta));metaDisabled=BuildProductionColorMaps(picturePalette).disabled;
            MetaImageListHooks list;list.node=[this](auto token) { return Find(imageLists,token); };list.image=[this](auto token) { return Find(metaImages,token); };list.createImage=[this](RawImage& image) { return CreateMeta(image); };
            list.attach=common.attach;list.baseAttach=[this](auto token,float x,float y,auto parent,auto mode) { common.tree.Attach(token,x,y,parent,mode); };list.push=[this](auto token) { common.tree.Push(token); };
            list.kill=[this](auto token) { common.lifetime.Kill(token); };list.destructBase=[this](auto token) { common.lifetime.DestructBase(token); };list.bounds=[this](auto token) { return common.collection.Bounds(token); };
            list.redraw=[this](auto token,bool erase) { Redraw(token,erase); };list.notify=[this](auto token,auto event,auto first,auto second) { static_cast<void>(common.events.Bubble(token,event,first,second)); };
            list.green=[this] { return palette.basic[2]; };list.fill=[this](auto rect,auto color) { activeImageListFill(rect,color); };imageList=std::make_unique<MetaImageList>(common.create,common.factory,std::move(list));
        }
        ScrollGumpHooks sl;sl.node=[this](auto token) { return Find(sliders,token); };sl.thumbNode=[this](auto token) { return Find(thumbs,token); };sl.baseNode=common.node;sl.push=[this](auto token) { common.tree.Push(token); };sl.attach=common.attach;sl.redraw=[this](auto token,bool erase) { Redraw(token,erase); };sl.poll=hooks.poll;
        slider=std::make_unique<ScrollGump>(common.create,sliderState,common.tree,common.collection,common.events,common.input,std::move(sl));
        ScrollGumpWidgetHooks sw;sw.node=[this](auto token) { return Find(sliders,token); };sw.arrow=[this](auto token) { return Find(arrows,token); };sw.thumb=[this](auto token) { return Find(thumbs,token); };sw.base=common.node;
        sw.allocate=[this](auto bytes) { return Allocate(bytes,2); };sw.attach=common.attach;sliderWidgets=std::make_unique<ScrollGumpWidgets>(common.create,sliderWidgetState,common.factory,common.stones,*backgroundCreate,*slider,common.lifetime,std::move(sw));
        ScrollingTextGumpHooks th;th.node=[this](auto token) { return Find(titles,token); };th.baseNode=common.node;th.redraw=[this](auto token,bool erase) { Redraw(token,erase); };BindScrollingTextBuffers(th,*buffers);BindScrollingTextSlider(th,*slider);
        title=std::make_unique<ScrollingTextGump>(common.create,common.collection,clip,fragments,*style,std::move(th));
        ScrollingTextGumpWidgetHooks tw;tw.node=[this](auto token) { return Find(titles,token); };tw.slider=[this](auto token) { return Find(sliders,token); };tw.base=common.node;
        tw.allocate=[this](auto bytes) { return Allocate(bytes,1); };tw.push=[this](auto token) { common.tree.Push(token); };tw.attach=common.attach;tw.redraw=[this](auto token,bool erase) { Redraw(token,erase); };tw.cursor=hooks.cursor;
        titleWidgets=std::make_unique<ScrollingTextGumpWidgets>(common.create,titleState,common.factory,common.tree,common.lifetime,common.events,common.input,fragments,*buffers,*title,*sliderWidgets,std::move(tw));
        titleMarkup=std::make_unique<ScrollingTextGumpMarkup>(*title,*style,*pictures,*markup,ScrollingTextGumpMarkupHooks{[this](auto token) { return Find(titles,token); },common.node});
        MenuGumpHooks gm;gm.node=[this](auto token) { return Find(menus,token); };gm.baseNode=common.node;gm.push=[this](auto token) { common.tree.Push(token); };gm.pop=[this](auto token) { const auto* node=common.node(token);common.attach(token,node->x,node->y,0,0); };gm.attach=common.attach;
        BindMenuGumpObjectAttach(gm,[this](std::uint32_t token) { return menus.contains(token) ? widgets.get() : nullptr; });
        gm.redraw=[this](auto token,auto erase) { Redraw(token,erase); };gm.baseRedraw=[this](auto token,bool erase) { common.RedrawBase(token,erase); };menu=std::make_unique<MenuGump>(common.create,menuState,common.lifetime,std::move(gm));
        MenuGumpLayoutHooks lh;lh.node=[this](auto token) { return Find(menus,token); };lh.baseNode=common.node;lh.push=[this](auto token) { common.tree.Push(token); };lh.attach=common.attach;BindMenuLayoutText(lh,metrics);BindMenuLayoutStyleText(lh,*style);BindMenuTitleLayout(lh,*title);
        layout=std::make_unique<MenuGumpLayout>(common.create,*menu,std::move(lh));MenuGumpWidgetHooks mw;mw.node=[this](auto token) { return Find(menus,token); };mw.base=common.node;mw.allocate=[this](auto bytes) { return Allocate(bytes,0); };mw.attach=common.attach;
        mw.objectForm=[this](std::uint32_t type,std::uint32_t flags) { return FormHooks().objectForm(type,flags); };
        mw.formOwner=[this](std::uint32_t form,std::uint32_t owner) { FormHooks().formOwner(form,owner); };
        mw.formObject=[this](std::uint32_t form,std::uint32_t object,std::uint32_t flags) { FormHooks().formObject(form,object,flags); };
        mw.selectionNotice=[](auto,auto) { throw std::logic_error("메뉴 선택 외부 callback 미연결"); };widgets=std::make_unique<MenuGumpWidgets>(common.create,menuState,widgetState,*backgroundCreate,*decoration,*titleWidgets,*layout,*style,common.lifetime,common.collection,common.tree,std::move(mw));
        MenuGumpControlHooks ch;ch.node=[this](auto token) { return Find(menus,token); };ch.base=common.node;ch.readInt=hooks.readInt;controls=std::make_unique<MenuGumpControls>(common.create,menuState,*menu,*layout,*titleMarkup,std::move(ch));
        MenuGumpInputHooks ih;ih.node=[this](auto token) { return Find(menus,token); };ih.base=common.node;
        ih.broadcast=[this](auto token,auto event,auto first,auto second) { Broadcast(token,event,first,second); };ih.handle=[this](auto token,auto event,auto first,auto second) { return Handle(token,event,first,second); };ih.push=[this](auto token) { common.tree.Push(token); };ih.attach=common.attach;
        ih.redraw=[this](auto token,auto erase) { Redraw(token,erase); };ih.command=hooks.command;ih.sound=hooks.sound;ih.invalidate=[this](auto rect) { common.Invalidate(rect,0); }; /*원문476e00→499370은 현재 선택 행/compact 전체의 flags0을 전달한다.*/input=std::make_unique<MenuGumpInput>(common.create,inputState,*menu,common.collection,common.events,common.lifetime,common.tree,std::move(ih));
    }
    // 현재 토큰을 소유한 외부 파생을 등록 순서대로 조회하며 다른 UI의 수명을 바꾸지 않는다.
    const RawMenuExternalGumps* External(std::uint32_t token) const {
        if (commonButtons.owns && commonButtons.owns(token)) return &commonButtons; //메인 버튼과 자식 배경도 GIF/메뉴와 같은 전역 깊이 정렬에서 한 번 출력한다.
        // 등록하지 않은 슬롯과 비소유 노드는 그대로 다음 처리기로 넘긴다.
        for (const auto& [slot,externalHooks]:external) if (externalHooks.owns && externalHooks.owns(token)) return &externalHooks;
        for (const auto& [registration,externalHooks]:ownedExternal) if (externalHooks.owns(token)) return &externalHooks; // 살아 있는 각 HUD의 같은 파생만 조회한다.
        return nullptr;
    }
    // 외부 TextGump만 같은 한 줄 글자 처리기에 빌린다.
    TextGumpNode* ExternalText(std::uint32_t token) const {
        // 생산 글자와 다른 파생을 같은 노드로 잘못 분류하지 않는다.
        for (const auto& [slot,externalHooks]:external) if (externalHooks.text) if (auto* node=externalHooks.text(token)) return node;
        for (const auto& [registration,externalHooks]:ownedExternal) if (externalHooks.text) if (auto* node=externalHooks.text(token)) return node; // 새/이전 생산 글자를 동일 StyleText에 공급한다.
        return nullptr;
    }
    // 같은0xd8 요청도 제목·Slider·손잡이는 호출 계층에 따라 구별한다.
    std::uint32_t Allocate(std::size_t bytes,int context) {
        const auto token=common.token();
        if (bytes==0xb90) menus.emplace(token,std::make_unique<MenuGumpNode>());
        else if (bytes==0xc4) decorations.emplace(token,std::make_unique<GumpDecorationNode>());
        else if (bytes==0xd8 && context==0) titles.emplace(token,std::make_unique<ScrollingTextGumpNode>());
        else if (bytes==0xd8 && context==1) sliders.emplace(token,std::make_unique<ScrollGumpNode>());
        else if ((bytes==0xd8 || bytes==0xd4) && context==2) thumbs.emplace(token,std::make_unique<ScrollGumpThumbNode>());
        else if (bytes==0x178) arrows.emplace(token,std::make_unique<ScrollGumpArrowNode>());
        else if (bytes==0x38 && context==1) return token;
        else if (bytes==0xb8 && context==3) costs.emplace(token,std::make_unique<FloatingSpGumpNode>());
        else throw std::logic_error("원본 메뉴 파생 할당 크기/문맥 오류");if (metaAllocating) metaOwned.insert(token);return token;
    }
    // Native new의 현재 생성 위치에 따라 같은 크기라도 올바른 실제 파생 저장소를 만든다.
    std::uint32_t AllocateNs(std::size_t bytes) {
        if (bytes==0xd8 && !nsRootAllocation) { const auto token=Allocate(bytes,0);nsOwned.insert(token);return token; }
        if (bytes==0xb8) { const auto token=common.token();backgrounds.emplace(token,std::make_unique<GumpBackgroundNode>());nsOwned.insert(token);return token; }
        if (bytes==0x170) { const auto token=AllocateHelp(bytes);nsOwned.insert(token);return token; }
        const auto token=common.token();
        if (bytes==0xd8 && nsRootAllocation) { nsRootAllocation=false;nsRoots.emplace(token,std::make_unique<HudNsInfoNode>()); }
        else if (bytes==0xbc) nsPlayers.emplace(token,std::make_unique<HudPlayerInfoNode>());
        else if (bytes==0x16c) nsBattles.emplace(token,std::make_unique<HudBattleInfoNode>());
        else if (bytes==0xc8) nsButtons.emplace(token,std::make_unique<HudPlayerButtonNode>());
        else if (bytes==0xa4) plainTexts.emplace(token,std::make_unique<TextGumpNode>());
        else throw std::logic_error("NSInfo 실제 파생 할당 크기/문맥 오류");nsOwned.insert(token);return token;
    }
    // 원문 전역은 실제 고정 소유자를 사용 시점마다 읽으며 배경/색/TYPE는 공통 UI에서 읽는다.
    std::uint32_t NsRead(std::uint32_t address) const {
        auto& value=*nsContext->globals;
        switch (address) {
        case 0x540421:return value.nsKind;case 0x540440:return value.playerKind;case 0x540457:return value.battleKind;
        case 0x5467b8:return value.zone;case 0x540bac:return value.zoneFormat;case 0x593150:return value.current;
        case 0x542714:return value.leaveMenuCommand;case 0x542960:return metaPlayerState.viewInfo; //자기메뉴/다른Player메뉴가같은실제ViewInfo명령을읽는다.
        case 0x54278c:return titleState.leftTagEvent;case 0x542790:return titleState.rightTagEvent;case 0x5429dc:return value.kickoffCommand; //실제 다중줄 행과 추방 확인 메뉴가 같은 현재 명령을 공유한다.
        case 0x542b80:return value.sortOptionsCommand;case 0x542b7c:return value.setOptionCommand;case 0x5429e0:return value.excludeTypeCommand;case 0x5429e4:return value.restoreTypeCommand;
        case 0x5412d0:case 0x54126c:case 0x5411e8:case 0x5411ec:case 0x5411f0:case 0x5411a8:case 0x541240:case 0x54123c:case 0x541280:case 0x541298:case 0x5412b0:case 0x54117c:case 0x5412f8:if (!nsContext->menuType) throw std::logic_error("메타메뉴 현재TYPE별칭 장치 미연결");return nsContext->menuType(address); //다른일반배경/색전역과현재Session의TYPE별칭을구별한다.
        case 0x54db4c:return std::bit_cast<std::uint32_t>(value.serverSelection);case 0x594fc8:return nsContext->storage->ownerMode.challenge;case 0x595344:return nsContext->gameplay->player.playerKnown;
        default:return nsContext->read(address);
        }
    }
    // 원문 세 정적 키와 같은 현재 번역/서버 버퍼/공유 형식 고리를 구별한다.
    std::string NsText(std::uint32_t token,bool original=false) const {
        if (!original) { const auto found=nsTranslated.find(token);if (found!=nsTranslated.end()) return found->second; }
        switch (token) {
        case 0x50c894:return "~w~E%s\nPlayers in Zone %d\n";case 0x50cd3c:return "~r~EBATTLEMASTER";case 0x50cd2c:return "Start Battle";
        case 0x594970: { const auto& value=nsContext->globals->serverName;return {value.data(),static_cast<std::size_t>(std::find(value.begin(),value.end(),'\0')-value.begin())}; }
        default:return std::string(nsContext->text(token));
        }
    }
    // LOOK/HELP 문자열을 같은 노드에 소유하고 원문464ed0/464f80의1000/200 플래그를 함께 갱신한다.
    // 빈 LOOK는1000을 끄고 빈 HELP는200을 유지하며, 문자열 교체는 기존 호스트 소유권 정책을 따른다.
    void SetNodeHelp(std::uint32_t token,std::string_view text,bool word) {
        text=text.substr(0,text.find('\0')); // 원문 C 문자열의 첫 NUL 뒤는 제목/주제로 소유하지 않는다.
        auto* node=common.node(token);if (!node) throw std::out_of_range("도움말 실제 노드 없음");auto& pointer=word ? node->alternateTextPointer:node->textPointer;helpStrings.erase(pointer);pointer=0;
        if (text.empty()) { if (!word) node->flags&=~0x1000U;return; } // 빈 HELP는 기존200 비트를 지우지 않고 포인터만 반납한다.
        node->flags|=word ? 0x200U : 0x1000U; // 공통 입력 필터가 설치된 도움말 노드의 우클릭 좌표를 검사하게 한다.
        if (nextHelpString==0x61ffffffU) throw std::overflow_error("도움말 문자열 주소 영역 소진");const auto value=++nextHelpString;helpStrings.emplace(value,text);pointer=value;
    }
    // 같은현재Session의실제표/식별자와공통controlled스택으로전체Player메뉴를작성한다.
    std::uint32_t BuildMetaPlayerMenu(std::uint32_t subscriber) {
        if (!nsContext || !nsContext->identity || !nsContext->playerMenuHooks) throw std::logic_error("메타 Player 메뉴의 실제 Client 공장 미연결");auto identity=nsContext->identity();PlayerMenuHooks h;nsContext->playerMenuHooks(h);h.translate=nsContext->translate;BindPlayerMenuControls(h,*widgets,*controls,*menu);
        auto& session=nsContext->gameplay->RequireSession();RawPlayerMenu player(identity,session.Alliances(),session.HiddenPlayers(),nsContext->storage->priestOwnerState,metaPlayerState,std::move(h));return player.Open(subscriber);
    }
    // 원문4785f0은기존팝업을강제닫거나객체메뉴를두번부착하지않는다.
    void OpenMetaParticipant(std::uint32_t participant,ScreenPoint point) {
        if (!nsContext || !nsContext->challenge) throw std::logic_error("메타 참가자 메뉴의 실제 CS 미연결");if (menuState.index) throw std::logic_error("메타 참가자 메뉴의 기존 controlled 스택 잔류");const auto record=nsContext->challenge->Participant(participant);std::uint32_t opened{};NativeMetaPlayerMenuHooks h;
        h.subscriber=[this] { return nsContext->gameplay->Subscribers()->MySubscriber(); };h.root=[this] { return common.create.entries[0]; };h.command=[this](auto address) { return NsRead(address); };h.translate=nsContext->translate;h.beginFancy=[this] { widgets->BeginFancy(); };h.title=[this](auto text) { controls->AddTitle(text); };
        h.item=[this](auto text,auto command,auto parameter) { controls->AddText(text,command,parameter,true,true,false); };h.attachCurrentObject=[this,&opened](auto object,auto x,auto y) { const auto token=menu->Current();menu->AttachObjectCurrent(object,x,y);opened=token; };h.playerMenu=[this](auto subscriber) { return BuildMetaPlayerMenu(subscriber); };
        h.attachObject=[this,&opened](auto token,auto object,float x,float y,auto parent,auto mode) { widgets->AttachObject(token,object,x,y,parent,mode);opened=token; };netstorm::client::OpenMetaParticipantMenu(record,point.x,point.y,h);if (menuState.index) throw std::logic_error("메타 참가자 메뉴 부착 뒤 controlled 스택 잔류");popup=opened;common.changed();
    }
    // 선택된메타분기만실제CS owner를요구하고현재모드/known/owner주소를빌린다.
    HudNsInfoMetaGlobals NsMetaGlobals() const {
        if (!nsContext || !nsContext->challenge) throw std::logic_error("NSInfo 메타의 실제 CS owner 미연결");return {*nsContext->challenge,*nsContext->globals,nsContext->storage->ownerMode.challenge,nsContext->gameplay->player.playerKnown,nsContext->gameplay->player.battleOwner};
    }
    // 별도UI복사본없이같은파생노드/버퍼·StyleText/서버문자열·실제Pool/TYPE를연결한다.
    HudNsInfoMetaHooks NsMetaHooks() {
        HudNsInfoMetaHooks h;h.root=[this](auto token)->HudNsInfoNode& { const auto found=Find(nsRoots,token);if (!found) throw std::out_of_range("NSInfo 메타 루트 저장소 없음");return *found; };
        h.player=[this](auto token)->HudPlayerInfoNode& { const auto found=Find(nsPlayers,token);if (!found) throw std::out_of_range("NSInfo 메타 PlayerInfo 저장소 없음");return *found; };
        h.battle=[this](auto token)->HudBattleInfoNode& { const auto found=Find(nsBattles,token);if (!found) throw std::out_of_range("NSInfo 메타 BattleInfo 저장소 없음");return *found; };
        h.node=[this](auto token)->GumpCreateNode& { auto* node=common.node(token);if (!node) throw std::out_of_range("NSInfo 메타 실제 공통 노드 없음");return *node; };
        h.textFlags=[this](auto token)->std::uint32_t& { return titles.at(token)->textFlags; };h.readyButton=[this](auto token)->HudPlayerButtonNode& { return *nsButtons.at(token); };h.enabled=nsContext->enabled;h.value=nsContext->value;
        h.scrollable=[this](auto token,auto value) { titleWidgets->SetScrollable(token,value); };h.slider=[this](auto token,auto value) { titleWidgets->SetSlider(token,value); };
        h.description=[this](auto type) { const auto text=nsContext->translate(nsContext->storage->types.at(type).description);if (text.size()>=80) throw std::out_of_range("메타 제외 TYPE 설명의 실제80BYTE 복사 범위");if (!nsContext->substitute) throw std::logic_error("메타 제외 TYPE 설명의 실제 설정치환 미연결");const auto value=nsContext->substitute(text);if (value.size()>=80) throw std::out_of_range("메타 제외 TYPE 설명의 실제80BYTE 치환 범위");return value; }; //같은현재TYPE+18설명/현재언어/Config를실제선택위치에서사용한다.
        h.requestTop=[this](auto token) { title->RequestScroll(token,0); };h.fitContent=[this](auto token) { title->FitContent(token,0,0); };h.appendDefault=[this](auto token,std::string_view text) { const std::string bytes(text);title->AppendText(token,{bytes.data(),bytes.size()+1},-1,0); };
        h.rankPicture=[this](auto rank) {
            const auto count=[this](auto letter) { const auto kind=assets.Find("icon").block+o::kFirstAssetTypeNumber;return nsContext->storage->frames.at(kind).Run(letter).count; }; //매getter마다같은현재TYPE B/C개수를다시읽는다.
            o::ChatManagerPrefixHooks prefix;prefix.minorCount=[count] { return count('B'); };prefix.maximumRank=[count] { const auto minor=static_cast<std::uint32_t>(count('B')),major=static_cast<std::uint32_t>(count('C'));return std::bit_cast<std::int32_t>(minor*major-1U); };prefix.assertion=[](auto line) { std::clog<<"PlayerInfo 랭크 원문 진단:"<<line<<'\n'; };
            std::array<std::uint8_t,256> output,temporary;const auto result=o::ChatPrefixIcons(output,temporary,rank,prefix);const auto end=std::find(result.begin(),result.end(),std::uint8_t{});if (end==result.end()) throw std::out_of_range("PlayerInfo 랭크 실제 NUL 없음");return std::string(reinterpret_cast<const char*>(result.data()),static_cast<std::size_t>(end-result.begin()));
        };
        h.push=[this](auto token) { common.tree.Push(token); };h.attach=common.attach;h.fitHeight=[this](auto token) { title->FitHeight(token); };
        h.replace=[this](auto token,std::string_view text) { const std::string bytes(text);title->ReplaceText(token,{bytes.data(),bytes.size()+1},0); };h.parse=[this](auto token,auto text) { titleMarkup->Parse(token,text); };h.wrap=[this](auto token,auto wrap) { titleWidgets->SetWrap(token,wrap); };
        h.append=[this](auto token,std::string_view text,const auto& context,auto metadata) { const std::string bytes(text);title->AppendText(token,{bytes.data(),bytes.size()+1},context,-1,metadata); };h.read=[this](auto address) { return NsRead(address); };
        h.objectOwner=[this](auto sid) { if (sid>65535U || sid>=nsContext->storage->pool.Capacity()) throw std::out_of_range("NSInfo 참가자 SID의 실제 Pool 범위");return std::uint32_t(nsContext->storage->pool.Slot(o::Sid{static_cast<std::uint16_t>(sid)})[0x22]); };
        h.weight=[this](auto core) { o::CoreTechnologyWeightHooks weight;weight.count=[this] { return static_cast<std::int32_t>(nsContext->storage->types.size()); };weight.type=[this](auto index) { const auto& type=nsContext->storage->types.at(static_cast<std::size_t>(index));return o::CoreTechnologyWeightType{type.techBitIndex,type.level}; };return o::CoreTechnologyWeight(core,weight); };
        h.header=[this](bool battle) {
            const auto format=nsContext->translate(battle ? "~w~E%s\nPlayers in Battle (Zone %d)\n":NsText(nsContext->globals->zoneFormat,true));const auto zone=std::bit_cast<std::int32_t>(nsContext->globals->zone);const std::string server(nsContext->globals->ResolveServerName(nsContext->translate));
            std::array<char,256> text;const auto length=std::snprintf(text.data(),text.size(),format.c_str(),server.c_str(),zone);if (length<0 || static_cast<std::size_t>(length)>=text.size()) throw std::out_of_range("NSInfo 메타 제목의 실제256BYTE 범위");return std::string(text.data(),static_cast<std::size_t>(length));
        };h.translate=[this](auto text) { return nsContext->translate(text); };h.helpText=[this](auto token,auto text) { SetNodeHelp(token,text,false); };h.helpWord=[this](auto token,auto text) { SetNodeHelp(token,text,true); };return h;
    }
    // 전체 원문 생성자는 기존 실제 하위 처리기에만 연결한다. 메타자식후속은각선택위치에서요구한다.
    void BindNs(RawNsInfoContext context) {
        if (!context.globals || !context.gameplay || !context.storage || !context.read || !context.translate || !context.storeText || !context.text || !context.constructButton || assets.Edition()!=o::OriginalEdition::Patch1078 || context.storage->Source()!=&assets) throw std::invalid_argument("NSInfo의 실제 Client/자산/문자열 연결 불일치");
        if (nsContext) { if (context.globals!=nsContext->globals || context.gameplay!=nsContext->gameplay || context.storage!=nsContext->storage) throw std::logic_error("NSInfo 실제 소유자 교체 전 정리 필요");return; }
        nsContext=std::move(context);HudNsInfoCreateHooks h;
        h.node=[this](auto token) { return Find(nsRoots,token); };h.player=[this](auto token) { return Find(nsPlayers,token); };h.battle=[this](auto token) { return Find(nsBattles,token); };h.button=[this](auto token) { return Find(nsButtons,token); };h.base=common.node;
        h.textFlags=[this](auto token)->std::uint32_t& { return titles.at(token)->textFlags; };h.buttonFlags=[this](auto token)->std::uint32_t& { return nsButtons.at(token)->buttonFlags; };
        h.read=[this](auto address) { return NsRead(address); };h.allocate=[this](auto bytes) { return AllocateNs(bytes); };h.baseConstruct=[this](auto token,auto kind,float width,float height,auto flags) { common.factory.Construct(token,kind,width,height,flags); };
        h.background=[this](auto token,float width,float height,auto flags,auto padding,auto type,auto frame) { return backgroundCreate->Construct(token,width,height,flags,padding,type,frame); };
        h.scroll=[this](auto token,auto width,auto height,auto font,auto color) { return titleWidgets->Construct(token,width,height,font,color); };h.text=[this](auto token,auto width,auto height,auto font,auto color) { return costText->Construct(token,width,height,font,color); };
        h.buttonBase=[this](auto token,auto width,auto height,auto flags) { nsContext->constructButton(token,width,height,flags); };
        h.stone=[this](auto token,auto width,auto height,auto label,auto color,auto context) { if (context) throw std::logic_error("NSInfo 돌 버튼의 비null 원본 문맥 미연결");const auto value=NsText(label);return common.stones.Construct(token,width,height,value.c_str(),color,nullptr); }; // 이 원문 생성자의 여섯째 인자는 항상 null이다.
        h.scrollable=[this](auto token,auto value) { titleWidgets->SetScrollable(token,value); };h.slider=[this](auto token,auto value) { titleWidgets->SetSlider(token,value); };h.wrap=[this](auto token,auto value) { titleWidgets->SetWrap(token,std::bit_cast<std::int32_t>(value)); };
        h.parseScroll=[this](auto token,auto text) { titleMarkup->Parse(token,NsText(text)); };h.parseText=[this](auto token,auto text) { auto& node=*plainTexts.at(token);style->Parse(node.head,NsText(text),node.textContext); };
        h.fitText=[this](auto token,auto width,auto height) { costText->Fit(token,std::bit_cast<std::int32_t>(width),std::bit_cast<std::int32_t>(height)); };h.fitStone=[this](auto token) { common.stones.FitToText(token); };
        h.attach=common.attach;h.baseAttach=[this](auto token,float x,float y,auto parent,auto mode) { common.tree.Attach(token,x,y,parent,mode); };
        h.translate=[this](auto token) { nsTranslated[token]=nsContext->translate(NsText(token,true));return token; };h.type=[this](auto type) { if (type>=assets.TypeTable().Types().size()) throw std::out_of_range("NSInfo 실제 TYPE 범위");return 0x100000U+type; }; // 유효한 실제 TYPE0도 비null인 같은 논리 레코드 토큰이다.
        h.serverName=[this] { nsContext->globals->ResolveServerName(nsContext->translate);return 0x594970U; };
        h.formatZone=[this](auto format,auto server,auto zone) { const auto fmt=NsText(format),name=NsText(server);const auto size=std::snprintf(nullptr,0,fmt.c_str(),name.c_str(),zone);if (size<0) throw std::runtime_error("NSInfo 원본 zone 형식 오류");std::string value(static_cast<std::size_t>(size)+1,'\0');std::snprintf(value.data(),value.size(),fmt.c_str(),name.c_str(),zone);value.resize(size);return nsContext->storeText(value); };
        h.assertion=[](auto line) { throw std::logic_error("NSInfo 원본 진단: "+std::to_string(line)); };h.metamapLayout=[this](auto kind,auto token) { if (kind==HudNsInfoChild::Player) LayoutMetaPlayerInfo(token,NsMetaGlobals(),NsMetaHooks());else LayoutMetaBattleInfo(token,NsMetaGlobals(),NsMetaHooks()); }; //두자식의전체본문도같은CS/공통UI에연결한다.메타입력/특수버튼Draw는별도후속이다.
        nsCreate=std::make_unique<HudNsInfoCreate>(nsContext->globals->current,std::move(h));HudNsInfoHooks geometry;
        geometry.node=[this](auto token) { return Find(nsRoots,token); };geometry.base=common.node;geometry.baseAttach=[this](auto token,float x,float y,auto parent,auto mode) { common.tree.Attach(token,x,y,parent,mode); };geometry.push=[this](auto token) { common.tree.Push(token); };geometry.attach=common.attach;
        geometry.metamapLayout=[this](auto token) { LayoutMetaNsInfo(token,NsMetaGlobals(),NsMetaHooks()); }; //일반앞단/관문뒤원문루트본문을같은실제배치장치로실행한다.
        nsGeometry=std::make_unique<HudNsInfo>(HudNsInfoModeView{[this] { return NsRead(0x594fc8); },[this] { return NsRead(0x595344); }},std::move(geometry));
    }
    // 같은 현재 자식 serial/버튼 DWORD·CS/옵션과 실제 controlled 메뉴/두 송신 장치를 연결한다.
    std::uint32_t NsPlayerHandle(std::uint32_t token,std::uint32_t event,std::uint32_t first,std::uint32_t second) {
        NativePlayerInfoInputHooks h;h.command=[this](auto address) { return NsRead(address); };h.serial=[this](auto child) { auto* node=common.node(child);if (!node) throw std::out_of_range("PlayerInfo 입력의 실제 자식 없음");return node->serial; };h.buttonValue=[this](auto child) { return nsButtons.at(child)->value; };
        h.owner=[this] { return nsContext->gameplay->player.battleOwner; };h.subscriber=[this] { return nsContext->gameplay->Subscribers()->MySubscriber(); };h.participant=[this](auto index) { if (!nsContext->challenge) throw std::logic_error("PlayerInfo 입력의 실제 CS 미연결");return nsContext->challenge->Participant(index); };h.battle=[this](auto index) { if (!nsContext->challenge) throw std::logic_error("PlayerInfo 입력의 실제 전투 CS 미연결");return nsContext->challenge->Battle(index); };
        h.auxiliary=[this](auto value) { nsContext->gameplay->StateAuxFC4()=value; };h.status=nsContext->status;h.data=nsContext->sendData;h.translate=nsContext->translate;h.beginMenu=[this] { widgets->BeginFancy(); };h.title=[this](auto text) { controls->AddTitle(text); };h.item=[this](auto text,auto command,auto parameter) { controls->AddText(text,command,parameter,true,true,false); };
        h.attachMenu=[this] { const auto current=menu->Current(),root=common.create.entries[0];const auto point=nsContext->gameplay->selection.mouse;menu->AttachCurrent(point.x,point.y,root);popup=current;common.changed(); };return HandleNativePlayerInfo(*nsPlayers.at(token),event,first,second,h);
    }
    // 다섯메뉴는실제현재TYPE/Deck·번역정체성과같은controlled스택을사용한다.
    NativeBattleInfoMenuHooks NsBattleMenuHooks() {
        NativeBattleInfoMenuHooks h;h.read=[this](auto address) { return NsRead(address); };h.translate=nsContext->translate;h.choice=nsContext->optionChoice;
        h.value=[this](std::span<const std::uint8_t> options,auto index) { const auto at=std::bit_cast<std::uint32_t>(index);if (at>=options.size()) throw std::out_of_range("BattleInfo 현재 선택 BYTE 범위");if (!nsContext->optionChoice) throw std::logic_error("BattleInfo 실제 선택/Xlat 장치 미연결");return nsContext->optionChoice(index,options[at]); };
        h.beginFancy=[this] { widgets->BeginFancy(); };h.beginVertical=[this] { widgets->BeginVertical(0); };h.title=[this](auto text) { controls->AddTitle(text); };h.item=[this](auto text,auto command,auto parameter,bool enabled) { controls->AddText(text,command,parameter,true,enabled,false); };h.take=[this] { return menu->TakeCurrent(); };h.submenu=[this](auto text,auto child) { controls->AddSubmenu(text,child); };
        h.attach=[this] { const auto current=menu->Current(),root=common.create.entries[0];const auto point=nsContext->gameplay->selection.mouse;menu->AttachCurrent(point.x,point.y,root);popup=current;common.changed(); };
        h.typeCount=[this] { return static_cast<std::int32_t>(nsContext->storage->types.size()); };h.type=[this](auto type)->const o::RiftTypeRecord& { return nsContext->storage->types.at(type); };h.types=[this] { return std::span<const o::RiftTypeRecord>(nsContext->storage->types); };h.globallyExcluded=nsContext->globallyExcluded;h.description=NsMetaHooks().description;
        h.knowledge=[this,description=h.description](auto type) {
            const auto mana=BindAiTypeRequiredEnergy(assets,nsContext->storage->types);KnowledgeRecord record;record.type=type;record.available=true;record.mana=mana(type);record.description=description(type);record.inProduction=nsContext->gameplay->RequireSession().Production().Contains(type);
            if (record.mana.size()>9 || record.description.size()>81) throw std::out_of_range("BattleInfo 실제112BYTE 지식 행 문자열 범위");return record; //492960(type,0,1)의고정가용1과실제F760→F4D0 Deck조회다.
        };return h;
    }
    // 현재BattleInfo노드/CS와실제다섯메뉴·같은67h/가상Push·Attach를원문부모에연결한다.
    std::uint32_t NsBattleHandle(std::uint32_t token,std::uint32_t event,std::uint32_t first,std::uint32_t second) {
        bool reattached{}; // 실제 재부착 명령은 바뀐 형제 링크로 같은 패널을 재방문하기 전에 이 UI 경계에서 소비한다.
        NativeBattleInfoInputHooks h;h.metamap=[this] { return NsRead(0x594fc8); };h.battle=[this](auto index) { if (!nsContext->challenge) throw std::logic_error("BattleInfo 입력의 실제CS 미연결");return nsContext->challenge->Battle(index); };h.command=[this](auto address) { return NsRead(address); };h.serial=[this](auto child) { auto* node=common.node(child);if (!node) throw std::out_of_range("BattleInfo 입력의 실제 제목 노드 없음");return node->serial; };
        h.guySound=[this] { if (!hooks.sound) throw std::logic_error("BattleInfo 실제guy.wav 장치 미연결");hooks.sound("guy.wav"); };h.data=nsContext->sendData;h.push=[this](auto target) { common.tree.Push(target); };h.attach=[this,&reattached](auto target,auto x,auto y,auto parent,auto mode) { common.attach(target,x,y,parent,mode);reattached=true; }; // 정상 부착이 끝난 경우만 같은 UI 사건의 소비를 표시한다.
        h.sortMenu=[this](auto& node) { BuildBattleSortMenu(node,NsBattleMenuHooks()); };h.optionsMenu=[this](auto& node,auto options) { BuildBattleOptionsMenu(node,options,NsBattleMenuHooks()); };h.optionMenu=[this](auto&,auto options,auto index) { BuildBattleOptionMenu(options,index,NsBattleMenuHooks()); };h.excludeMenu=[this](auto&,auto) { BuildBattleExcludeMenu(NsBattleMenuHooks()); };h.removeMenu=[this](auto type) { BuildBattleRemoveMenu(type,NsBattleMenuHooks()); };const auto result=HandleNativeBattleInfo(token,*nsBattles.at(token),event,first,second,h);return result ? result:reattached ? 1U:0U; // 독립 원문 반환은 보존하고 실제 C++ 트리의 재부착 사건만 여기서 종료한다.
    }
    // 세NSInfo파생입력은같은실제저장소와각전체원문반환/관문을사용한다.
    std::uint32_t NsHandle(std::uint32_t token,std::uint32_t event,std::uint32_t first,std::uint32_t second) {
        if (nsRoots.contains(token)) {
            NativeNsInfoInputHooks h;h.command=[this](auto address) { return NsRead(address); };h.roster=[this](auto row) { return nsContext->globals->rosterOrder.at(row); };
            h.participant=[this](auto index)->std::span<const std::uint8_t> { if (!nsContext->challenge) throw std::logic_error("NSInfo 루트 입력의 실제 CS 미연결");return nsContext->challenge->Participant(index); };h.mouse=[this] { return nsContext->gameplay->selection.mouse; };h.menu=[this](auto index,auto point) { OpenMetaParticipant(index,point); };
            h.center=nsContext->center;h.status=nsContext->status;h.kickoffSound=nsContext->kickoffSound;h.base=[this,token](auto original,auto a,auto b) { return BaseHelp(token,original,a,b); };return HandleNativeNsInfo(event,first,second,h);
        }
        if (nsPlayers.contains(token)) return NsPlayerHandle(token,event,first,second);
        if (nsBattles.contains(token)) return NsBattleHandle(token,event,first,second);
        return BaseHelp(token,event,first,second);
    }
    #include "client/RawMenuHtml.inc" // 같은 실제 장식/본문/돌 버튼과 부모 수명을 연결한다.
    #include "client/RawMenuChat.inc" // 같은 Impl 저장소에 실제 Chat 공장만 연결한다.
    #include "client/RawMenuSaveFort.inc" // 같은 장식/문자/두 버튼과 실제 작업본으로 Save as를 조립한다.
    #include "client/RawMenuMapList.inc" // 같은 부품에 한 열 목록과 화살표 버튼을 더한 맵 목록 창이다.
    #include "client/RawMenuMultiplayer.inc" // 같은 실제 기본/장식/문자/돌 버튼으로 Multiplayer Options를 조립한다.
    #include "client/RawMenuEditorIsland.inc" // 실제 단일 창/후보 갱신/입력과 공통 기하·수명을 연결한다.
    // 메타 안내의 직접/간접 할당도 같은 소유 집합에 먼저 보관해 부분 생성 실패를 정리한다.
    std::uint32_t AllocateObjectHint(std::size_t bytes) { if (bytes!=0xb8) throw std::logic_error("객체 안내의 실제 할당 크기 오류");const auto token=common.token();objectHints.emplace(token,std::make_unique<ProductionHintNode>());metaOwned.insert(token);return token; }
    // 동적 Image 생성은 공개 공장과 목록 자식에서 같은 실제 처리기를 사용한다.
    std::uint32_t CreateMeta(RawImage& image) {
        if (!metaImage) throw std::logic_error("MetaImage 실제10.78 공장 미설치");const auto token=common.token();metaImages.emplace(token,std::make_unique<MetaImageGumpNode>());return metaImage->Construct(token,image);
    }
    // 모든 공통 처리는 같은 실제 파생 기본 주소를 받는다.
    GumpCreateNode* Node(std::uint32_t token) const {
        if (auto* node=Find(objectHints,token)) return node;
        if (auto* node=Find(multiplayerRoots,token)) return node;
        if (auto* node=Find(islandRoots,token)) return node;
        if (auto* node=Find(imageLists,token)) return node;
        if (auto* node=Find(metaImages,token)) return node;
        if (auto* node=Find(saveFortRoots,token)) return node;
        if (auto* node=Find(htmlRoots,token)) return node;
        if (movies) if (auto* node=movies->Node(token)) return node;
        if (gifWindows) if (auto* node=gifWindows->Node(token)) return node;
        if (auto* node=Find(chatRoots,token)) return node;
        if (textEntries) if (auto* node=textEntries->Node(token)) return node;
        if (auto* n=Find(nsRoots,token)) return n;if (auto* n=Find(nsPlayers,token)) return n;if (auto* n=Find(nsBattles,token)) return n;if (auto* n=Find(nsButtons,token)) return n;if (auto* n=Find(plainTexts,token)) return n;
        if (auto* n=Find(helpWindows,token)) return n;if (auto* n=Find(helpBodies,token)) return n;if (auto* n=Find(helpButtons,token)) return n;if (auto* n=Find(helpImages,token)) return n;
        if (auto* n=Find(menus,token)) return n;if (auto* n=Find(decorations,token)) return n;if (auto* n=Find(titles,token)) return n;if (auto* n=Find(sliders,token)) return n;
        if (auto* n=Find(arrows,token)) return n;if (auto* n=Find(thumbs,token)) return n;if (auto* n=Find(costs,token)) return n;return Find(backgrounds,token);
    }
    // 화살표 배경처럼 공통 생성자가 소유한 실제 자식도 같은 출력 가지에 포함한다.
    bool OwnsBranch(std::uint32_t token) const {
        // 현재 실제 부모를 따라가며 메뉴 소유 조상을 찾는다.
        for (auto current=token;current;current=common.node(current)->parent) if (Node(current) || External(current)!=nullptr) return true;return false;
    }
    // 배경을 공유하는 파생 객체만 현재 배경 필드로 연결한다.
    GumpBackgroundNode* Background(std::uint32_t token) const {
        if (auto* node=Find(islandRoots,token)) return node;
        if (auto* node=Find(saveFortRoots,token)) return node;
        if (auto* node=Find(htmlRoots,token)) return node;
        if (textEntries) if (auto* node=textEntries->Node(token)) return node;
        if (auto* n=Find(menus,token)) return n;if (auto* n=Find(decorations,token)) return n;if (auto* n=Find(thumbs,token)) return n;
        if (auto* n=Find(backgrounds,token)) return n;return common.background ? common.background(token) : nullptr;
    }
    // 각 실제 가상 Attach를 현재 분류로 호출한다.
    void Attach(std::uint32_t token,float x,float y,std::uint32_t parent,std::uint32_t mode) const {
        if (multiplayerRoots.contains(token)) { const_cast<Impl*>(this)->AttachMultiplayer(token,x,y,parent,mode);return; }
        if (islandRoots.contains(token)) { IslandLayout(token).Attach(token,x,y,parent,mode);return; }
        if (imageLists.contains(token)) { imageList->Attach(token,x,y,parent,mode);return; }
        if (metaImages.contains(token)) { metaImage->Attach(token,x,y,parent,mode);return; }
        if (htmlRoots.contains(token)) { if (!htmlContext->read) throw std::logic_error("HTML 실제 현재 뷰/화면 전역 미연결");htmlFit->Attach(token,x,y,parent,mode); }else if (chatRoots.contains(token)) chatWindow->Attach(token,x,y,parent,mode);else if (textEntries && textEntries->Node(token)) textEntries->Attach(token,x,y,parent,mode);else if (nsRoots.contains(token)) nsGeometry->Attach(token,x,y,parent,mode);else if (nsPlayers.contains(token)) nsCreate->AttachPlayer(token,x,y,parent,mode);else if (nsBattles.contains(token)) nsCreate->AttachBattle(token,x,y,parent,mode);else if (helpWindows.contains(token)) helpWindow->Attach(token,x,y,parent,mode);else if (helpBodies.contains(token)) helpBody->Attach(token,x,y,parent,mode);else if (helpButtons.contains(token)) common.stones.Attach(token,x,y,parent,mode);
        else if (helpImages.contains(token)) helpImage->Attach(token,x,y,parent,mode);else if (menus.contains(token)) widgets->Attach(token,x,y,parent,mode);else if (titles.contains(token)) titleWidgets->Attach(token,x,y,parent,mode);
        else if (sliders.contains(token)) slider->Attach(token,x,y,parent,mode);else if (arrows.contains(token)) common.stones.Attach(token,x,y,parent,mode);else common.tree.Attach(token,x,y,parent,mode);
    }
    // 기존 표시 통지와 원본의 실제 메뉴 재그리기 요청을 유지한다.
    void Redraw(std::uint32_t token,bool erase) const { if (menus.contains(token)) menu->Redraw(token,erase);else if (decorations.contains(token) || saveFortRoots.contains(token) || islandRoots.contains(token)) decoration->Redraw(token,erase);else common.RedrawBase(token,erase); }
    // 부모가 전달한 원본 사건을 대상 자신에게 분배한다.
    std::uint32_t Handle(std::uint32_t token,std::uint32_t event,std::uint32_t first,std::uint32_t second) const {
        if (multiplayerRoots.contains(token)) return const_cast<Impl*>(this)->HandleMultiplayer(token,event,first,second);
        lastInput={token,event,first,second};
        if (islandRoots.contains(token)) return const_cast<Impl*>(this)->HandleIsland(token,{event,std::bit_cast<std::int32_t>(first),std::bit_cast<std::int32_t>(second)});
        if (imageLists.contains(token)) return imageList->Handle(token,event,first,second);
        if (mapLists.contains(token)) return const_cast<Impl*>(this)->HandleMapList(token,event,first,second);
        if (saveFortRoots.contains(token)) { const auto& context=saveFortContexts.at(token);if (context.editorAccept && context.editorMultiline && (event&0x03ffffffU)==0x02000038U) return 1;return saveFortDialog->Handle(token,event,first,second); } // Scenario 다중 줄 Enter는 줄바꿈만 하며 실제 OK 버튼에서 확정한다.
        if (htmlRoots.contains(token)) return htmlWindow->Handle(token,event,first,second);
        if (movies && movies->Node(token)) return movies->Handle(token,event);
        if (gifWindows && gifWindows->Node(token)) return gifWindows->Handle(token,event,first,second);
        if (chatRoots.contains(token)) {
            std::optional<std::string_view> text; // 문자열 삽입 사건에서만 같은 현재 포인터를 읽는다.
            if ((event&0x03ffffffU)==ChatRead(0x542b24)) { const auto found=chatContext->globals->strings.find(second);text=found==chatContext->globals->strings.end() ? chatContext->text(second) : std::string_view(found->second); }
            return chatWindow->Handle(token,event,first,second,text);
        }
        if (textEntries && textEntries->Node(token)) return textEntries->Handle(token,event,first,second);
        if (nsRoots.contains(token) || nsPlayers.contains(token) || nsBattles.contains(token)) return const_cast<Impl*>(this)->NsHandle(token,event,first,second);
        if (helpWindows.contains(token)) return HelpEvent(token,{event,std::bit_cast<std::int32_t>(first),std::bit_cast<std::int32_t>(second)});
        if (menus.contains(token)) return input->Handle(token,event,first,second);if (titles.contains(token)) return titleWidgets->Handle(token,event,first,second);
        if (sliders.contains(token)) return slider->Handle(token,event,first,second);if (thumbs.contains(token)) return slider->ThumbHandle(token,event,first,second);return BaseHelp(token,event,first,second);
    }
    // 공통 Frame의 현재 마우스 좌표와 실제 파생 통지를 사용한다.
    void Broadcast(std::uint32_t token,std::uint32_t event,std::uint32_t first,std::uint32_t second) const {
        if (islandRoots.contains(token)) { IslandLayout(token).Motion(token,std::bit_cast<std::int32_t>(first),std::bit_cast<std::int32_t>(second));return; }
        if (menus.contains(token)) input->Broadcast(token,event,first,second);else if (titles.contains(token)) titleWidgets->Broadcast(token,event,first,second);else if (thumbs.contains(token)) slider->ThumbBroadcast(token,event,first,second);
    }
    #include "client/RawMenuLoading.inc"
    // 전용 창의 serial은 등록 인덱스와 다르다. 죽은 노드는 원본464020처럼 제외한다.
    std::uint32_t Reference(std::uint32_t serial) const {
        if (!serial) return 0;
        // 루트 칸0을 제외한 현재 전체 등록표를 조회한다.
        for (std::size_t index=1;index<common.create.entries.size();++index) if (const auto token=common.create.entries[index]) { const auto* node=common.node(token);if (node && node->serial==serial && !(node->flags&0x10000)) return token; }return 0;
    }
    // 빈 요청/정적 themeHelp/현재 HTML 링크/입력 문자열 고리의 실제 수명을 구별한다.
    std::string HelpText(std::uint32_t token) const {
        if (const auto found=helpStrings.find(token);found!=helpStrings.end()) return found->second;
        if (!token) return {};if (token==0x61000001U) return "themeHelp";if (token==0x61000002U) { if (!helpHooks.helpWord) return helpHooks.translate("Help");const auto word=helpHooks.helpWord();if (!word) throw std::logic_error("BaseHelp의 0054db38 helpWord NULL 접근");return *word; }if (token==0x61000003U) return "F1Help";if (token==0x61000004U) return helpHooks.translate("Sky Overview");if (token==0x61000005U) return "minimapGump"; // M7.1: 제목 callback 뒤의 현재 캐시를 해석 시점에 읽으며 번역 기본값으로 대체하지 않는다. 주석은 줄 끝에만 둔다(1268 회귀 교정, 1275).
        // 링크 토큰은 소유 HTML 부모가 아직 살아 있는 경우에만 해석한다.
        for (const auto& [body,links]:helpLinks) if (!(common.node(body)->flags&0x10000) && token>=links.base && token-links.base<links.bytes.size()) return std::string(ResolveHtmlLink(links,token));
        return helpHooks.text(token);
    }
    // 실제 기본 GumpHelp의 우클릭 경로도 같은 controlled 메뉴/문자열/사운드를 사용한다.
    std::uint32_t BaseHelp(std::uint32_t token,std::uint32_t event,std::uint32_t first,std::uint32_t second) const {
        if (!helpWindow) return 0;GumpHelpState state{0x61000002U,0x02000017U,{}};GumpHelpHooks h;h.node=common.node;h.text=[this](auto value) { return HelpText(value); };
        h.beginMenu=[this](auto flags) { widgets->BeginVertical(flags); };h.title=[this](auto value) { controls->AddTitle(HelpText(value)); };
        h.entry=[this](auto body,auto command,const auto& topic,auto,auto,auto) { controls->AddText(HelpText(body),command,helpHooks.storeText(topic),true,true,false); };
        h.attachMenu=[this](auto x,auto y,auto parent) { menu->AttachCurrent(x,y,parent); };h.sound=hooks.sound;
        return GumpHelp(common.create,state,std::move(h)).Handle(token,event,first,second);
    }
    // 생성 크기를 실제 종류로 할당한다. 돌 버튼의 배경은 공통 생성기가 별도로 소유한다.
    std::uint32_t AllocateHelp(std::size_t bytes) {
        const auto token=common.token();if (bytes==0xd0) helpWindows.emplace(token,std::make_unique<QuickHelpContentNode>());
        else if (bytes==0x40a4) { helpBodies.emplace(token,std::make_unique<HtmlBodyGumpNode>());auto& links=helpLinks[token];links.base=nextLinkBase;links.capacity=kHtmlBodyCapacity;if (nextLinkBase>0x6fffc000U) throw std::overflow_error("Help 링크 토큰 소진");nextLinkBase+=static_cast<std::uint32_t>(kHtmlBodyCapacity); }
        else if (bytes==0x170) helpButtons.emplace(token,std::make_unique<StoneButtonGumpNode>());else if (bytes==0xb4) helpImages.emplace(token,std::make_unique<ImageGumpNode>());
        else if (bytes==0xb8) backgrounds.emplace(token,std::make_unique<GumpBackgroundNode>());else if (bytes==0xc4) decorations.emplace(token,std::make_unique<GumpDecorationNode>());
        else if (bytes==0xd8) titles.emplace(token,std::make_unique<ScrollingTextGumpNode>());else throw std::logic_error("전용 Help 파생 크기 오류");return token;
    }
    // TYPE 정보와 본문이 같은 기본 HTML/링크·현재 정보 pane을 직접 사용한다.
    void RenderHelp(std::uint32_t body,std::uint32_t type,std::string_view topic,std::uint32_t pane,std::uint32_t stream) {
        auto& node=*Find(helpBodies,body);auto& links=helpLinks.at(body);links.cursor=0;if (!links.bytes.empty()) links.bytes[0]=0;
        HtmlTextParserState state;auto base=helpHooks.html;BindHtmlLinkText(base,links);QuickHelpTypeInfo current;
        QuickHelpHtmlHooks h;h.type=[&]() -> const QuickHelpTypeInfo& { current=helpHooks.type(type);return current; };h.description=[&] { return helpHooks.description(type); };h.hitPoints=[&] { return helpHooks.hitPoints(type); };
        h.translate=helpHooks.translate;h.config=helpHooks.config;h.substitute=helpHooks.substitute;
        h.stream=[this,stream](auto bytes) { const auto found=helpStreams.find(stream);if (found==helpStreams.end()) throw std::logic_error("Help 목록의 반납되었거나 미연결된 실제 파일 스트림");const auto write=found->second;write(bytes); }; //같은 실제 파서의 원문 순서/한BYTE 쓰기를 바로 지역파일에 전달한다.
        h.print=[](std::string_view pattern,std::span<const PriestMenuArgument> arguments) { // 원본 정보 서식의 %s/%d만 순서대로 쓴다.
            std::string result;std::size_t argument{};
            // 다른 서식은 이 경계의 실제 계약 위반이다.
            for (std::size_t index=0;index<pattern.size();++index) { if (pattern[index]!='%') { result+=pattern[index];continue; }if (++index==pattern.size()) throw std::logic_error("Help 서식 끝 오류");if (pattern[index]=='%') { result+='%';continue; }if (argument>=arguments.size()) throw std::logic_error("Help 서식 인자 부족");const auto& value=arguments[argument++];if (pattern[index]=='s') result+=std::get<std::string>(value);else if (pattern[index]=='d') result+=std::to_string(std::get<std::int32_t>(value));else throw std::logic_error("Help 미지원 서식"); }if (argument!=arguments.size()) throw std::logic_error("Help 서식 남은 인자");return result;
        };
        h.pane=[this,pane] { return common.node(pane); };h.paneText=[this,pane](auto text) { titleMarkup->Parse(pane,text); };h.paneScroll=[this,pane](auto y) { title->RequestScroll(pane,y); };
        h.panePush=[this,pane] { common.tree.Push(pane); };h.paneAttach=[this,pane] { const auto& n=*common.node(pane);common.attach(pane,n.x,n.y,0,0); };
        ManaPictureState mana;mana.type=static_cast<std::uint32_t>(assets.Find("mana").block+o::kFirstAssetTypeNumber);
        QuickHelpHtml parser(state,*helpHooks.globals,helpState.infoMode,type,topic,stream!=0,mana,std::move(h),std::move(base),&links);
        helpBody->Parse(body,{[] { return false; },[](auto,auto) {},[&] { const auto result=parser.Parse(helpState.helpData.value_or(std::string{}));std::copy(result.begin(),result.end(),node.body.begin());node.body[result.size()]=0; }});
        if (links.bytes.size()>node.links.size()) throw std::length_error("Help 링크8192바이트 초과");std::copy(links.bytes.begin(),links.bytes.end(),node.links.begin());
    }
    // 기본 HTML 파서가 같은 실제 본문/링크 저장소를 쓰고 현재 전역/효과를 공유한다.
    void RenderEmbeddedTell(std::uint32_t token,std::string_view source) {
        if (!helpBody || !helpHooks.globals) throw std::logic_error("내장 TELL의 실제 HtmlBody/Client HTML 전역 미연결");
        helpBody->SetHtml(token,source,[this,token](auto input,std::span<char> body,std::span<char> linkBytes) {
            HtmlTextParserState parser;auto effects=helpHooks.html;auto& links=helpLinks.at(token);links.cursor=0;links.capacity=linkBytes.size();links.bytes.assign(linkBytes.begin(),linkBytes.end());
            const auto publish=[&] { const auto count=std::min(parser.output.size(),body.size()-1);std::copy_n(parser.output.begin(),count,body.begin());body[count]=0; }; // 현재 접두부는 외부 HTML 효과와 실패 경계에서도 실제 부모에 보인다.
            const auto command=effects.command;const auto condition=effects.condition;const auto picture=effects.picture;const auto background=effects.background;
            if (command) effects.command=[&](auto& state,auto text) { publish();command(state,text);publish(); };
            if (condition) effects.condition=[&](auto& state,auto text,auto closing) { publish();condition(state,text,closing);publish(); };
            if (picture) effects.picture=[&](auto& state,auto text) { publish();return picture(state,text); };
            if (background) effects.background=[&](auto& state,auto text) { publish();background(state,text);publish(); };
            effects.link=[&](auto&,auto text,auto closing) { publish();links.bytes.assign(linkBytes.begin(),linkBytes.end());const auto result=HtmlLinkText(links,text,closing);std::copy(links.bytes.begin(),links.bytes.end(),linkBytes.begin());return result; };
            try { static_cast<void>(HtmlTextParser(parser,*helpHooks.globals,std::move(effects),assets.Edition()).Parse(input,static_cast<std::int32_t>(body.size()))); }
            catch (...) { publish();throw; } // 파싱 실패 앞의 원문 접두부/링크와 전역 부수 효과를 보존한다.
            publish();
        });
    }
    // 실제 전용 요청/이력/배치에 현재 입력을 전달한다. 화면 밖 클릭도 같은 원본 처리기가 판단한다.
    std::uint32_t HelpEvent(std::uint32_t token,InputEvent event) const {
        auto& window=*Find(helpWindows,token);QuickHelpEventHooks h;h.local=[this,token](auto e) { return common.collection.ScreenToLocal(token,{e.x,e.y}); };h.node=common.node;h.typeName=helpHooks.typeName;h.translate=helpHooks.translate;h.text=[this](auto value) { return HelpText(value); };
        h.request=[this,token,&window](auto type,auto topic) {
            QuickHelpRequestHooks request;request.lookup=helpHooks.lookup;request.print=[](auto pattern,auto value) { auto result=std::string(pattern);result.replace(result.find("%s"),2,value);return result; };
            request.history=[this](auto value) { const_cast<Impl*>(this)->helpHistory.Push(value); };request.show=[this,token](auto number,auto value) { helpWindow->Show(token,number,value); };request.push=[this,token] { common.tree.Push(token); };request.attach=[this,token](auto x,auto y,auto parent,auto mode) { common.attach(token,x,y,parent,mode); };QuickHelpRequest(window,std::move(request)).Open(type,topic);
        };
        const auto text=[this,&window] { return Find(helpBodies,window.body)->text; }; // 매 효과에서 현재 표시 자식을 읽는다.
        h.pageHeight=[this,text] { return common.node(text())->baseHeight; };h.scroll=[this,text](auto delta) { title->RequestRelativeScroll(text(),delta); };
        h.link=[this](auto value) { const_cast<Impl*>(this)->HelpLink(value); };h.kill=[this,token] { common.lifetime.Kill(token);common.changed(); };h.learn=helpHooks.learn;h.queue=helpHooks.queue;
        h.base=[this,token](auto e) { return BaseHelp(token,e.code,std::bit_cast<std::uint32_t>(e.x),std::bit_cast<std::uint32_t>(e.y)); };
        return DispatchQuickHelpWindow(window,event,const_cast<Impl*>(this)->helpHistory,const_cast<Impl*>(this)->popupState,h);
    }
    // 원본4a00c0의 내부 주제/cmd 분기다. 외부 OS 프로토콜은 현재 Client 경계로 명시 전달한다.
    void HelpLink(std::string_view value) {
        HelpLinkHooks link;link.script=helpHooks.script;link.help=[this](auto topic,auto mode,auto learn) { OpenHelp(helpHooks.storeText(topic),static_cast<std::int32_t>(mode),learn); };
        link.external=[this](auto original,auto,auto) { helpHooks.external(original); };DispatchHelpLink(assets.Edition(),value,link);
    }
    // 같은 전용 창의 직접 Show/stream만 부모에 연결하고 출력용 UI 복사본을 만들지 않는다.
    void CreateHelpList(QuickHelpListContext context) {
        std::uint32_t stream{}; //중첩 동기 출력이 +bc를 바꾸어도 이 호출의 callback만 반납한다.
        QuickHelpListWindowHooks window;
        window.openEmpty=[this] { return OpenHelp(0,0,0); }; //기존 HelpText(0)의 비null 빈 주제 바이트 계약을 사용하며 Script 문자열 고리를 소비하지 않는다.
        window.attachStream=[this,&stream](auto token,auto write) { auto* node=Find(helpWindows,token);if (!node) throw std::out_of_range("Help 목록 현재 부모 없음");stream=common.token();if (!helpStreams.emplace(stream,std::move(write)).second) throw std::logic_error("Help 목록 스트림 토큰 충돌");node->stream=stream; }; //호스트 포인터를 게임 DWORD에 좁히지 않는다.
        window.detachStream=[this,&stream](auto token) { auto* node=Find(helpWindows,token);if (!node) throw std::out_of_range("Help 목록 종료 부모 없음");node->stream=0;helpStreams.erase(stream); }; //원문 정상 +bc=0은 Close보다 먼저다.
        window.abandonStream=[this,&stream](auto) { helpStreams.erase(stream); }; //실패 뒤 원문은 +bc를 지우지 않는다. host callback만 반납하여 dangling 지역 주소 접근을 명시 거부한다.
        window.show=[this](auto token,auto type,auto topic) { if (!helpWindow) throw std::logic_error("Help 목록의 실제 Show 미설치");helpWindow->Show(token,type,topic); };
        window.kill=[this](auto token) { common.lifetime.Kill(token); };
        CreateQuickHelpList(context,window);
    }
    // 466600의 실제 dialog 등록/이전 창 깊이와 같은 목록을 사용한다.
    std::uint32_t OpenHelp(std::uint32_t topic,std::int32_t mode,std::uint32_t learnType) {
        if (!helpWindow) throw std::logic_error("전용 Help Client 경계 미설치");bodyState.screenWidth=common.create.screenWidth;bodyState.screenHeight=common.create.screenHeight;helpState.battle=helpHooks.battle();helpState.challenge=helpHooks.challenge();helpState.scriptName=helpHooks.scriptName();
        QuickHelpOpenHooks h;h.closePopups=[this] { input->ClosePopups(); };h.lookup=[this](auto serial) { return Reference(serial); };h.noModal=[this] { return common.life.currentDialog==0; };h.currentModal=[this] { return common.life.currentDialog; };h.construct=[this](auto type) { return helpWindow->Construct(AllocateHelp(0xd0),type); };h.node=common.node;h.attach=common.attach;h.addDepth=[this](auto token,auto delta) { common.tree.AddDepth(token,delta); };
        h.modal=[this](auto token,auto enabled) { SetModal(token,enabled); };
        h.handle=[this](auto token,auto code,auto x,auto y) { return Handle(token,code,x,y); };
        return OpenQuickHelpWindow({helpState.id,mainMenuSerial,common.create.collection.root,0,common.create.screenWidth},h,topic,mode,learnType);
    }
    // 같은 기존 클래스에 생성/색/파일·HTML/돌 버튼/그림 효과를 설치한다.
    void EnableHelp(RawHelpHooks supplied) {
        if (helpWindow || !supplied.globals || !supplied.translate || !supplied.config || !supplied.substitute || !supplied.load || !supplied.text || !supplied.storeText || !supplied.typeName || !supplied.type || !supplied.description || !supplied.hitPoints || !supplied.helpFrame || !supplied.lookup || !supplied.nearestColor || !supplied.queue || !supplied.script || !supplied.external || !supplied.learn || !supplied.scripted || !supplied.battle || !supplied.challenge || !supplied.scriptName) throw std::invalid_argument("전용 Help Client 연결 계약 오류");helpHooks=std::move(supplied);
        const auto construct=[this](auto token,auto type,float x,float y,auto flags) { common.factory.Construct(token,type,x,y,flags); }; // 같은 기본 등록 생성자다.
        HtmlBodyGumpHooks body;body.node=[this](auto token) { return Find(helpBodies,token); };body.base=common.node;body.constructBase=construct;body.allocate=[this](auto bytes) { return AllocateHelp(bytes); };body.constructText=[this](auto token,auto width,auto height,auto font,auto color) { titleWidgets->Construct(token,width,height,font,color); };
        body.kill=[this](auto token) { common.lifetime.Kill(token); };body.push=[this](auto token) { common.tree.Push(token); };body.attach=common.attach;body.baseAttach=[this](auto token,float x,float y,auto parent,auto mode) { common.tree.Attach(token,x,y,parent,mode); };body.styled=[this](auto token,auto text) { titleMarkup->Parse(token,text); };body.scroll=[this](auto token,auto y) { title->RequestScroll(token,y); };body.slider=[this](auto token,auto value) { titleWidgets->SetSlider(token,value); };body.scrollable=[this](auto token,auto value) { titleWidgets->SetScrollable(token,value); };helpBody=std::make_unique<HtmlBodyGump>(bodyState,std::move(body));
        ImageGumpHooks image;image.node=[this](auto token) { return Find(helpImages,token); };BindImageGumpAssets(image,assets);image.position=[this](auto token) { return common.collection.Position(token); };image.attach=[this](auto token,float x,float y,auto parent,auto mode) { common.tree.Attach(token,x,y,parent,mode); };image.draw=[this](auto request) { activeImage.draw(request); };image.color=[this](auto token) { activeImage.color(token); };imageOwners.resize(assets.TypeTable().Types().size());helpImage=std::make_unique<ImageGump>(common.create,common.factory,ImageGumpState{imageOwner,imageOwners,imageShadow},std::move(image));
        QuickHelpWindowHooks window;window.node=[this](auto token) { return Find(helpWindows,token); };window.base=common.node;window.html=[this](auto token) { return Find(helpBodies,token); };window.constructBase=construct;window.allocate=[this](auto bytes) { return AllocateHelp(bytes); };
        window.constructDecoration=[this](auto token,float width,float height) { decoration->Construct(token,width,height); };window.constructBackground=[this](auto token,float width,float height,auto flags,auto kind,auto type,auto frame) { backgroundCreate->Construct(token,width,height,flags,kind,type,frame); };window.constructHtml=[this](auto token) { helpBody->Construct(token); };window.fitButton=[this](auto token) { common.stones.FitToText(token); };
        window.constructButton=[this](auto token,auto width,auto height,std::string_view label,auto unused,auto context) { if (context) throw std::logic_error("Help 돌 버튼의 비영 문맥 토큰");const std::string text(label);common.stones.Construct(token,width,height,text.c_str(),unused); };window.constructInformation=[this](auto token,auto width,auto height,auto font,auto color) { titleWidgets->Construct(token,width,height,font,color); };window.constructPicture=[this](auto token,auto type,auto frame,auto mode) { helpImage->Construct(token,type,frame,mode); };
        window.translate=helpHooks.translate;window.config=helpHooks.config;window.substitute=helpHooks.substitute;window.load=helpHooks.load;window.loadError=[](auto name) { throw std::runtime_error("Quick Help 파일 로드 실패: "+std::string(name)); };window.nearestColor=helpHooks.nearestColor;window.scripted=helpHooks.scripted;window.kill=[this](auto token) { common.lifetime.Kill(token); };window.push=[this](auto token) { common.tree.Push(token); };window.clearBody=[this](auto token) { helpBody->Clear(token); };window.attach=common.attach;window.baseAttach=[this](auto token,float x,float y,auto parent,auto mode) { common.tree.Attach(token,x,y,parent,mode); };
        window.lines=[this](auto token) { return buffers->Binding(Find(titles,token)->buffer).state->lineCount; };window.render=[this](auto bodyToken,auto type,auto topic,auto pane,auto stream) { RenderHelp(bodyToken,type,topic,pane,stream); };window.helpFrame=[this](auto type) -> std::optional<std::int32_t> { return helpHooks.helpFrame(type); };window.bodyText=[this](auto token,auto text) { helpBody->SetText(token,text); };
        helpState.noPictureA=109;helpState.noPictureB=161; // 실제 PE0054120c/5412dc의 TYPE 초기값이다.
        helpWindow=std::make_unique<QuickHelpWindow>(helpState,popupState,std::move(window));
    }
};
// 처리기가 참조하는 구현 주소를 고정한다.
RawMenuControls::RawMenuControls(RawMenuTree tree,const GameAssets& assets,FontStore& fonts,RawMenuHooks hooks):impl_(std::make_unique<Impl>(std::move(tree),assets,fonts,std::move(hooks))) {}
// 안내 창이 닫히면 메인 메뉴 바탕을 새로 만드는데, 그때 열려 있던 이름 창이나 맵 목록이 그 아래로 깔려 눌리지 않던 것을 막는다.
void RawMenuControls::SetMainMenuModal(std::uint32_t token) {
    auto& s=*impl_;auto& life=s.common.life;const auto end=life.dialogs.begin()+life.dialogCount;
    if (std::none_of(life.dialogs.begin(),end,[&s](auto dialog) { return s.saveFortRoots.contains(dialog); })) { s.SetModal(token,true);return; } // 떠 있는 창이 없으면 원래 순서 그대로다.
    if (!s.common.input.AddDialog(token)) return;
    std::rotate(life.dialogs.begin(),life.dialogs.begin()+life.dialogCount-1,life.dialogs.begin()+life.dialogCount);life.currentDialog=life.dialogs[life.dialogCount-1];s.common.changed(); // 방금 넣은 바탕을 맨 아래로 옮긴다. 그리는 깊이는 바탕의 원래 값이라 창 뒤에 그려진다.
}
void RawMenuControls::SetGumpModal(std::uint32_t token,bool enabled) { impl_->SetModal(token,enabled); } //다른 부모나 모달 표 사본을 만들지 않는다.
void RawMenuControls::SetMainMenuSerial(std::uint32_t serial) { impl_->mainMenuSerial=serial; } //생성자와 Help 허용 조회만 공유하며 현재 모달/죽음을 추정해 바꾸지 않는다.
// 노드는 소유자의 공통 GumpLifetime으로 먼저 삭제한다.
RawMenuControls::~RawMenuControls() {
    CloseMetaDisplayGumps(); //메타의미부착/부분생성노드도실제처리기/공통등록표가살아있을때반납한다.
    CloseEditorIslandWindows();CloseEmbeddedTells();CloseSaveFortNameDialogs();CloseMovies();CloseHtmlWindows();CloseBackgroundGifs();CloseChatWindows();auto& s=*impl_;if (s.chatContext && s.chatContext->globals->uiOwner==&s) { s.buffers->Destroy(0x548758);s.chatContext->globals->uiOwner=nullptr; } // 표시 자식 뒤에 Client 공유 버퍼의 실제 조각을 반납한다.
}
// 실제 생산 자식도 기존 파서/글리프/배경과 같은 현재 문맥을 사용한다.
void RawMenuControls::SetExternalGumps(RawMenuExternalGumps hooks) { SetExternalGumps(0,std::move(hooks)); }
// 고정 공통 버튼의 수명은 이 메뉴 처리기와 같으며 HUD 외부 등록 표에는 추가하지 않는다.
void RawMenuControls::BindCommonButtons(RawMenuExternalGumps hooks) { if (!hooks.owns || !hooks.draw) throw std::invalid_argument("공통 돌 버튼의 실제 소유/표면 Draw 미연결");impl_->commonButtons=std::move(hooks); }
// 빈 소유자 훅은 해당 슬롯만 반납한다. 다른 살아 있는 월드 UI는 유지한다.
void RawMenuControls::SetExternalGumps(std::uint32_t slot,RawMenuExternalGumps hooks) { if (hooks.owns) impl_->external[slot]=std::move(hooks);else impl_->external.erase(slot); }
// 원문 가상 Draw의 호스트 연결 수명만 관리하며 Gump 등록ID나 깊이는 만들지 않는다.
std::uint32_t RawMenuControls::RegisterExternalGumps(RawMenuExternalGumps hooks) {
    auto& s=*impl_;if (!hooks.owns || !hooks.draw) throw std::invalid_argument("외부 Gump의 실제 소유/출력 장치 필요");
    if (s.nextExternal==std::numeric_limits<std::uint32_t>::max()) throw std::overflow_error("외부 Gump 출력 소유 토큰 소진");
    const auto registration=s.nextExternal+1;s.ownedExternal.emplace(registration,std::move(hooks));s.nextExternal=registration;return registration;
}
// 파생 처리기 반납은 자신이 받은 등록만 지우며 새 처리기의 출력은 유지한다.
void RawMenuControls::UnregisterExternalGumps(std::uint32_t registration) { impl_->ownedExternal.erase(registration); }
// 기본 Help가 읽는 노드/문자열과 메뉴 생성기는 현재 공통 상태다.
std::uint32_t RawMenuControls::BaseHandle(std::uint32_t token,std::uint32_t event,std::uint32_t first,std::uint32_t second) const { return impl_->BaseHelp(token,event,first,second); }
const TextGump& RawMenuControls::TextBackend() const { return *impl_->costText; } // 같은 한 줄 처리기다.
// 새 메타 표시도 기존 실제 공통 트리/다중 줄/등록표를 사용하며 별도 화면 노드를 합성하지 않는다.
void RawMenuControls::BindMetaDisplayGumps(NativeMetaDisplayHooks& hooks) const {
    hooks.gump=[this](auto token)->GumpCreateNode& { auto* node=impl_->common.node(token);if (!node) throw std::out_of_range("메타 Gump의 현재 실제 노드 없음");return *node; };
    hooks.push=[this](auto token) { impl_->common.tree.Push(token); }; //Native+18을Redraw(false)로대체하지않고실제분리/후속Redraw(true)를수행한다.
    hooks.replaceText=[this](auto token,std::string_view text,auto metadata) { const std::string bytes(text);impl_->title->ReplaceText(token,{bytes.data(),bytes.size()+1},metadata); };
    hooks.appendText=[this](auto token,std::string_view text,const auto& context,auto length,auto metadata) { const std::string bytes(text);impl_->title->AppendText(token,{bytes.data(),bytes.size()+1},context,length,metadata); };
    hooks.parseName=[this](auto token,auto text) { impl_->titleMarkup->Parse(token,text); };
    hooks.fit=[this](auto token,auto width,auto height) { impl_->title->FitContent(token,width,height); };
    hooks.scroll=[this](auto token,auto position) { impl_->title->RequestScroll(token,position); };
    hooks.attach=impl_->common.attach; //NSInfo/다중줄/일반Text각자의실제파생Attach분배를유지한다.
    hooks.findGump=[this](auto id)->GumpCreateNode* { if (id>=impl_->common.create.entries.size()) throw std::out_of_range("메타 종속Gump 등록ID 물리 범위");const auto token=impl_->common.create.entries[id];return token ? impl_->common.node(token):nullptr; };
}
// 이미 선택한 등록ID를 현재 공통 트리 수명에 전달하며 가짜 창이나 별도 삭제 표를 만들지 않는다.
void RawMenuControls::KillRegisteredGump(std::uint32_t id) { if (id>=impl_->common.create.entries.size()) throw std::out_of_range("Rig Gump 등록ID 물리 범위");const auto token=impl_->common.create.entries[id];if (!token) throw std::logic_error("Rig가 선택한 실제 Gump 등록이 반납됨");impl_->common.lifetime.Kill(token); }
void RawMenuControls::RedrawRegisteredGump(std::uint32_t id) { if (id>=impl_->common.create.entries.size()) throw std::out_of_range("메타 dirty Gump 등록ID 물리 범위");const auto token=impl_->common.create.entries[id];if (!token) return;if (!impl_->common.node(token)) throw std::logic_error("메타 dirty 비영 Gump 토큰의 실제 노드 누락");impl_->Redraw(token,false); } //현재 등록 노드를 한 번 선택하고 실제 파생 분배를 유지한다.
// 입력 적중 제외는 원본 필드가 아닌 공통 입력 처리기의 별도 호스트 목록에만 기록한다.
void RawMenuControls::SetDisplayOnly(std::uint32_t token,std::uint32_t serial,bool enabled) const { impl_->common.events.SetDisplayOnly(token,serial,enabled); }
// 원격존의세이름표도기존실제TextGump/등록표/GumpForm으로작성한다.
void RawMenuControls::BindMetaSceneGumps(NativeMetaSceneHooks& hooks) {
    BindMetaDisplayGumps(hooks.display);
    hooks.glyphExtent=[this](auto type) { if (!impl_->nsContext || !impl_->nsContext->storage) throw std::logic_error("메타존현재TYPE/SHP의실제Client저장소미연결");return MetaSceneGlyphExtent(*impl_->nsContext->storage,type); };
    hooks.createText=[this] { return CreateMetaText(0,0,0,0); };hooks.findSerial=[this](auto serial) { return impl_->Reference(serial); };
    hooks.clearText=[this](auto token) { impl_->costText->Clear(token); };
    hooks.appendText=[this](auto token,std::string_view text,const auto& context,auto length) { const std::string bytes(text);impl_->costText->AppendText(token,{bytes.data(),bytes.size()+1},context,length); };
    hooks.fitText=[this](auto token,auto width,auto height) { impl_->costText->Fit(token,width,height); };
    hooks.reference=[this](auto token,auto sid) { impl_->widgets->Reference(token,sid);auto* node=impl_->common.node(token);if (!node) throw std::logic_error("메타존객체부착뒤실제Gump부재");node->flags|=0x2000U; }; //00464540의4644e0/GumpForm뒤world비트순서다.
}
// 원문42b580이 선택한 순서대로 호출하도록 생성/설정 장치만 제공한다.
void RawMenuControls::BindMetaParticipantGumps(NativeMetaParticipantCreateHooks& hooks) {
    hooks.createName=[this] { return CreateMetaName(0,0,0,0); };hooks.selectable=[this](auto token,auto enabled) { impl_->titleWidgets->SetSelectable(token,std::bit_cast<std::int32_t>(enabled)); };hooks.scrollable=[this](auto token,auto enabled) { impl_->titleWidgets->SetScrollable(token,enabled); };
}
// 부분 생성도 기존 map/공통 수명에서 추적되며 새 독립 폰트/렌더러를 만들지 않는다.
std::uint32_t RawMenuControls::CreateMetaText(std::int32_t width,std::int32_t height,std::uint32_t font,std::uint32_t color) {
    const auto token=impl_->common.token();impl_->plainTexts.emplace(token,std::make_unique<TextGumpNode>());impl_->metaOwned.insert(token);return impl_->costText->Construct(token,width,height,font,color);
}
// 기존 제목과 같은 실제 다중 줄 생성자를 써서버퍼/숨긴Slider/등록serial계약을그대로사용한다.
std::uint32_t RawMenuControls::CreateMetaName(std::int32_t width,std::int32_t height,std::uint32_t font,std::uint32_t color) {
    if (impl_->metaAllocating) throw std::logic_error("메타이름표공장의중첩로컬할당금지");impl_->metaAllocating=true;
    try { const auto token=impl_->Allocate(0xd8,0);const auto result=impl_->titleWidgets->Construct(token,width,height,font,color);impl_->metaAllocating=false;return result; }
    catch (...) { impl_->metaAllocating=false;throw; }
}
// 등록노드는기존가상scalar로지우고기본생성전실패한미등록노드만호스트저장소에서반납한다.
void RawMenuControls::CloseMetaDisplayGumps() {
    auto& s=*impl_;if (s.metaOwned.empty()) return;
    // 실제메타공장이소유한등록1..999만Kill하며다른NSInfo/Help/메뉴등록을포함하지않는다.
    for (std::size_t id=1;id<s.common.create.entries.size();++id) { const auto token=s.common.create.entries[id];const auto* node=s.metaOwned.contains(token) ? s.common.node(token):nullptr;if (node && !(node->flags&0x10000U)) s.common.lifetime.Kill(token); }
    s.common.lifetime.Cleanup();
    // Cleanup뒤에는미등록부분생성만남아야하며같은Release가소유집합/실제map을함께갱신한다.
    while (!s.metaOwned.empty()) { const auto token=*s.metaOwned.begin();if (std::find(s.common.create.entries.begin(),s.common.create.entries.end(),token)!=s.common.create.entries.end()) throw std::logic_error("메타표시정리뒤실제등록이남음");Release(token); }
}
// 같은 현재 UI의 두 안내 공장이 원문 단일 전역을 공유한다.
ProductionHintState& RawMenuControls::HintState() { return impl_->hintState; }
// 이미 번역한 바이트만 서식화하며 y+20/번역/월드 투영 비트를 추가하지 않는다.
void RawMenuControls::ShowObjectNote(std::uint32_t object,ScreenPoint point,std::string_view translated) {
    auto& s=*impl_;if (!s.objectHint) throw std::logic_error("객체 안내의 실제10.78 처리기 미설치");const auto end=translated.find('\0');const auto text=translated.substr(0,end); //원문 %s의 첫NUL까지만 사용한다.
    if (text.size()+6U>=240U) throw std::out_of_range("객체 안내의 원문240BYTE 서식 버퍼 범위");const auto formatted=std::string("~0~w~E")+std::string(text);const auto token=s.AllocateObjectHint(0xb8);s.objectHint->Construct(token,formatted);auto& node=*Find(s.objectHints,token);node.flags|=0x4000U;
    s.widgets->Reference(token,object);node.depth=0xffffff9cU;s.common.attach(token,static_cast<float>(point.x),static_cast<float>(point.y),s.common.create.collection.root,0);s.hintState.lastSerial=node.serial;
}
// 현재 NSInfo owner의 정체성을 보존한 채 실제 UI 장치를 같은 원문 갱신 함수에 연결한다.
void RawMenuControls::RefreshMetaNsInfo(ClientNsInfoGlobals& globals) const {
    if (impl_->nsContext && impl_->nsContext->globals.get()!=&globals) throw std::logic_error("메타 NSInfo의 실제 Client 슬롯 불일치");
    NativeMetaDisplayHooks hooks;BindMetaDisplayGumps(hooks);netstorm::client::RefreshMetaNsInfo(globals,hooks);
}
const StyleText& RawMenuControls::StyleBackend() const { return *impl_->style; } // 같은 조각 소유자다.
// 초기 도움말 문자열도 다른 메뉴/생산 노드와 같은 공통 수명에서 반납한다.
void RawMenuControls::SetHelpText(std::uint32_t token,std::string_view text) {
    impl_->SetNodeHelp(token,text,false);
}
// 현재 alternate 포인터만 교체하며 다른 기본 필드나 도움말 제목은 보존한다.
void RawMenuControls::SetHelpWord(std::uint32_t token,std::string_view text) {
    impl_->SetNodeHelp(token,text,true);
}
void RawMenuControls::MeasureText(std::span<const char> bytes,const std::array<std::uint32_t,8>& context,std::int32_t& width,std::int32_t& height,std::uint32_t limit) const { impl_->metrics.Measure(bytes,DecodeGumpTextContext(context),width,height,std::bit_cast<std::int32_t>(limit)); } // 같은 원본 문맥과 signed 길이다.
void RawMenuControls::DrawCurrentText(std::span<const char> bytes,ScreenPoint position,const std::array<std::uint32_t,8>& context) const { if (!impl_->activeText) throw std::logic_error("현재 통합 Draw 문맥 밖의 글자 출력");impl_->activeText->Draw(bytes,position,DecodeGumpTextContext(context),-1); } //새 글꼴/표면/색 상태를 만들지 않고 현재4a3f70 장치를 빌린다.
// 원문 선택용 pane은 기존 메뉴의 clip/현재 표면을 영구 변경하지 않는다.
void RawMenuControls::WithTextDrawing(std::span<std::uint8_t> pixels,int pitch,int height,ScreenRect region,const std::function<void()>& body) {
    if (!body) throw std::invalid_argument("임시 글자 출력 본문 누락");auto& s=*impl_;GumpDrawState clip;SetGumpDrawClip(clip,region);GumpPixelTarget target(pixels,pitch,height,clip);GumpTextDraw text(s.fonts,MakeGumpGlyphPixelHooks(target,s.colors),s.assets.Edition());const auto oldText=s.activeText;s.activeText=&text;
    struct RestoreText { //임시 표면/글꼴 장치를 본문 밖으로 보관하지 않는 정상·예외 공통 수명 보호다.
        Impl& state;const GumpTextDraw* previousText; //같은 실제 메뉴 저장소와 이전 표시 문맥의 빌린 주소다.
        ~RestoreText() { state.activeText=previousText; } //기존 문맥을 복원하되 실제 같은 현재 glyph 색 상태는 복제하지 않는다.
    } restore{s,oldText};body();
}
const GumpBackgroundCreate& RawMenuControls::BackgroundBackend() const { return *impl_->backgroundCreate; } // 같은 실제 자산이다.
QuickHelpPopupState& RawMenuControls::PopupState() const { return impl_->popupState; } // 현재 팝업 표식 사본을 만들지 않는다.
void RawMenuControls::EnableHelp(RawHelpHooks hooks) { impl_->EnableHelp(std::move(hooks)); } // 같은 실제 처리기를 설치한다.
void RawMenuControls::CreateHelpList(QuickHelpListContext context) { impl_->CreateHelpList(std::move(context)); } //같은 실제 부모와 공통 Cleanup 장치를 동기 호출 동안 빌린다.
std::uint32_t RawMenuControls::OpenHelp(std::uint32_t topic,std::int32_t mode,std::uint32_t learnType) { return impl_->OpenHelp(topic,mode,learnType); } // 원본 전용 재사용 경로다.
// 같은 현재 transient를 실제 원본 생성/갱신 경로에 전달한다.
std::uint32_t RawMenuControls::ShowMissionLoading(RawHtmlWindowContext context,std::string_view message,std::function<std::string()> cancelText) { return impl_->ShowLoading(std::move(context),message,std::move(cancelText)); }
// 새 화면에서 이전 안내를 현재 serial로 반납하며 다른 메뉴/생산 자식은 건드리지 않는다.
void RawMenuControls::CloseMissionLoading() { auto& s=*impl_;if (const auto token=s.LoadingRoot()) s.common.lifetime.Kill(token);if (s.htmlContext) s.htmlContext->globals->window.transientSerial=0;s.common.changed(); } // 원문4c8dc0의Kill 뒤 현재 안내serial0을 유지한다.
bool RawMenuControls::MissionLoadingOpen() const { return impl_->LoadingRoot()!=0; } // 실제 같은 serial 조회만 수행하며 다음 안내를 만들거나 정리하지 않는다.
// 타이머 소유 serial과 공통 transient를 구별하고 실제 공통 수명에 Kill만 예약한다.
void RawMenuControls::CloseHtmlSerial(std::uint32_t& serial) { auto& s=*impl_;if (const auto token=s.Reference(serial)) s.common.lifetime.Kill(token);serial=0;s.common.changed(); }
// 자동 검사도 그림과 같은 실제 공통 경계를 읽는다.
std::optional<ScreenRect> RawMenuControls::MissionLoadingBounds() const { const auto& s=*impl_;if (const auto token=s.LoadingRoot()) return s.common.collection.Bounds(token);return {}; }
bool RawMenuControls::HelpOpen() const { const auto token=impl_->Reference(impl_->helpState.id);return token && (impl_->common.node(token)->flags&1) && impl_->common.node(token)->parent; } // 현재 등록/표시를 직접 읽는다.
void RawMenuControls::InvalidateHelpLanguage() { if (!impl_->helpWindow || !impl_->helpState.helpData) return;CloseHelp();impl_->helpWindow->InvalidateCache(); } // 캐시반납은queued언어알림에서만수행해현재메뉴클릭을재진입삭제하지않는다.
void RawMenuControls::CloseHelp() { if (const auto token=impl_->Reference(impl_->helpState.id)) impl_->common.lifetime.Kill(token);impl_->common.lifetime.Cleanup();impl_->common.changed(); } // Session보다 먼저 삭제한다.
// 공통 생성과 분배는 별도 기본 노드 복사본을 만들지 않는다.
GumpCreateNode* RawMenuControls::Node(std::uint32_t token) const { return impl_->Node(token); }
// Slider의 화살표/손잡이도 같은 끌기 계열이고 문자 입력은 즉시 반응을 유지한다.
bool RawMenuControls::LongPressExcluded(std::uint32_t token) const {
    return impl_->sliders.contains(token) || impl_->arrows.contains(token) || impl_->thumbs.contains(token) || (impl_->textEntries && impl_->textEntries->Node(token));
}
// 오른쪽 태그가 있는 텍스트의 실제 조각 위에서만 보류한다.
bool RawMenuControls::LongPressRightTag(std::uint32_t token,ScreenPoint point) const {
    return impl_->titles.contains(token) && impl_->titleWidgets->HasRightTagAt(token,point);
}
// 스크롤 화살표도 같은 ButtonGump 상태를 사용한다.
StoneButtonGumpNode* RawMenuControls::Button(std::uint32_t token) const { if (auto* node=Find(impl_->helpButtons,token)) return node;return Find(impl_->arrows,token); }
// 메뉴·장식·손잡이의 실제 배경을 반환한다.
GumpBackgroundNode* RawMenuControls::Background(std::uint32_t token) const { return impl_->Background(token); }
// 현재 실제 파생 Attach를 선택한다.
void RawMenuControls::Attach(std::uint32_t token,float x,float y,std::uint32_t parent,std::uint32_t mode) const { impl_->Attach(token,x,y,parent,mode); }
// 직접 사건을 현재 대상 자신에게만 전달한다.
std::uint32_t RawMenuControls::Handle(std::uint32_t token,std::uint32_t event,std::uint32_t first,std::uint32_t second) const { return impl_->Handle(token,event,first,second); }
// 현재 대상의 실제 표시 통지를 실행한다.
void RawMenuControls::Broadcast(std::uint32_t token,std::uint32_t event,std::uint32_t first,std::uint32_t second) const { impl_->Broadcast(token,event,first,second); }
// 원본 메뉴 확장 프레임을 진행한다.
void RawMenuControls::Idle(std::uint32_t token) const { if (impl_->objectHints.contains(token)) impl_->objectHint->Idle(token);else if (impl_->movies && impl_->movies->Node(token)) impl_->movies->Idle(token);else if (impl_->islandRoots.contains(token)) impl_->IdleIsland(token);else if (impl_->htmlRoots.contains(token)) impl_->htmlWindow->Idle(token);else if (impl_->textEntries && impl_->textEntries->Node(token)) impl_->textEntries->Idle(token);else if (impl_->menus.contains(token)) impl_->menu->Idle(token);else if (impl_->costs.contains(token)) impl_->costGump->Idle(token); }
// 같은 Client에 실제 재그리기 요청을 전달한다.
void RawMenuControls::Redraw(std::uint32_t token,bool erase) const { impl_->Redraw(token,erase); }
// 원본 파서·제목·메뉴가 소유한 자원을 각 소멸자로 반납한다.
void RawMenuControls::DeleteScalar(std::uint32_t token,std::uint32_t flags) const {
    if (impl_->islandRoots.contains(token)) { impl_->DestructIsland(token);if (flags&1) { impl_->islandContexts.erase(token);impl_->islandOwned.erase(token);impl_->islandRoots.erase(token); }return; }
    if (impl_->imageLists.contains(token)) { impl_->imageList->Destruct(token);if (flags&1) impl_->imageLists.erase(token);return; }
    auto& s=*impl_;if (s.objectHints.contains(token)) s.objectHint->DeleteScalar(token,flags);else if (s.saveFortRoots.contains(token)) s.decoration->DeleteScalar(token,flags);
    else if (s.htmlRoots.contains(token)) { if (s.htmlConstructed.contains(token)) s.htmlWindow->Destruct(token);else s.common.lifetime.DestructBase(token);if (flags&1) { s.htmlConstructed.erase(token);s.htmlOwned.erase(token);s.htmlLinkBases.erase(token);s.htmlRoots.erase(token); } }
    else if (s.movies && s.movies->Node(token)) s.movies->DeleteScalar(token,flags);else if (s.gifWindows && s.gifWindows->Node(token)) s.gifWindows->DeleteScalar(token,flags);else if (s.chatRoots.contains(token)) { s.chatWindow->Destruct(token);if (flags&1) { s.chatOwned.erase(token);s.chatRoots.erase(token); } } // 원문 scalar 반납은 같은 실제 Chat 저장소만 해제한다.
    else if (s.textEntries && s.textEntries->Node(token)) { s.textEntries->DeleteScalar(token,flags);if (flags&1) s.chatOwned.erase(token); }else if (s.helpWindows.contains(token)) { s.helpHistory=QuickHelpHistory{};s.popupState.command=0;s.common.lifetime.DeleteScalar(token,flags); } // 실제4c6d40은 이력/명령만 지우고80바이트 인자는 보존한다.
    else if (s.helpButtons.contains(token)) s.common.stones.DeleteScalar(token,flags);else if (s.menus.contains(token)) s.widgets->DeleteScalar(token,flags);else if (s.titles.contains(token)) s.titleWidgets->DeleteScalar(token,flags);
    else if (s.decorations.contains(token)) s.decoration->DeleteScalar(token,flags);else if (s.costs.contains(token)) s.costGump->DeleteScalar(token,flags);else if (s.plainTexts.contains(token)) s.costText->DeleteScalar(token,flags);else if (s.sliders.contains(token) || s.thumbs.contains(token) || s.arrows.contains(token)) s.sliderWidgets->DeleteScalar(token,flags);else s.common.lifetime.DeleteScalar(token,flags);
}
// 공통 scalar의 release만 실제 저장소를 지운다.
void RawMenuControls::Release(std::uint32_t token) { auto& s=*impl_;s.objectHints.erase(token);s.metaOwned.erase(token);s.multiplayerOwned.erase(token);s.multiplayerContexts.erase(token);s.multiplayerRoots.erase(token);s.islandOwned.erase(token);s.islandContexts.erase(token);s.islandRoots.erase(token);s.embeddedTells.erase(token);s.imageLists.erase(token);s.metaImages.erase(token);s.saveFortOwned.erase(token);s.mapLists.erase(token);s.saveFortContexts.erase(token);s.saveFortRoots.erase(token);s.htmlOwned.erase(token);s.htmlConstructed.erase(token);s.htmlLinkBases.erase(token);s.htmlRoots.erase(token);if (s.gifWindows) s.gifWindows->Release(token);s.chatOwned.erase(token);s.chatRoots.erase(token);if (s.textEntries) s.textEntries->Release(token);s.nsOwned.erase(token);s.nsRoots.erase(token);s.nsPlayers.erase(token);s.nsBattles.erase(token);s.nsButtons.erase(token);s.plainTexts.erase(token);s.helpStrings.erase(token);s.helpWindows.erase(token);s.helpBodies.erase(token);s.helpButtons.erase(token);s.helpImages.erase(token);s.helpLinks.erase(token);s.menus.erase(token);s.decorations.erase(token);s.titles.erase(token);s.sliders.erase(token);s.arrows.erase(token);s.thumbs.erase(token);s.backgrounds.erase(token);s.costs.erase(token); }
// 생성자는 같은 등록표를 사용하고 Image의 소유권은 호출자에게 남긴다.
std::uint32_t RawMenuControls::CreateMetaImage(RawImage& image) {
    return impl_->CreateMeta(image);
}
// 같은 원문 파생 저장소를 빌리며 이미 반납한 토큰에는 nullptr를 반환한다.
MetaImageGumpNode* RawMenuControls::MetaImageNode(std::uint32_t token) const { return Find(impl_->metaImages,token); }
// 현재 판본의 실제 메타 이미지 몸체를 빌린다.
const MetaImageGump& RawMenuControls::MetaImageBackend() const { if (!impl_->metaImage) throw std::logic_error("MetaImage 실제10.78 처리기 없음");return *impl_->metaImage; }
// 원본 목록 생성은 같은 기본 등록표와 공통 단조 토큰을 사용한다.
std::uint32_t RawMenuControls::CreateImageList(std::int32_t columns) {
    auto& s=*impl_;if (!s.imageList) throw std::logic_error("Image 목록 실제10.78 공장 미설치");const auto token=s.common.token();s.imageLists.emplace(token,std::make_unique<MetaImageListNode>());return s.imageList->Construct(token,columns);
}
// 선택과 원문 ID는 같은 실제 목록 필드에서 읽는다.
MetaImageListNode* RawMenuControls::ImageListNode(std::uint32_t token) const { return Find(impl_->imageLists,token); }
// 실제 목록의 원문 몸체를 빌린다.
const MetaImageList& RawMenuControls::ImageListBackend() const { if (!impl_->imageList) throw std::logic_error("Image 목록 실제10.78 처리기 없음");return *impl_->imageList; }
// 내장 설명은 일반 HTML 팝업의 인스턴스/이력/phase와 별도로 같은 공통 등록표에 생성한다.
std::uint32_t RawMenuControls::ShowEmbeddedTell(std::string_view name,o::ConfigInterface& config,std::function<std::optional<std::string>(std::string_view)> mission) {
    auto& s=*impl_;if (!s.helpBody) throw std::logic_error("내장 TELL의 실제 공통 HtmlBody 처리기 미설치");EmbeddedTellHooks h;
    h.missing=[](auto key) { std::clog<<"TELL cannot find \""<<key<<"\".\n"; };
    h.construct=[&] { s.bodyState.screenWidth=s.common.create.screenWidth;s.bodyState.screenHeight=s.common.create.screenHeight;const auto token=s.AllocateHelp(0x40a4);s.embeddedTells.insert(token);return s.helpBody->Construct(token); };
    h.setHtml=[&](auto token,auto body) { const auto bytes=o::EncodeDisplayText(body);s.RenderEmbeddedTell(token,{reinterpret_cast<const char*>(bytes.data()),bytes.size()}); };h.serial=[&](auto token) { return s.common.node(token)->serial; };
    return ShowEmbeddedTellInConfig(name,config,std::move(mission),std::move(h));
}
// 미부착 상태에서도 현재 등록된 실제 부모를 먼저 Kill하고 자식 우선으로 반납한다.
void RawMenuControls::CloseEmbeddedTells() {
    auto& s=*impl_;for (const auto token:s.embeddedTells) { const auto* node=s.common.node(token);if (node && !(node->flags&0x10000U)) s.common.lifetime.Kill(token); } // Kill은 즉시 저장소를 해제하지 않는다.
    s.common.lifetime.Cleanup();
}
// 실제 공장 뒤 원문 일반 입력 부모의 가운데 부착/모달 등록 순서를 수행한다.
std::uint32_t RawMenuControls::ShowEditorIslandWindow(EditorIslandWindowContext context) { auto& s=*impl_;const auto token=s.CreateIsland(std::move(context));s.Attach(token,0,0,s.common.create.collection.root,2);s.SetModal(token,true);return token; }
// 반납 전까지 같은 실제 창의 현재 필드를 빌린다.
const EditorIslandWindowNode* RawMenuControls::EditorIslandWindow(std::uint32_t token) const { return Find(impl_->islandRoots,token); }
// 원본 참조 수는 Kill 즉시0이 되지 않는다.
std::uint32_t RawMenuControls::EditorIslandWindowCount() const { return impl_->islandReferences; }
// 상태 이탈은 창 밖 루트 드래그까지 반납한 뒤 비소유 Image 참조를 해제한다.
void RawMenuControls::CloseEditorIslandWindows() {
    auto& s=*impl_;
    for (std::size_t id=1;id<s.common.create.entries.size();++id) { const auto token=s.common.create.entries[id];if (s.islandOwned.contains(token)) { const auto* node=s.common.node(token);if (node && !(node->flags&0x10000U)) s.common.lifetime.Kill(token); } } // 미부착/부분 생성도 원본 등록표에서 찾는다.
    s.common.lifetime.Cleanup();
    while (!s.islandOwned.empty()) { const auto token=*s.islandOwned.begin();if (std::find(s.common.create.entries.begin(),s.common.create.entries.end(),token)!=s.common.create.entries.end()) throw std::logic_error("섬 추가 정리 뒤 실제 등록 노드 잔류");Release(token); } // 기본 생성 전 할당만 직접 반납한다.
    s.islandImages.clear();s.common.changed();
}
// 전체 Native wrapper를 호출하며 첫0xd8의 파생 종류 문맥은 예외에도 반납한다.
std::uint32_t RawMenuControls::CreateNsInfo(RawNsInfoContext context) {
    auto& s=*impl_;s.BindNs(std::move(context));s.nsRootAllocation=true;
    struct Reset { bool& value;~Reset() { value=false; } }; // Native 게임 전역이 아닌 호스트 할당 문맥이다.
    Reset reset{s.nsRootAllocation};return s.nsCreate->CreateHidden();
}
// 실제 편집 처리기는 같은 공통 장치에 한 번 설치하고 현재 팔레트를 공급한다.
RawTextEntryControls& RawMenuControls::EnableTextEntry(RawTextEntryContext context) {
    auto& s=*impl_;if (!s.textEntries) { s.textEntries=std::make_unique<RawTextEntryControls>(s.common,s.fonts,*s.backgroundCreate,*s.backgroundDraw,*s.slider,*s.sliderWidgets,
        [&s](auto token) { return Find(s.sliders,token); },[&s](auto bytes) { return s.Allocate(bytes,1); },std::move(context));s.textEntries->SetPalette(s.palette); }return *s.textEntries;
}
RawTextEntryControls* RawMenuControls::TextEntryControls() const { return impl_->textEntries.get(); } // 실제 설치 여부만 관측한다.
// 원문 공장을 호출하는 동안만 생성 번역 문맥을 빌리고 각 root에는 실제 장치 수명을 보관한다.
// 현재 문자 장치와 같은 실제 Gump 등록표/수명을 사용하여 일반 옵션 창을 생성한다.
std::uint32_t RawMenuControls::ShowMultiplayerOptions(MultiplayerOptionsWindowContext context) { EnableTextEntry(context.editor);return impl_->CreateMultiplayer(std::move(context)); }
// 원문 갱신 통지는 살아 있는 같은 창에만 전달되며 닫힌 serial을 새 창으로 대신하지 않는다.
void RawMenuControls::RefreshMultiplayerOptions(std::uint32_t token) { auto& s=*impl_;const auto found=s.multiplayerRoots.find(token);if (found==s.multiplayerRoots.end() || (found->second->flags&0x10004U)) return;const auto& root=*found->second;s.common.tree.Push(token);s.AttachMultiplayer(token,root.x,root.y,0,0); } // 이름 확정도 원문 갱신 통지와 같은 Push/Attach 수명을 사용한다.
std::uint32_t RawMenuControls::ShowSaveFortNameDialog(SaveFortNameDialogContext context,std::uint32_t fortMode,std::uint32_t canCancel,std::optional<std::string_view> initial) {
    auto& s=*impl_;if (!context.work || !context.editor.now || !context.translate || !context.fortPath || !context.tell || (fortMode && (!context.header || !context.setName)) || (!fortMode && !context.readFort)) throw std::invalid_argument("Save as 실제 작업본/Client/이름 장치 누락");
    EnableTextEntry(context.editor);s.BindSaveFortDialog();if (s.saveFortBuilding) throw std::logic_error("Save as 생성 안의 재귀 생성 미지원");s.saveFortBuilding=&context;
    struct Reset { Impl& state;~Reset() { state.saveFortBuilding=nullptr; } }; // 정상/예외 반환에서 생성 지역 문맥 별칭만 반납한다.
    Reset reset{s};return s.saveFortDialog->Show(fortMode,canCancel,context.currentName,initial);
}
//HTML Input은파일/월드없이같은문자장치·공통두버튼·Tell을사용한다.
std::uint32_t RawMenuControls::ShowHtmlInputDialog(SaveFortNameDialogContext context,std::uint32_t mode,std::string_view title,std::string_view continuation) {
    auto& s=*impl_;if (!context.editor.now || !context.translate || !context.tell) throw std::invalid_argument("HTML 입력 창의 실제 문자/번역/Tell 장치 누락");context.htmlInput=true;EnableTextEntry(context.editor);s.BindSaveFortDialog();if (s.saveFortBuilding) throw std::logic_error("HTML 입력 창 생성 안의 재귀 생성 미지원");s.saveFortBuilding=&context;
    struct Reset { Impl& state;~Reset() { state.saveFortBuilding=nullptr; } }; //정상/예외반환에서생성중문맥만반납한다.
    Reset reset{s};return s.saveFortDialog->ShowInput(mode,title,continuation);
}
// 새 맵 이름 창과 같은 부품으로 맵 목록 창을 연다. 이미 열려 있으면 먼저 닫는다.
std::uint32_t RawMenuControls::ShowMapListWindow(MapListWindowContext context) {
    auto& s=*impl_;if (!context.editor.now || !context.store || !context.createMap) throw std::invalid_argument("맵 목록 창의 실제 문자/명령 장치 누락");
    CloseMapListWindow();EnableTextEntry(context.editor);s.BindSaveFortDialog();return s.ShowMapList(std::move(context));
}
// 닫히는 중이 아닌 맵 목록 창이 있는지다.
bool RawMenuControls::MapListOpen() const { return std::any_of(impl_->mapLists.begin(),impl_->mapLists.end(),[this](const auto& entry) { const auto* node=impl_->common.node(entry.first);return node && !(node->flags&0x10000U); }); }
// 창과 그 자식을 다음 정리 때 반납하도록 닫는다.
void RawMenuControls::CloseMapListWindow() { for (const auto& [token,list]:impl_->mapLists) if (const auto* node=impl_->common.node(token);node && !(node->flags&0x10000U)) impl_->common.lifetime.Kill(token); }
// 별도 Scenario 모달도 기존 공통 파생 저장소/시계/클립보드/수명에 연결한다.
std::uint32_t RawMenuControls::ShowScenarioInputDialog(SaveFortNameDialogContext context,std::string_view title,std::string_view initial,std::int32_t maximum,bool multiline) {
    auto& s=*impl_;if (!context.editorAccept || !context.editorCancel || !context.editor.now || !context.translate) throw std::invalid_argument("Scenario 입력창 실제 장치 누락");context.editorMultiline=multiline;EnableTextEntry(context.editor);s.BindSaveFortDialog();if (s.saveFortBuilding) throw std::logic_error("Scenario 입력창 재귀 생성");s.saveFortBuilding=&context;
    struct Reset { Impl& state;~Reset() { state.saveFortBuilding=nullptr; } };const Reset reset{s}; // 부분 실패에서도 지역 문맥 별칭을 지운다.
    const auto token=s.saveFortDialog->ShowScenarioInput(title,maximum,multiline);const auto entry=s.saveFortRoots.at(token)->entry;std::string text(initial);text.push_back(0);s.textEntries->Backend().SetText(entry,text);return token;
}
// 송금 숫자 창은 파일 장치를 요구하지 않고 같은 문자/Gump 수명에 전용 확정을 설치한다.
std::uint32_t RawMenuControls::ShowSendMoneyDialog(SaveFortNameDialogContext context,std::uint32_t target) {
    auto& s=*impl_;if (!context.sendMoney || !context.editor.now || !context.translate) throw std::invalid_argument("송금 숫자 창의 실제 장치 누락");
    EnableTextEntry(context.editor);s.BindSaveFortDialog();if (s.saveFortBuilding) throw std::logic_error("숫자 창 생성 안의 재귀 생성 미지원");s.saveFortBuilding=&context;
    struct Reset { Impl& state;~Reset() { state.saveFortBuilding=nullptr; } }; // 생성 성공/실패와 무관하게 지역 문맥 별칭만 반납한다.
    Reset reset{s};return s.saveFortDialog->ShowMoney(target);
}
//설명 창은 생성 중 문맥과 정상/예외 반납을 기존 공통 입력창 장치에 연결한다.
std::uint32_t RawMenuControls::ShowBattleDescriptionDialog(SaveFortNameDialogContext context,std::optional<std::string_view> initial) {
    auto& s=*impl_;if (!context.battleDescription || !context.editor.now || !context.translate) throw std::invalid_argument("전투 설명 창의 실제 문자/번역/확정 장치 누락");
    EnableTextEntry(context.editor);s.BindSaveFortDialog();if (s.saveFortBuilding) throw std::logic_error("전투 설명 창 생성 안의 재귀 생성 미지원");s.saveFortBuilding=&context;
    struct Reset { Impl& state;~Reset() { state.saveFortBuilding=nullptr; } }; //정상/예외 반환에서 지역 생성 문맥 별칭만 반납한다.
    Reset reset{s};return s.saveFortDialog->ShowDescription(initial);
}
// 실제 반납 전까지 같은 root/자식 필드를 읽으며 등록 또는 별도 복사본으로 대체하지 않는다.
const SaveFortNameDialogNode* RawMenuControls::SaveFortNameNode(std::uint32_t token) const { return Find(impl_->saveFortRoots,token); }
// Session 장치가 사라지기 전에 부분 생성도 같은 등록표·지연 Kill·자식 우선 소멸로 반납한다.
void RawMenuControls::CloseSaveFortNameDialogs() {
    auto& s=*impl_;
    for (std::size_t id=1;id<s.common.create.entries.size();++id) { const auto token=s.common.create.entries[id];if (s.saveFortOwned.contains(token)) { const auto* node=s.common.node(token);if (node && !(node->flags&0x10000U)) s.common.lifetime.Kill(token); } } // 부착 전 실패한 등록 자식도 함께 정리한다.
    s.common.lifetime.Cleanup();
    while (!s.saveFortOwned.empty()) { const auto token=*s.saveFortOwned.begin();if (std::find(s.common.create.entries.begin(),s.common.create.entries.end(),token)!=s.common.create.entries.end()) throw std::logic_error("Save as 정리 뒤 등록 노드 잔류");Release(token); } // 기본 생성 전 미등록 할당만 직접 반납한다.
}
void RawMenuControls::CloseTextEntries() { if (impl_->textEntries) impl_->textEntries->Close(); } // 같은 공통 Kill/Cleanup이다.
// 현재 실제 Client 파일/설정을 같은 공통 장치의 GIF 공장에 한 번 연결한다.
// 같은 공통 수명에 실제 영상 장치를 처음 한 번만 연결한다.
RawMovieControls& RawMenuControls::EnableMovies(RawMovieContext context) { auto& s=*impl_;if (!s.movies) s.movies=std::make_unique<RawMovieControls>(s.common,std::move(context));return *s.movies; }
// 현재 singleton 소유자와 실제 반납 경계를 조회/실행한다.
RawMovieControls* RawMenuControls::Movies() const { return impl_->movies.get(); }
void RawMenuControls::CloseMovies() { if (impl_->movies) impl_->movies->Close(); } // Gump scalar가 singleton을 지울 때까지 살아 있다.
RawBackgroundGifControls& RawMenuControls::EnableBackgroundGifs(RawBackgroundGifContext context) { auto& s=*impl_;if (!s.gifWindows) s.gifWindows=std::make_unique<RawBackgroundGifControls>(s.common,std::move(context),[&s](auto token,auto event,auto first,auto second) { return s.BaseHelp(token,event,first,second); });return *s.gifWindows; }
std::uint32_t RawMenuControls::CreateHtmlWindow(RawHtmlWindowContext context,std::uint32_t width,std::uint32_t height) { return impl_->CreateHtml(std::move(context),width,height); } // 실제 부모 생성자다.
const HtmlWindowGump* RawMenuControls::HtmlBackend() const { return impl_->htmlWindow.get(); } // 같은 원문 본체다.
std::uint32_t RawMenuControls::ProcessHtmlMetadata(std::uint32_t token,std::span<char> buffer) { if (!impl_->htmlMetadata) throw std::logic_error("HTML 실제 부모 미설치");return impl_->htmlMetadata->Process(token,buffer); } // 현재 물리 버퍼를 복사하지 않는다.
std::uint32_t RawMenuControls::ShowHtmlWindow(RawHtmlWindowContext context,std::string_view source,std::uint32_t suppress,std::uint32_t width,std::uint32_t height) { impl_->BindHtml(std::move(context));return impl_->htmlFactory->Show(source,suppress,width,height); } // 같은 공통 부모/전체 공장만 호출한다.
std::string RawMenuControls::ResolveHtmlWindowLink(std::uint32_t token) const { return impl_->HtmlLink(token); } // 살아 있는 실제 소유 바이트를 복사해 반환한다.
// 원문4a00c0과 같은 Help/명령/외부 링크 분배기를 현재 부모 바이트에 적용한다.
void RawMenuControls::ActivateHtmlWindowLink(std::uint32_t token) { impl_->HelpLink(impl_->HtmlLink(token)); }
void RawMenuControls::ActivateHelpLinkText(std::string_view text) { impl_->HelpLink(text); } // 같은현재Help/script/external장치를선택하며전용OS정책을중복하지않는다.
// 원본004cc210의 Cheat 자식은 controlled 세로 메뉴가 아닌 직접 생성한 단일 명령 메뉴다.
std::uint32_t RawMenuControls::CreateCheatMenu(const std::function<std::string(std::string_view)>& translate,const std::function<std::uint32_t()>& command) {
    auto& s=*impl_;const auto token=s.Allocate(0xb90,0);if (!token) return 0;
    if (!translate) throw std::logic_error("Cheat 메뉴의 현재 번역 미연결");const auto label=translate("Get 10,000");
    if (!command) throw std::logic_error("Cheat 메뉴의 현재 명령 미연결");const MenuGumpConstructionEntry entry{label,0x10181U,command(),10000U,1U};
    return s.widgets->Construct(token,std::span(&entry,1),0x80000U);
}
void RawMenuControls::CloseHtmlWindows() { impl_->CloseHtml(); } // 실제 공통 수명을 사용한다.
// 현재 부착된 실제 부모만 사용자 선택을 받는 창으로 조회한다.
bool RawMenuControls::HtmlWindowsOpen() const {
    const auto& s=*impl_;for (const auto& [token,node]:s.htmlRoots) if (s.htmlConstructed.contains(token) && node->parent && (node->flags&1U) && !(node->flags&0x10000U)) return true; // 생성만 된 미부착 부모와 Kill된 부모를 표시 상태에 합치지 않는다.
    return false;
}
// 메타 카운터가0으로 돌아간 뒤에도 같은 실제 직계 메뉴를 보고한다.
std::uint32_t RawMenuControls::HtmlMenuColumns() const {
    const auto& s=*impl_;const auto* root=s.common.life.dialogCount ? Find(s.htmlRoots,s.common.life.dialogs[s.common.life.dialogCount-1]) : nullptr;if (!root) return 0;std::uint32_t count{};
    for (auto child=root->child;child;child=s.common.node(child)->next) if (s.menus.contains(child)) ++count; // 같은 부모의 현재 형제 연결만 읽고 하위 팝업은 열로 세지 않는다.
    return count;
}
// 현재 실제 부모에 Kill을 전달하고 같은 입력 드레인 안에서 소멸하지 않는다.
void RawMenuControls::RequestCloseHtmlWindows() {
    auto& s=*impl_;for (const auto& [token,node]:s.htmlRoots) if (s.htmlConstructed.contains(token) && !(node->flags&0x10000U)) s.common.lifetime.Kill(token); // Kill은 저장소 반납과 달라 같은 map 순회를 보존한다.
}
RawBackgroundGifControls* RawMenuControls::BackgroundGifs() const { return impl_->gifWindows.get(); } // 같은 실제 소유자만 조회한다.
void RawMenuControls::CloseBackgroundGifs() { if (impl_->gifWindows) impl_->gifWindows->Close(); } // 실제 공통 Kill/Cleanup이다.
// 전체 실제 Chat 생성자는 네 자식과 공유 버퍼를 원문 순서대로 조립한다.
std::uint32_t RawMenuControls::CreateChatWindow(RawChatWindowContext context) { auto& s=*impl_;s.BindChat(std::move(context),*this);return s.chatWindow->Create(); }
std::uint32_t RawMenuControls::ChatWindowRoot() const { const auto& s=*impl_;if (!s.chatContext) return 0;const auto token=s.chatContext->globals->window.current;const auto* node=Find(s.chatRoots,token);return node && !(node->flags&0x10000U) ? token : 0U; } // 현재 전역을 임의 복구하지 않는다.
//이름/접두를따로캐시하지않고원문이사용한현재Chat과실제입력을호출위치에서읽는다.
bool RawMenuControls::ChatContainsRecipient(std::string_view name) const { const auto& s=*impl_;if (!s.chatContext || !s.chatWindow) throw std::logic_error("현재Chat의대상포함검사장치없음");return s.chatWindow->ContainsRecipient(s.chatContext->globals->window.current,name); }
// 원문0042e410은 현재 Chat을 다시 읽으며 입력 표시 자체와 별도 부모 사건이다.
bool RawMenuControls::OpenChatInput(const InputEvent& event) {
    auto& s=*impl_;return DispatchChatInputKey(event,[&s] { return s.chatGeometry ? s.chatGeometry->InputVisible() : 0U; },
        [&s] { if (s.chatGeometry) s.chatGeometry->SetInputVisible(s.chatContext->globals->window.current,1); },
        [&s] { if (s.chatContext && s.chatContext->globals->window.current) s.common.events.Bubble(s.chatContext->globals->window.current,0x02000088U,0,1); });
}
// Chat 생성 전/정리 후에는 원문 전역0처럼 효과가 없고 요청 소비는 호출자가 수행한다.
void RawMenuControls::ToggleChatInput() { if (impl_->chatGeometry) impl_->chatGeometry->ToggleInputVisible(); }
// 원문 수신 뒤의 표시도 현재 Chat을 재조회하고 같은 실제 부모 체인에 사건을 전달한다.
void RawMenuControls::ShowChatWindow() { auto& s=*impl_;if (s.chatContext && s.chatContext->globals->window.current) s.common.events.Bubble(s.chatContext->globals->window.current,0x02000088U,0,1); }
// 팔레트 교체 전 값을 저장하지 않고 같은 현재 Chat 글자색을 읽는다.
std::uint32_t RawMenuControls::ChatMessageColor() const { return impl_->palette.named.at(33).index; }
const ChatWindow* RawMenuControls::ChatBackend() const { return impl_->chatWindow.get(); } // 실제 설치한 본체다.
const HudChatGeometry* RawMenuControls::ChatGeometryBackend() const { return impl_->chatGeometry.get(); } // 같은 현재 자식 기하다.
void RawMenuControls::AppendChatLog(std::uint32_t token,std::string_view text,std::span<const std::uint32_t> context) { auto& s=*impl_;if (!s.chatWindow) throw std::logic_error("Chat 실제 로그 처리기 없음");s.chatWindow->AppendLog(token,text,context); } // 같은 실제 공유 로그/스타일 파서와 원문42eca0 부모를 사용한다.
// 원문0042f100의 현재 root 관문과 자식 문맥/스크롤 보존은 기존 동일 AppendLog 본체로 실행한다.
void RawMenuControls::PrintChat(std::string_view text) { const auto& s=*impl_;const auto token=s.chatContext ? s.chatContext->globals->window.current : 0U;if (token) AppendChatLog(token,text); }
// 색을 읽은 뒤의 서식 처리와 현재 Chat 포인터 재조회를 공통 로그 부모에 공급한다.
void RawMenuControls::ForwardDiagnosticChat(std::uint32_t enabled,std::string_view format) {
    auto& s=*impl_;TraceChatHooks hooks;hooks.color=[&s] { return s.palette.named.at(9).index; };
    hooks.currentChat=[&s] { return s.chatContext ? s.chatContext->globals->window.current : 0U; };
    hooks.append=[this](auto token,auto text,auto context) { AppendChatLog(token,text,context); };
    ForwardTraceToChat(enabled,format,hooks);
}
std::uint32_t RawMenuControls::InvokeChatCommand(std::uint32_t callback) {
    auto& s=*impl_;if (!s.chatContext) throw std::logic_error("Chat 실제 명령 문맥 없음");
    if (callback==0x42f680U) { if (const auto token=s.chatContext->globals->window.current) { const auto* node=Find(s.chatRoots,token);if (!node) throw std::logic_error("Chat clear 실제 현재 root 없음");s.title->ReplaceText(node->text,std::span("",1),0);s.title->RequestBottom(node->text); }return 0; } // 원문은 완료 입력 줄만 제거하며 미완료 끝 줄을 보존한다.
    if (callback==0x42e520U) { if (!s.chatContext->quit) throw std::logic_error("Chat 실제 종료 사건 예약 미연결");s.chatContext->quit(s.ChatRead(0x542944),0,0);return 0; }throw std::logic_error("Chat 지원하지 않는 원문 callback"); // 현재 전체DWORD 사건을 예약 시점에 읽는다.
}
void RawMenuControls::CloseChatWindows() {
    auto& s=*impl_;
    for (std::size_t id=1;id<s.common.create.entries.size();++id) { const auto token=s.common.create.entries[id];const auto* node=s.chatOwned.contains(token) ? s.common.node(token) : nullptr;if (node && !(node->flags&0x10000U)) s.common.lifetime.Kill(token); } // 실제 미부착/부분 자식도 등록표에서 반납한다.
    s.common.lifetime.Cleanup();
    while (!s.chatOwned.empty()) { const auto token=*s.chatOwned.begin();if (std::find(s.common.create.entries.begin(),s.common.create.entries.end(),token)!=s.common.create.entries.end()) throw std::logic_error("Chat 정리 뒤 등록 객체 잔류");Release(token); } // 기본 생성 전 저장소만 직접 반납한다.
}
void RawMenuControls::OpenMetaParticipant(std::uint32_t participant,ScreenPoint point) { impl_->OpenMetaParticipant(participant,point); } //같은CS/공통메뉴/객체부착공장만선택한다.
void RawMenuControls::BindMetaObjectInput(NativeMetaObjectInputHooks& hooks) {
    hooks.playerMenu=[this](auto participant,auto point) { OpenMetaParticipant(participant,point); };
    hooks.begin=[this] { impl_->widgets->BeginFancy(); };hooks.title=[this](auto text) { impl_->controls->AddTitle(text); };
    hooks.item=[this](auto text,auto command,auto parameter) { impl_->controls->AddText(text,command,parameter,true,true,false); };
    hooks.reference=[this](auto object,auto point) { const auto token=impl_->menu->Current();impl_->menu->AttachObjectCurrent(object,point.x,point.y);impl_->popup=token;impl_->common.changed(); };
} //현재 controlled 공장을 빌려 원문 호출 위치에서만 메뉴를 만들고 객체에 부착한다.
//현재 controlled 메뉴 크기를 읽은 뒤 화면 좌표를 절삭하고 원문 object0 부착으로 스택을 반납한다.
void RawMenuControls::OpenMetaSailMenu(std::uint32_t parameter,ScreenPoint point,const std::function<std::string(std::string_view)>& translate) {
    if (!translate) throw std::logic_error("메타 항해 메뉴의 현재 번역 장치 미연결");auto& s=*impl_;s.widgets->BeginFancy();s.controls->AddTitle(translate("Battle Island\n"));s.controls->AddText(translate("Sail to here"),0x0200006cU,parameter,true,true,false);
    const auto token=s.menu->Current();const auto* node=Find(s.menus,token);if (!node) throw std::logic_error("메타 항해 메뉴의 실제 current 없음");const auto y=CameraFtolLow(static_cast<double>(point.y)-static_cast<double>(node->baseHeight)*0.5),x=CameraFtolLow(static_cast<double>(point.x)-static_cast<double>(node->baseWidth)*0.5);
    s.menu->AttachObjectCurrent(0,x,y);s.popup=token;s.common.changed();
}
// 실제 현재 토큰의 생존 여부만 조회한다. 원문이 보존하는 죽은 current 전역을 임의0으로 쓰지 않는다.
std::uint32_t RawMenuControls::NsInfoRoot() const { const auto& s=*impl_;if (!s.nsContext) return 0;const auto token=s.nsContext->globals->current;const auto* node=Find(s.nsRoots,token);return node && !(node->flags&0x10000U) ? token : 0U; }
// 공통 기본 버튼 처리기는 실제 특수 파생의 동일 기본 주소를 빌린다.
ButtonGumpNode* RawMenuControls::BaseButton(std::uint32_t token) const { if (auto* node=Find(impl_->nsButtons,token)) return node;return Button(token); }
// 미부착/부분 생성도 실제 등록표와 자식 우선 Kill/Cleanup으로만 반납한다.
void RawMenuControls::CloseNsInfo() {
    auto& s=*impl_;for (std::size_t id=1;id<s.common.create.entries.size();++id) { const auto token=s.common.create.entries[id];const auto* node=s.nsOwned.contains(token) ? s.common.node(token) : nullptr;if (node && !(node->flags&0x10000U)) s.common.lifetime.Kill(token); } // 부모에 붙기 전의 실제 자식도 반납하며 죽은 등록 칸을 다시 Kill하지 않는다.
    s.common.lifetime.Cleanup();
    while (!s.nsOwned.empty()) { // new 성공 뒤 기본 생성자 전 번역 실패로 미등록 상태인 저장소만 별도 반납한다.
        const auto token=*s.nsOwned.begin();if (std::find(s.common.create.entries.begin(),s.common.create.entries.end(),token)!=s.common.create.entries.end()) throw std::logic_error("NSInfo 정리 뒤 실제 등록 객체가 남음");Release(token); // 미등록 id0으로 공통 Kill을 호출하지 않는다.
    }
    s.common.changed();
}
// controlled 스택의 실제 루트 메뉴를 공통 루트에 부착한다.
void RawMenuControls::Open(ScreenPoint point,const std::function<void(const MenuGumpWidgets&,const MenuGumpControls&,const MenuGump&)>& builder) {
    Close();auto& s=*impl_;if (!builder || s.menuState.index) throw std::invalid_argument("실제 메뉴 builder/controlled 스택 계약 오류");
    builder(*s.widgets,*s.controls,*s.menu);if (s.menuState.index!=1) throw std::logic_error("실제 메뉴 builder 루트 한 칸 필요");s.popup=s.menu->Current();s.menu->AttachCurrent(point.x,point.y,s.common.create.collection.root);s.common.changed();
}
// 원본객체Open이이미부착한같은메뉴를기록한다. 호스트의자동두번째부착은수행하지않는다.
void RawMenuControls::OpenAttached(const std::function<std::uint32_t(const MenuGumpWidgets&,const MenuGumpControls&,const MenuGump&)>& builder,bool closeExisting) {
    if (closeExisting) Close();auto& s=*impl_;if (!builder || s.menuState.index) throw std::invalid_argument("객체메뉴 builder/controlled 스택계약오류");
    const auto root=builder(*s.widgets,*s.controls,*s.menu);if (s.menuState.index) throw std::logic_error("객체메뉴 부착뒤controlled스택잔존");
    if (root && (!s.menus.contains(root) || s.common.node(root)->parent!=s.common.create.collection.root)) throw std::logic_error("객체메뉴 실제루트부착필요");
    s.popup=root;s.common.changed();
}
// 메뉴 작성 뒤 실제 버튼의 +3c/+4c/+50을 읽고, 원문 Help/Options의 서로 다른 flags 작성 시점도 보존한다.
// 원본: 004cebf0(10.78), Help 004ceca5..004ced97 / Options 004ceda8..004cee34. CD의 다른 부모에는 적용하지 않는다.
std::uint32_t RawMenuControls::OpenMainMenuPopup(std::uint32_t button,bool options,const std::function<std::uint32_t(const MenuGumpWidgets&,const MenuGumpControls&,const MenuGump&)>& builder) {
    auto& s=*impl_;std::uint32_t result{};
    OpenAttached([&](const auto& widgets,const auto& controls,const auto& menu) {
        const auto token=builder(widgets,controls,menu);auto* anchor=s.common.node(button);
        if (!anchor || !s.menus.contains(token)) throw std::logic_error("메인 팝업의 실제 버튼/메뉴 없음");
        auto& popup=*s.menus.at(token);const auto x=static_cast<float>(static_cast<double>(anchor->baseWidth)*0.5+anchor->x);
        const auto y=options ? static_cast<float>(static_cast<double>(anchor->y)-40.0) : anchor->y; // 원문005069bc의float40이다.
        if (options) popup.menuFlags|=0x04000000U;
        s.Attach(token,x,y,s.common.create.collection.root,0);
        s.common.tree.AddDepth(token,0U-90U-popup.depth);s.SetModal(token,true);
        if (!options) popup.menuFlags|=0x04004000U;
        result=token;return token;
    },false);
    return result;
}
// 원본의 sticky 팝업 삭제를 같은 수명 경로로 실행한다.
void RawMenuControls::Close() { auto& s=*impl_;s.input->ClosePopups();s.common.lifetime.Cleanup();s.common.changed(); }
// 지식 카드의 화면 크기·번역·Gump 작성 장치를 만든다. 미션(F6)과 메인 메뉴가 같은 작성기를 쓰며 게임 조회는 호출자가 채운다(2026-12-30 CP1593에서 OpenKnowledge로부터 분리).
// 첫 controlled 생성 직전에만 기존 팝업을 정리한다. 카드별 생성은 같은 원본 처리기다.
KnowledgeMenuHooks RawMenuControls::KnowledgeWriter(KnowledgeMenuState& state,std::span<const o::RiftTypeRecord> types,std::function<std::string(std::string_view)> translate,std::uint32_t language) {
    if (!translate) throw std::invalid_argument("지식 창 실제 번역 경계 누락");auto& s=*impl_;
    state.width=s.common.create.screenWidth;state.height=s.common.create.screenHeight;state.language=language;
    KnowledgeMenuHooks hooks;hooks.translate=translate;hooks.description=[types,translate](std::uint32_t type) { return translate(types[type].description); };
    hooks.begin=[this,&s,created=std::make_shared<std::size_t>()] { if (!(*created)++) Close();return s.widgets->BeginVertical(0); };hooks.node=[&](std::uint32_t token)->MenuGumpNode& { const auto node=Find(s.menus,token);if (!node) throw std::logic_error("지식 카드 현재 노드 없음");return *node; };
    hooks.title=[&](std::string_view text) { s.controls->AddTitle(text); };hooks.separator=[&] { s.controls->AddSeparator(); };
    hooks.item=[&](std::string_view text,std::uint32_t command,KnowledgeParameter parameter,bool enabled) {
        std::uint32_t value{};
        if (std::holds_alternative<std::uint32_t>(parameter)) value=std::get<std::uint32_t>(parameter);
        else { if (std::get<std::string>(parameter)!="themeHelp") throw std::logic_error("지식 창 정적 도움말 문자열 계약");value=0x61000001U; } // 클론 호스트의 정적 themeHelp 수명 토큰이다. 원본 주소를 역참조하지 않는다.
        s.controls->AddText(text,command,value,true,enabled,false);
    };
    hooks.attach=[&](std::int32_t x,std::int32_t y) { s.menu->AttachCurrent(x,y,s.common.create.collection.root); };
    hooks.push=[&](std::uint32_t token) { s.common.tree.Push(token); };hooks.pop=[&](std::uint32_t token) { const auto node=s.common.node(token);s.common.attach(token,node->x,node->y,0,0); };
    hooks.width=[&](std::uint32_t token,float value) { s.menu->SetWidth(token,value); };hooks.height=[&](std::uint32_t token,float value) { s.menu->SetHeight(token,value); };
    hooks.position=[&](std::uint32_t token) { return s.common.collection.Position(token); };hooks.mark=[&](std::uint32_t command) { s.popupState.Mark(command); };
    return hooks;
}
// 작성한 카드 토큰을 현재 지식 창으로 기록한다. 하나라도 만들었으면 참이다.
bool RawMenuControls::KeepKnowledge(std::vector<std::uint32_t> tokens) {
    auto& s=*impl_;if (s.menuState.index) throw std::logic_error("지식 창 작성 뒤 controlled 스택 잔존");
    s.knowledge=std::move(tokens);s.popup=s.knowledge.empty() ? 0 : s.knowledge.front();s.common.changed();return !s.knowledge.empty();
}
// 미션의 현재 기술·제외 목록으로 카드를 연다. Player가 알려지지 않았거나 메타맵이면 열지 않는다.
bool RawMenuControls::OpenKnowledge(RawCampaignSession& session,std::function<std::string(std::string_view)> translate,std::uint32_t language,KnowledgeMenuKind kind) {
    if (!translate) throw std::invalid_argument("지식 창 실제 번역 경계 누락");if (!session.PlayerKnown() || session.Core().ownerMode.challenge) return false;
    KnowledgeMenuState state;auto hooks=KnowledgeWriter(state,session.Core().types,std::move(translate),language);return KeepKnowledge(session.ShowKnowledge(state,std::move(hooks),kind));
}
// 메인 메뉴에는 월드·Player가 없으므로 모든 유닛을 보유한 것으로 답하고 제외·생산 중은 없다. 커서도 들고 있지 않다.
bool RawMenuControls::OpenMainMenuKnowledge(const GameAssets& assets,std::span<const o::RiftTypeRecord> types,std::uint32_t templeProduct,std::function<std::string(std::string_view)> translate,std::uint32_t language) {
    KnowledgeMenuState state;auto hooks=KnowledgeWriter(state,types,std::move(translate),language);state.templeProduct=templeProduct;
    hooks.blocked=[] { return false; };hooks.cancel=[] {};hooks.currentTechnology=[] { return 0U; };hooks.owns=[](auto,auto) { return true; };
    hooks.mana=BindAiTypeRequiredEnergy(assets,types);hooks.inProduction=[](auto) { return false; };hooks.excluded=[](auto) { return false; };
    if (!KeepKnowledge(ShowKnowledgeMenu(types,state,hooks))) return false;
    // 메인 메뉴의 부모가 모달이라 루트에 따로 붙은 카드는 입력을 받지 못한다. 나머지 카드를 첫 카드의 자식으로 옮기고 첫 카드를 도움말·옵션 팝업처럼 모달로 만든다.
    // 첫 카드가 팝업 정리 대상이므로 바깥 누름·ESC·항목 선택이 모두 전체 창을 함께 닫고, 닫히면 메인 메뉴가 다시 모달이 된다.
    auto& s=*impl_;const auto front=s.knowledge.front();const auto left=s.common.node(front)->x,top=s.common.node(front)->y; // 화면 좌표를 첫 카드 기준으로 바꾸는 원점이다.
    for (const auto token:s.knowledge) if (token!=front) { auto& node=*s.common.node(token);const auto x=node.x-left,y=node.y-top;s.common.tree.Push(token);node.flags&=~0x4000U;s.Attach(token,x,y,front,1); } // 화면 안 맞춤은 첫 부착에서 끝났으므로 다시 하지 않는다.
    s.common.tree.AddDepth(front,0U-90U-s.common.node(front)->depth);s.SetModal(front,true);s.menus.at(front)->menuFlags|=0x04000000U;s.common.changed();return true; // 카드 밖을 누르면 스스로 닫히는 메뉴 플래그다(도움말 팝업과 같다).
}
// 지식 카드는 모두 같은 실제 루트의 팝업이며 다른 팝업이 닫은 뒤 stale 토큰은 열림으로 세지 않는다.
bool RawMenuControls::KnowledgeOpen() const {
    const auto& s=*impl_;
    // 살아 있는 실제 카드 하나라도 표시/부착되어 있으면 같은 창이 열려 있다.
    for (const auto token:s.knowledge) { const auto node=Find(s.menus,token);if (node && (node->flags&1) && !(node->flags&0x10000) && node->parent==s.common.create.collection.root) return true; }return false;
}
// HTML 메타가 이미 연 controlled 열을 유지하며 Session은 게임 조회만 공급한다.
void RawMenuControls::AppendThemeTechnology(RawCampaignSession& session,std::uint32_t target,std::int32_t theme,std::function<std::string(std::string_view)> translate) { AppendTechnology(session,target,std::move(translate),theme); } //원소별 요청도 같은 실제 작성기를사용한다.
//현재 HTML 열에 부착/제목/구분선을 추가하고 모든행을 기존 AddText로 전달한다.
void RawMenuControls::AppendTechnology(RawCampaignSession& session,std::uint32_t target,std::function<std::string(std::string_view)> translate,std::optional<std::int32_t> theme) {
    if (!translate) throw std::invalid_argument("원소 기술 목록 번역 장치 없음");auto& s=*impl_;TechnologyListMenuHooks hooks;hooks.translate=translate;
    hooks.description=[&session,translate](auto type) { return translate(session.Core().types[type].description); };hooks.learnCommand=[] { return 0x020000d5U; }; //00542a48의 원문 GetNewTech 명령이며 실제 선택 후 부모는 별도 분배기다.
    hooks.format=[](auto pattern,auto description,auto level) { std::array<char,256> text{};const std::string format(pattern),name(description);const auto count=std::snprintf(text.data(),text.size(),format.c_str(),name.c_str(),level);if (count<0 || static_cast<std::size_t>(count)>=text.size()) throw std::length_error("원문 기술 행256BYTE 서식 범위");return std::string(text.data(),static_cast<std::size_t>(count)); };
    hooks.item=[&s](auto label,auto command,auto parameter,bool enabled) { s.controls->AddText(label,command,parameter,true,enabled,false); };hooks.reference=[&s](auto target) { s.widgets->Reference(s.menu->Current(),target); };hooks.separator=[&s] { s.controls->AddSeparator(); };
    hooks.themeName=[translate](auto theme) { return translate(RawObjectMenuInfo::ThemeName(theme)); };hooks.doNothingCommand=[] { return 0x02000089U; };hooks.upgradeCommand=[] { return 0x020000d4U; }; //00542918/00542a44의실제명령초기값이다.
    hooks.formatString=[](auto pattern,auto value) { std::array<char,256> text{};const std::string format(pattern),input(value);const auto count=std::snprintf(text.data(),text.size(),format.c_str(),input.c_str());if (count<0 || static_cast<std::size_t>(count)>=text.size()) throw std::length_error("전체기술목록 문자열256BYTE 서식범위");return std::string(text.data(),static_cast<std::size_t>(count)); };
    hooks.formatNumber=[](auto pattern,auto value) { std::array<char,256> text{};const std::string format(pattern);const auto count=std::snprintf(text.data(),text.size(),format.c_str(),value);if (count<0 || static_cast<std::size_t>(count)>=text.size()) throw std::length_error("전체기술목록 숫자256BYTE 서식범위");return std::string(text.data(),static_cast<std::size_t>(count)); };session.AppendTechnologyMenu(target,std::move(hooks),theme);
}
// 커서 Take 등의 실행 중 스택이 현재 메뉴를 참조할 수 있으므로 원본의 지연 삭제 시점을 보존한다.
void RawMenuControls::RequestClosePopups() { auto& s=*impl_;s.input->ClosePopups();s.common.changed(); }
// 파일 팔레트의 실제 기본색을 생성 전역과 Draw 전역에 함께 공급한다.
void RawMenuControls::BindColorMaps(std::function<const std::array<ColorMap,9>&()> current) { if (!current) throw std::invalid_argument("메뉴 현재9색표 조회기 누락");impl_->currentColorMaps=std::move(current); } // 소비 순간의 같은 표를 읽는다.
void RawMenuControls::SetPalette(const PaletteColorTable& palette) {
    const auto dim=std::find_if(palette.named.begin(),palette.named.end(),[](const NamedPaletteColor& color) { return color.red==47 && color.green==24 && color.blue==17; }); // 원본005c78d0/CD0055bad4의 실제 목표 RGB다.
    if (dim==palette.named.end()) throw std::invalid_argument("메뉴 원본 비활성/그림자 색 전역 없음");
    const auto information=std::find_if(palette.named.begin(),palette.named.end(),[](const NamedPaletteColor& color) { return color.red==219 && color.green==213 && color.blue==203; }); // 원본005b5dc8과 CD 대응의 실제 기본 설명 색이다.
    if (information==palette.named.end()) throw std::invalid_argument("원본 설명 기본색 전역 없음");
    auto& s=*impl_;s.palette=palette;s.hintState.white=palette.basic[7];s.hintState.black=palette.basic[0];s.helpState.color=s.bodyState.color=information->index;s.helpState.buttonUnused=palette.named.at(9).index;s.widgetState.foreground=palette.basic[7];s.widgetState.shadow=dim->index;s.drawState.foreground=palette.basic[7];s.drawState.disabled=dim->index;SetGumpBackgroundColors(s.backgroundState,palette);if (s.textEntries) s.textEntries->SetPalette(palette); // 같은 현재 팔레트를 편집 배경/선택에도 공급한다.
    // 원문 ScrollingText(149767행)는 Slider에 현재 갈색(005acd24, 색 표9)과 검정(005a4058, 기본0)을 넘긴다. 검정이 화살표 삼각형 색이다.
    // 2026-11-09: fortGump TYPE/프레임1을 넘겨 화살표가 팔레트1번(붉은 갈색)으로 그려지던 차이를 고쳤다(webpj WB02-H 오라클 대조 보고).
    s.titleState.sliderType=palette.named.at(9).index;s.titleState.sliderFrame=palette.basic[0];
}
// 현재 노드를 원본 수집·정렬 순서로 같은8비트 표면에 출력한다.
void RawMenuControls::Draw(std::span<std::uint8_t> pixels,int pitch,int height,const PaletteColorTable& palette,const GumpShadeMaps& maps,std::optional<ScreenRect> clip) {
    auto& s=*impl_;const auto region=clip.value_or(ScreenRect{0,0,s.common.create.screenWidth,height}); //독립 표시/10.72의 기존 전체 수집 계약이다.
    std::array<o::RenderCollectionEntry,kDrawSubmissionCapacity> entries{};const auto count=CollectDrawing({0,0,s.common.create.screenWidth,height},entries,kDrawSubmissionCapacity);
    auto used=std::span(entries).first(static_cast<std::size_t>(count));SortDrawEntries(used,s.assets.Edition());
    WithDrawing(pixels,pitch,height,palette,maps,region,[&](const DrawingToken& draw) { for (const auto& entry:used) draw(entry.token); }); //기존 분리 경로의 정렬/출력 순서를 유지한다.
}
// 별도 UI 목록이나 전체 화면 사본을 만들지 않고 원문의 현재 dirty를 실제 수집기에 전달한다.
std::int32_t RawMenuControls::CollectDrawing(ScreenRect clip,std::span<o::RenderCollectionEntry> output,std::int32_t limit) const { return impl_->common.collection.Collect(clip,output,limit); }
// 모든 종류의 통합 정렬/출력 동안 같은 UI 장치를 한 번만 유지한다. 토큰 함수는 본문 밖에 보관하면 안 된다.
void RawMenuControls::WithDrawing(std::span<std::uint8_t> pixels,int pitch,int height,const PaletteColorTable& palette,const GumpShadeMaps& maps,ScreenRect region,const std::function<void(const DrawingToken&)>& body) {
    auto& s=*impl_;if (s.activeText || !body) throw std::logic_error("실제 메뉴 Draw 재진입/본문 누락");SetPalette(palette);
    if (s.currentColorMaps) { const auto& currentMaps=s.currentColorMaps();s.pictureColors=currentMaps[7];s.metaDisabled=currentMaps[2]; } // 초기cache와후속43c010갱신을같은그림소비자에반영한다.
    SetGumpDrawClip(s.clip,region);GumpPixelTarget target(pixels,pitch,height,s.clip);GumpTextDraw text(s.fonts,MakeGumpGlyphPixelHooks(target,s.colors),s.assets.Edition());GumpBackgroundPixelTarget bgPixels(target,s.backgroundAssets,maps,s.colors.vfxColors);MarkupPixelTarget picturePixels(target,s.markupAssets,s.colors.vfxColors,s.pictureColors);
    std::unique_ptr<ImageGumpPixelTarget> helpPictures; // 10.78 전용 Help를 설치한 판본에서만 해당 픽셀 처리기를 생성한다.
    if (s.helpImage) { helpPictures=std::make_unique<ImageGumpPixelTarget>(target,s.assets,s.pictureColors,[](auto) -> ColorMap { throw std::logic_error("Help 모드8 이외 소유자 색표 미연결"); });s.activeImage=helpPictures->Hooks({}); }
    if (s.metaImage) s.activeMetaImage=BindMetaImagePixels({},target,s.colors.vfxColors,s.metaDisabled);
    if (s.imageList) s.activeImageListFill=[&target](auto rect,auto color) { target.Fill(rect,color,true); };
    s.activeText=&text;s.activeBackground=bgPixels.Hooks(s.clip);s.activePicture=picturePixels.Hooks({});GumpDrawHooks draw;
    // 예외 반환에서도 현재 표면을 참조한 일시 훅을 파기해 다음 출력에 댕글링 참조를 남기지 않는다.
    struct ResetDraw {
        Impl& state; // 현재 출력 동안만 연결된 실제 픽셀 문맥이다.
        ~ResetDraw() { state.activeText=nullptr;state.activeBackground={};state.activePicture={};state.activeImage={};state.activeMetaImage={};state.activeImageListFill={}; } // 정상/예외 반환의 같은 정리다.
    } reset{s};
    HudPlayerButtonDrawHooks playerButton;playerButton.node=[&s](auto token)->const HudPlayerButtonNode& { return *s.nsButtons.at(token); };playerButton.bounds=[&s](auto token) { return s.common.collection.Bounds(token); };playerButton.read=[&s](auto address) { return s.NsRead(address); };
    playerButton.background=[&s](auto rect,auto flags,auto type,auto frame) { s.backgroundDraw->Background(rect,flags,type,frame); };playerButton.fill=[&target](auto rect,auto color) { target.Fill(rect,color,false); }; //체크무늬/소유자색변환을추가하지않는다.
    playerButton.type=[&s](auto type) { static_cast<void>(s.nsContext->storage->types.at(type));return type; };playerButton.firstL=[&s](auto type) { return s.nsContext->storage->frames.at(type).Run('L').first; };const auto buttonPixels=bgPixels.Hooks(s.clip);playerButton.shape=[&s,&buttonPixels](auto type,auto frame,auto point) { if (!s.nsContext->storage->shapes.at(type).loaded) return;buttonPixels.shape({type,frame,point,false}); }; //현재공통클립/실제SHP의원색기준점출력을같이쓴다.
    draw.draw=[&](auto token) {
        if (s.imageLists.contains(token)) { s.imageList->Draw(token);return; }
        if (s.metaImages.contains(token)) { s.metaImage->Draw(token);return; }
        if (s.objectHints.contains(token)) s.objectHint->Draw(token);else if (s.movies && s.movies->Node(token)) s.movies->Draw(token,target,s.clip.clip);else if (s.gifWindows && s.gifWindows->Node(token)) s.gifWindows->Draw(token,target);else if (s.textEntries && s.textEntries->Node(token)) s.textEntries->Draw(token,text,target);else if (s.helpButtons.contains(token)) s.common.stones.Draw(token,s.common.collection,text,target);else if (s.helpImages.contains(token)) s.helpImage->Draw(token);else if (const auto* external=s.External(token)) external->draw(token,target,s.colors,*s.backgroundDraw);else if (s.costs.contains(token) || s.plainTexts.contains(token)) s.costText->Draw(token);else if (s.nsButtons.contains(token)) DrawPlayerInfoButton(token,playerButton);else if (s.islandRoots.contains(token) || s.saveFortRoots.contains(token) || s.htmlRoots.contains(token) || s.decorations.contains(token)) s.decoration->Draw(token);else if (s.titles.contains(token)) s.title->Draw(token);else if (s.arrows.contains(token)) s.sliderWidgets->DrawArrow(token,s.common.collection,text,target);
        else if (s.thumbs.contains(token)) s.sliderWidgets->DrawThumb(token,s.common.collection,*s.backgroundDraw);else if (s.Background(token)) s.backgroundDraw->Draw(token);
    };
    MenuGumpDrawHooks mh;mh.node=[&](auto token) { return Find(s.menus,token); };mh.base=s.common.node;GumpDecorationPixelTarget decorationPixels(target,s.assets);BindMenuGumpDrawAssets(mh,s.assets,decorationPixels);
    MenuGumpDraw menuDraw(s.common.create,s.clip,s.drawState,s.common.collection,*s.backgroundDraw,text,*s.style,*s.layout,std::move(mh));BindMenuGumpDraw(draw,[&](auto token)->const MenuGumpDraw* { return s.menus.contains(token) ? &menuDraw : nullptr; });GumpDraw dispatch(s.common.collection,s.clip,std::move(draw));
    const DrawingToken submit=[&](auto token) { if (s.OwnsBranch(token)) dispatch.Draw(token); }; //기존 공통/외부 파생과 빈 기본 Gump의 실제 분배 범위를 유지한다.
    body(submit);
}
// 실제 입력/출력과 같은 현재 배치에서 자동 입력 지점을 읽는다.
std::optional<ScreenPoint> RawMenuControls::Point(std::string_view label) const {
    auto& s=*impl_;
    constexpr std::string_view kMenuCommandPrefix="menu-command:"; // 검사전용명령/인자쌍으로동명이항목의실제누를곳을조회한다.
    std::optional<std::array<std::uint32_t,2>> requested; // 실제항목의두DWORD이며명령을직접실행하거나숨긴항목을열지않는다.
    if (label.starts_with(kMenuCommandPrefix)) {
        std::istringstream fields(std::string(label.substr(kMenuCommandPrefix.size())));std::array<std::uint32_t,2> values{};char comma{}; // 두값은보고서원문과같은16진수다.
        if (!(fields>>std::hex>>values[0]>>comma>>values[1]) || comma!=',' || !(fields>>std::ws).eof()) throw std::invalid_argument("메뉴 항목 조회는 menu-command:명령16진수,인자16진수여야 함");
        requested=values;
    }
    if (const auto* root=s.common.life.dialogCount ? Find(s.saveFortRoots,s.common.life.dialogs[s.common.life.dialogCount-1]) : nullptr) {
        for (const auto& [owner,list]:s.mapLists) if (Find(s.saveFortRoots,owner)==root) for (const auto& [token,name]:{std::pair{list.previous,"Previous Page"},std::pair{list.next,"Next Page"}}) if (label==name) { const auto rect=s.common.collection.Bounds(token);return ScreenPoint{(rect.left+rect.right)/2,(rect.top+rect.bottom)/2}; } // 글자 없는 화살표 버튼은 정해 둔 이름으로 찾는다.
        for (const auto token:{root->ok,root->cancel}) { const auto* node=Find(s.helpButtons,token);if (node && std::string_view(node->label.data())==label) { const auto rect=s.common.collection.Bounds(token);return ScreenPoint{(rect.left+rect.right)/2,(rect.top+rect.bottom)/2}; } } // 실제 최상위 모달의 두 버튼만 현재 공통 경계로 읽는다.
    }
    if (const auto* root=Find(s.helpWindows,s.common.life.currentDialog);root && (root->flags&1U) && root->parent) {
        // 현재 최상위 Help의 실제 버튼만 라벨로 찾으며 숨긴/반납된 창은 노출하지 않는다.
        for (const auto token:{root->backButton,root->learnButton,root->cancelButton}) { const auto* node=Find(s.helpButtons,token);if (node && (node->flags&1U) && node->parent && std::string_view(node->label.data())==label) { const auto rect=s.common.collection.Bounds(token);return ScreenPoint{(rect.left+rect.right)/2,(rect.top+rect.bottom)/2}; } }
    }
    // 가장 위의 실제 모달 HTML 부모에서 돌 버튼의 현재 공통 경계를 읽는다.
    if (const auto* root=s.common.life.dialogCount ? Find(s.htmlRoots,s.common.life.dialogs[s.common.life.dialogCount-1]) : nullptr) {
        for (std::uint32_t index=0;index<root->controlCount;++index) { const auto* node=Find(s.helpButtons,root->controls[index].child);if (node && std::string_view(node->label.data())==label) { const auto rect=s.common.collection.Bounds(root->controls[index].child);return ScreenPoint{(rect.left+rect.right)/2,(rect.top+rect.bottom)/2}; } } // 생성 순서의 실제 controlCount 안에서만 조회한다.
    }
    // 저장된 스타일 원문은 별도 라벨 사본으로 치환하지 않는다.
    for (const auto& [token,node]:s.menus) {
        bool visible=true;
        // 실제 항목과 모든 부모의 현재 visible/dead를 함께 검사한다.
        for (auto current=token;current;current=s.common.node(current)->parent) { const auto flags=s.common.node(current)->flags;if (!(flags&1) || (flags&0x10000)) { visible=false;break; } }
        if (!visible) continue;
        // 현재 보이는 메뉴의 원본 항목과 실제 StyleText를 조회한다.
        for (std::uint32_t index=0;index<node->itemCount;++index) {
        const auto& item=node->items[index];std::string value;
        if (item.styled) {
            // 실제 소유 체인의 모든 일반 문자열 조각을 순서대로 읽는다.
            for (auto part=item.styled;part;part=s.fragments.fragments.at(part).next) { const auto& bytes=s.fragments.fragments.at(part).text;value.append(bytes.begin(),std::find(bytes.begin(),bytes.end(),'\0')); }
        } else value=std::string(item.label.data(),std::find(item.label.begin(),item.label.end(),'\0')-item.label.begin());
        if ((requested ? item.command==(*requested)[0] && item.parameter==(*requested)[1] : value==label) && (node->flags&1)) {
            const auto p=s.common.collection.Position(token);
            // 가로 ItemPosition의 Y는 하위 메뉴 부착점이므로 실제 행 높이와 열 너비로 누를 곳을 구한다.
            if (node->menuFlags&0x40000U) return ScreenPoint{p.x+static_cast<int>((index+0.5F)*node->itemWidth),p.y+static_cast<int>(node->height/2)};
            const auto offset=s.menu->ItemPosition(token,static_cast<std::int32_t>(index));return ScreenPoint{p.x+static_cast<int>(node->width/2),p.y+static_cast<int>(offset[1]+node->heights[index]/2)};
        }
    }
    }
    return {};
}
// 현재 루트 메뉴의 실제 항목 영역을 보고/구형 라벨 어댑터에 빌려준다.
std::vector<GumpControl> RawMenuControls::Controls() const {
    auto& s=*impl_;std::vector<GumpControl> result;const auto* node=Find(s.menus,s.popup);if (!node) return result;const auto position=s.common.collection.Position(s.popup);
    // 원본 항목 크기/활성 flags를 직접 사용한다.
    for (std::uint32_t index=0;index<node->itemCount;++index) {
        // 가로 메뉴는 한 행의 실제 열 경계이며 ItemPosition의 하위 메뉴 부착 높이를 사용하지 않는다.
        if (node->menuFlags&0x40000U) {
            result.push_back({static_cast<int>(index),{position.x+static_cast<int>(index*node->itemWidth),position.y,position.x+static_cast<int>((index+1)*node->itemWidth),position.y+static_cast<int>(node->height)},true,(node->items[index].flags&0x200)==0,true});
        } else {
            const auto offset=s.menu->ItemPosition(s.popup,static_cast<std::int32_t>(index));const auto top=position.y+static_cast<int>(offset[1]);result.push_back({static_cast<int>(index),{position.x,top,position.x+static_cast<int>(node->width),top+static_cast<int>(node->heights[index])},true,(node->items[index].flags&0x200)==0,true});
        }
    }return result;
}
// 원본 생성/소멸 개수와 실제 현재 표시 여부를 구분해 인스턴스 생존을 반환한다.
bool RawMenuControls::HasMenus() const { return impl_->menuState.instances!=0; }
// 정지나 도움말 모달의 다른 카운터를 대신 읽지 않는다.
std::uint32_t RawMenuControls::MenuInstances() const { return impl_->menuState.instances; }
// 동일 원본 처리기를 통해 실제 비용 표시를 생성한다. 다른 판본을 추정하지 않는다.
std::uint32_t RawMenuControls::ShowSp(std::int32_t cost,std::int32_t x,std::int32_t y,std::uint32_t reference) {
    auto& s=*impl_;if (!s.costGump) throw std::logic_error("현재 판본의 비용 표시 미복원");const auto token=s.costGump->Show(cost,x,y,reference);s.common.changed();return token;
}
// 입력/메뉴 콜백이 반환한 뒤 동일 등록표의 가상 소멸/해제를 수행한다.
void RawMenuControls::CleanupFrame() { impl_->common.lifetime.Cleanup(); }
// 현재 실제 노드와 모든 부모의 visible/dead를 읽어 숨긴 메뉴·삭제 예약 표시를 제외한다.
bool RawMenuControls::HasOverlay() const {
    auto& s=*impl_;
    // 이 계층의 실제 각 노드가 공통 트리에서 표시되는지 조회한다.
    for (const auto token:s.common.create.entries) if (s.Node(token) || s.External(token)!=nullptr) {
        bool visible=true;
        // 숨긴 부모 아래 표시 노드를 출력 대상으로 만들지 않는다.
        for (auto current=token;current;current=s.common.node(current)->parent) { const auto flags=s.common.node(current)->flags;if (!(flags&1) || (flags&0x10000)) { visible=false;break; } }
        if (visible) return true;
    }
    return false;
}
// 원본 트리의 현재 visible/dead/부모 관계를 따라 실제 표시 메뉴의 경계를 읽는다.
bool RawMenuControls::Contains(ScreenPoint point) const {
    auto& s=*impl_;
    // 숨긴 하위 메뉴는 조상까지 확인하고 입력 영역에서 제외한다.
    for (const auto& [token,node]:s.menus) {
        bool visible=true;
        // 현재 노드와 모든 실제 부모의 visible/dead를 읽는다.
        for (auto current=token;current;current=s.common.node(current)->parent) { const auto flags=s.common.node(current)->flags;if (!(flags&1) || (flags&0x10000)) { visible=false;break; } }
        if (visible && GumpControlInput::Contains(s.common.collection.Bounds(token),point)) return true;
    }
    return false;
}
// 같은 실제 저장소의 개수/controlled 깊이를 진단 보고에 기록한다.
std::string RawMenuControls::Report() const {
    auto& s=*impl_;std::ostringstream out;if (s.movies) out<<s.movies->Report();out<<"raw_menus\t"<<s.menuState.instances<<'\t'<<s.menuState.index<<'\t'<<s.menus.size()<<'\t'<<s.titles.size()<<'\t'<<s.fragments.fragments.size()<<'\n';
    if (s.chatContext) { //실제 표시/편집 버퍼를 읽기만 하며 입력 검증/그리기를 호출하지 않는다.
        out<<"raw_chat_globals\t"<<s.chatContext->globals->window.current<<'\t'<<s.chatContext->globals->inputLineOff<<'\n';
        const auto& chat=*s.chatContext->globals;out<<"raw_chat_log\t"<<chat.log.lineCount<<'\t'<<chat.receivedMask<<'\t'<<chat.ignored.size()<<'\n'; // 실제 공유 로그/마스크만 읽으며 수신이나 서식 파싱을 실행하지 않는다.
        for (std::size_t line=0;line<chat.log.hardLines.size();++line) { // 현재 소유한 원문 명시 줄의 조각을 그대로 보고한다.
            auto token=chat.log.hardLines[line];std::size_t visited{};
            while (token && visited++<s.fragments.fragments.size()) { // 손상 순환이 보고를 멈추지 않게 실제 소유 조각 수로만 제한한다.
                const auto found=s.fragments.fragments.find(token);if (found==s.fragments.fragments.end()) break;const auto& fragment=found->second;
                out<<"raw_chat_fragment\t"<<line<<'\t'<<token<<'\t'<<static_cast<int>(fragment.kind)<<'\t';constexpr std::string_view digits="0123456789abcdef"; // 실제 좁은 문자와 NUL을 같은 원시 hex로 직렬화한다.
                for (const auto value:fragment.text) { const auto byte=static_cast<unsigned char>(value);out<<digits[byte>>4]<<digits[byte&15]; } // 저장 문자열의 실제 전체 바이트만 읽는다.
                for (const auto value:fragment.context) out<<'\t'<<value;out<<'\n';token=fragment.next; // 현재 문맥과 실제 다음 링크를 보존한다.
            }
        }
        const auto& completion=s.chatContext->globals->completion.bytes;std::uint32_t completionIndex{},completionLength{},completionCount{}; //실제장기BSS의원시값을읽으며자동완성을실행하지않는다.
        std::memcpy(&completionIndex,completion.data(),4);std::memcpy(&completionLength,completion.data()+4,4);std::memcpy(&completionCount,completion.data()+0x88,4);out<<"raw_chat_completion\t"<<completionIndex<<'\t'<<completionLength<<'\t'<<completionCount<<'\n';
        for (std::uint32_t index=0;index<std::min(completionCount,128U);++index) { //보고는현재저장된후보만읽으며같은단어의순환상태를바꾸지않는다.
            out<<"raw_chat_completion_candidate\t"<<index<<'\t';constexpr char digits[]="0123456789abcdef"; //후보의원본BYTE표시표다.
            for (std::size_t at=0x90+std::size_t(index)*128;at<completion.size() && completion[at];++at) { const auto byte=completion[at];out<<digits[byte>>4]<<digits[byte&15]; } //번역복사로슬롯을넘는C문자열도실제NUL까지읽는다.
            out<<'\n';
        }
        for (const auto& [token,node]:s.chatRoots) { //부분 생성은 있는 자식/버퍼만 관측한다.
            const auto* console=s.textEntries ? s.textEntries->Console(node->console) : nullptr;out<<"raw_chat_window\t"<<token<<'\t'<<node->flags<<'\t'<<node->parent<<'\t'<<node->console<<'\t'<<(console ? console->flags : 0)<<'\t'<<std::uint32_t(node->helperVisible)<<'\n';
            if (console) if (const auto* buffer=s.textEntries->Storage().Find(console->buffer)) { out<<"raw_chat_input\t"<<token<<'\t';for (const auto value:buffer->Text()) { //제어문자를 TSV 구분자와 혼동하지 않도록 실제 BYTE를16진수로 기록한다.
                constexpr char digits[]="0123456789abcdef";const auto byte=static_cast<unsigned char>(value);out<<digits[byte>>4]<<digits[byte&15];
            }out<<'\n'; }
        }
    }
    for (const auto& [token,node]:s.saveFortRoots) { out<<"raw_save_fort_name\t"<<token<<'\t'<<node->id<<'\t'<<node->serial<<'\t'<<node->flags<<'\t'<<node->entry<<'\t'<<node->ok<<'\t'<<node->cancel<<'\t'<<node->fortMode<<'\t'<<node->canCancel<<'\n'; } // 원문 실제 모달/필드만 자동 관측에 제공한다.
    out<<"raw_external_gumps\t"<<s.external.size()<<'\t'<<s.ownedExternal.size()<<'\n'; // 고정 슬롯과 실제 HUD 처리기 수명을 구별하는 읽기 관측이다.
    if (s.nsContext) out<<"raw_nsinfo\t"<<s.nsContext->globals->current<<'\t'<<s.nsRoots.size()<<'\t'<<s.nsPlayers.size()<<'\t'<<s.nsBattles.size()<<'\t'<<s.nsButtons.size()<<'\t'<<s.plainTexts.size()<<'\t'<<s.titles.size()<<'\n'; // 실제 현재 전역/등록 파생만 관측한다.
    out<<"raw_nsinfo_owned\t"<<s.nsOwned.size()<<'\n'; // 기본 생성자 전 미등록 저장소까지 같은 실제 소유 집합에서 관측한다.
    for (const auto& [token,node]:s.nsRoots) { // 실제 파생 필드와 이미 파싱한 현재 버퍼에서만 제목을 관측한다.
        out<<"raw_nsinfo_root\t"<<token<<'\t'<<node->id<<'\t'<<node->serial<<'\t'<<node->parent<<'\t'<<node->flags<<'\t'<<node->background<<'\t'<<node->roster<<'\t'<<node->title<<'\t'<<node->battle<<'\n';
        if (const auto* title=Find(s.titles,node->title);title && title->buffer) { const auto& buffer=*s.buffers->Binding(title->buffer).state;std::string label;
            for (auto head:buffer.hardLines) { // 완료/미완료 줄의 현재 소유 조각만 문자열로 읽는다.
                for (auto part=head;part;part=s.fragments.fragments.at(part).next) { const auto& bytes=s.fragments.fragments.at(part).text;label.append(bytes.begin(),std::find(bytes.begin(),bytes.end(),'\0')); } // 실제 그림/서식은 글자 진단으로 대체하지 않는다.
            }
            label=MenuReportText(label);out<<"raw_nsinfo_caption\t"<<token<<'\t'<<buffer.lineCount<<'\t'<<label<<'\n';
        }
    }
    for (const auto& [token,node]:s.nsPlayers) { // 실제 메타 준비/시작 버튼의 좌표와 현재 CS 플래그를 관측하며 입력이나 상태를 바꾸지 않는다.
        const bool hasParticipant=s.nsContext && s.nsContext->challenge && s.nsContext->challenge->Current() && node->player>0 && node->player<o::kChallengeParticipantCount;
        std::uint32_t participantFlags{}; // CS가 있을 때만 실제 참가자 +64의 DWORD를 읽는다.
        if (hasParticipant) { const auto record=s.nsContext->challenge->Participant(node->player);for (std::size_t byte=0;byte<4;++byte) participantFlags|=std::uint32_t(record[0x64+byte])<<(byte*8); } // 비정렬 네 BYTE만 조립한다.
        const auto* ready=Find(s.nsButtons,node->button);
        const auto emitControl=[&](std::uint32_t control,std::string_view kind) { // 같은 현재 트리의 부착/표시/활성 비트와 절대 경계를 함께 기록한다.
            const auto* button=control ? s.common.node(control):nullptr;if (!button) return;
            bool visible=button->parent!=0;
            for (auto current=control;visible && current;current=s.common.node(current)->parent) { const auto flags=s.common.node(current)->flags;if (!(flags&1U) || (flags&0x10000U)) visible=false; } // 숨긴 조상을 포함해 실제 표시 가능 여부를 판정한다.
            const auto bounds=s.common.collection.Bounds(control);
            out<<"raw_nsinfo_control\t"<<token<<'\t'<<node->player<<'\t'<<hasParticipant<<'\t'<<participantFlags<<'\t'<<kind<<'\t'<<control<<'\t'<<button->serial<<'\t'<<bounds.left<<'\t'<<bounds.top<<'\t'<<bounds.right<<'\t'<<bounds.bottom<<'\t'<<visible<<'\t'<<button->flags<<'\t'<<(ready ? ready->value:0U)<<'\n';
        };
        emitControl(node->button,"ready");emitControl(node->start,"start");
    }
    for (const auto& [token,node]:s.nsBattles) { // 같은 실제 메타 옵션의 송수신과 패널 재부착을 읽기만 한다.
        out<<"raw_nsinfo_battle\t"<<token<<'\t'<<node->battle<<'\t'<<node->changed<<'\t'<<node->mode<<'\t'<<node->parent<<'\t'<<node->flags<<'\t';
        if (node->battle && s.nsContext && s.nsContext->challenge && s.nsContext->challenge->Current()) {
            const auto options=s.nsContext->challenge->Battle(node->battle).subspan(0x59,0x57);constexpr char digits[]="0123456789abcdef"; // 실제 원문 옵션87BYTE만 안정적인16진수로 보고한다.
            for (const auto byte:options) out<<digits[byte>>4]<<digits[byte&15]; // 참가자별 슬롯/제외 목록을 포함한 같은 CS 바이트다.
        }
        out<<'\n';
    }
    if (s.htmlContext) { // 실제 모달/부모 입력을 원본과 대조할 때도 같은 공통 저장소만 읽는다.
        out<<"raw_html_globals\t"<<s.htmlContext->globals->window.instances<<'\t'<<s.htmlContext->globals->window.lastCloseTime<<'\n';
        out<<"raw_modal_globals\t"<<s.common.life.dialogCount<<'\t'<<s.common.life.currentDialog<<'\t'<<s.modalMinimumDepth<<'\t'<<s.modalLowest<<'\n';
        for (const auto token:s.common.create.entries) if (token) { const auto* node=s.common.node(token);out<<"raw_modal_node\t"<<token<<'\t'<<node->flags<<'\t'<<node->depth<<'\t'<<node->child<<'\t'<<node->next<<'\t'<<node->parent<<'\n'; } // 선택 탐색이 실제로 보는 모든 현재 자식/형제/flags/depth를 관측한다.
    }
    for (const auto& [token,node]:s.htmlRoots) { // 같은 부모/본문/소유 조각을 읽으며 미작성 인자는 읽지 않는다.
        out<<"raw_html_root\t"<<token<<'\t'<<node->serial<<'\t'<<node->flags<<'\t'<<node->controlCount<<'\t'<<node->body<<'\t'<<node->requestedWidth<<'\t'<<node->requestedHeight<<'\n';
        for (std::uint32_t index=0;index<std::min(node->controlCount,static_cast<std::uint32_t>(node->controls.size()));++index) { // 실제 부모가 보유한 버튼의 현재 원문 인자/표시 경계만 보고한다.
            const auto& entry=node->controls[index];const auto* button=Find(s.helpButtons,entry.child);if (!button) continue;
            bool visible=node->parent!=0 && button->parent!=0;
            for (auto current=entry.child;visible && current;current=s.common.node(current)->parent) { const auto flags=s.common.node(current)->flags;if (!(flags&1U) || (flags&0x10000U)) visible=false; } // Kill/미부착/숨긴 조상을 실제 트리에서 구별한다.
            const auto bounds=s.common.collection.Bounds(entry.child);std::string label(button->label.begin(),std::find(button->label.begin(),button->label.end(),'\0'));
            label=MenuReportText(label);
            out<<"raw_html_button\t"<<token<<'\t'<<index<<'\t'<<entry.child<<'\t'<<entry.command<<'\t'<<entry.parameter<<'\t'<<button->serial<<'\t'<<bounds.left<<'\t'<<bounds.top<<'\t'<<bounds.right<<'\t'<<bounds.bottom<<'\t'<<visible<<'\t'<<label<<'\n';
        }
        if (const auto* body=Find(s.titles,node->body);body && body->buffer) { const auto& buffer=*s.buffers->Binding(body->buffer).state;std::string text;
            for (const auto head:buffer.hardLines) for (auto part=head;part;part=s.fragments.fragments.at(part).next) { const auto& bytes=s.fragments.fragments.at(part).text;text.append(bytes.begin(),std::find(bytes.begin(),bytes.end(),'\0')); } // 실제 스타일/그림은 바꾸지 않고 진단 문자열만 이어 붙인다.
            text=MenuReportText(text);out<<"raw_html_body\t"<<token<<'\t'<<node->body<<'\t'<<buffer.lineCount<<'\t'<<text<<'\n';
        }
    }
    out<<"raw_gump_help_strings\t"<<s.helpStrings.size()<<'\n'; // 같은 공통 scalar가 반납한 실제 도움말 문자열 수를 읽기만 한다.
    // 로딩 부모와 실제 자식의 현재 토큰/직사각형만 읽어 잔존·재사용·화면 위치를 관측한다.
    if (const auto token=s.LoadingRoot()) {
        const auto& fields=s.LoadingNode(token);const auto rect=s.common.collection.Bounds(token);
        out<<"raw_mission_loading\t"<<token<<'\t'<<s.common.node(token)->serial<<'\t'<<fields.body<<'\t'<<fields.controls[0].child<<'\t'<<rect.left<<'\t'<<rect.top<<'\t'<<rect.right<<'\t'<<rect.bottom<<'\n';
    }
    // 같은 전용 노드/자식/이력과 실제 링크 토큰을 후속 통합 플레이에서 읽는다.
    for (const auto& [token,node]:s.helpWindows) out<<"raw_help\t"<<token<<'\t'<<node->serial<<'\t'<<node->flags<<'\t'<<node->body<<'\t'<<node->information<<'\t'<<node->picture<<'\t'<<node->backButton<<'\t'<<node->learnButton<<'\t'<<s.helpHistory.Topics().size()<<'\n';
    // 출력 원문은 변경하지 않고 진단 행에서만 줄바꿈/탭을 공백으로 표시한다.
    for (const auto& [token,node]:s.helpBodies) { auto body=std::string(node->body.data());body=MenuReportText(body);out<<"raw_help_body\t"<<token<<'\t'<<node->text<<'\t'<<body<<'\n'; }
    // 현재 유효 링크는 NUL 경계 순서로 읽는다. 이전 주제의 뒤쪽 보존 바이트는 새 링크로 보고하지 않는다.
    for (const auto& [body,links]:s.helpLinks) for (std::size_t offset=0;offset<links.cursor;) { const auto text=ResolveHtmlLink(links,links.base+static_cast<std::uint32_t>(offset));out<<"raw_help_link\t"<<body<<'\t'<<links.base+offset<<'\t'<<text<<'\n';offset+=text.size()+1; }
    out<<"raw_menu_input\t"<<s.lastInput[0]<<'\t'<<s.lastInput[1]<<'\t'<<s.lastInput[2]<<'\t'<<s.lastInput[3]<<'\n';
    // 비용 표시도 같은 등록 토큰·원본 현재 필드와 소유 문자열 체인을 보고한다.
    for (const auto& [token,node]:s.costs) out<<"raw_sp_gump\t"<<token<<'\t'<<node->id<<'\t'<<node->parent<<'\t'<<node->flags<<'\t'<<node->x<<'\t'<<node->y<<'\t'<<node->velocity<<'\t'<<node->acceleration<<'\t'<<node->stamp<<'\t'<<node->head<<'\n';
    // 실제 각 메뉴의 현재 배치/선택/확장/링크를 같은 저장소에서 보고한다.
    for (const auto& [token,node]:s.menus) { const auto rect=s.common.collection.Bounds(token);out<<"raw_menu\t"<<token<<'\t'<<node->id<<'\t'<<node->parent<<'\t'<<node->flags<<'\t'<<node->menuFlags<<'\t'<<node->selection<<'\t'<<node->expanding<<'\t'<<rect.left<<'\t'<<rect.top<<'\t'<<rect.right<<'\t'<<rect.bottom<<'\n'; }
    // 객체 정보 메뉴의 실제 Form/내용물과 등록 일련번호도 같은 노드에서 읽는다.
    for (const auto& [token,node]:s.menus) out<<"raw_menu_object\t"<<token<<'\t'<<node->object<<'\t'<<node->form<<'\t'<<node->serial<<'\n';
    // fancy 제목의 현재 원본 줄/조각을 읽으며 표시 기대 문구를 별도로 만들지 않는다.
    for (const auto& [token,node]:s.menus) if (const auto* title=Find(s.titles,node->title)) {
        const auto& buffer=*s.buffers->Binding(title->buffer).state;std::size_t line{};
        // 미완료 끝 줄까지 실제 hardLines의 소유 체인을 읽는다.
        for (auto head:buffer.hardLines) { std::string label;
            // 그림/서식은 출력에 남기고 저장된 문자 조각만 진단에 넣는다.
            for (auto part=head;part;part=s.fragments.fragments.at(part).next) { const auto& bytes=s.fragments.fragments.at(part).text;label.append(bytes.begin(),std::find(bytes.begin(),bytes.end(),'\0')); }
            label=MenuReportText(label);if (head) out<<"raw_menu_heading\t"<<token<<'\t'<<node->title<<'\t'<<line<<'\t'<<label<<'\n';++line;
        }
    }
    // 사용자 검사도 실제 현재 StyleText/명령/배치와 모든 부모의 표시 상태만 읽는다.
    for (const auto& [token,node]:s.menus) {
        bool visible=true;
        // 닫히거나 숨겨진 조상 아래 항목을 활성 입력으로 보고하지 않는다.
        for (auto current=token;current;current=s.common.node(current)->parent) { const auto flags=s.common.node(current)->flags;if (!(flags&1) || (flags&0x10000)) { visible=false;break; } }
        // 원본 항목의 실제 명령/인자와 글자 조각을 각각 기록한다.
        for (std::uint32_t index=0;index<node->itemCount;++index) {
            const auto& item=node->items[index];std::string label;
            if (item.styled) {
                // 그림/서식은 픽셀 출력에 남기고 실제 문자열 조각만 자동 검사 라벨로 읽는다.
                for (auto part=item.styled;part;part=s.fragments.fragments.at(part).next) { const auto& bytes=s.fragments.fragments.at(part).text;label.append(bytes.begin(),std::find(bytes.begin(),bytes.end(),'\0')); }
            } else label.assign(item.label.begin(),std::find(item.label.begin(),item.label.end(),'\0'));
            label=MenuReportText(label);
            out<<"raw_menu_item\t"<<token<<'\t'<<index<<'\t'<<item.flags<<'\t'<<item.command<<'\t'<<item.parameter<<'\t'<<visible<<'\t'<<label<<'\n';
        }
    }
    return out.str();
}
// ---- 4차 MCP 조회(2026-12-29 CP-MCP-1·4 추가). 아래 함수는 화면에 있는 값만 읽는다. ----
namespace {
// 명령 번호와 인자 글자로 언어와 무관한 단추 이름을 만든다. 예: 0x020000be, 0x02000025:NextTip.
std::string AgentKey(std::uint32_t command,const std::string& argument) {
    std::array<char,16> text{};std::snprintf(text.data(),text.size(),"0x%08x",command);
    return argument.empty() ? std::string(text.data()) : std::string(text.data())+":"+argument;
}
// 화면 사각형의 가운데를 누를 좌표로 넣는다.
void AgentPoint(platform::Json& item,const ScreenRect& rect) { item.Set("x",(rect.left+rect.right)/2).Set("y",(rect.top+rect.bottom)/2); }
}
// 메뉴 하나의 항목을 순서대로 넣는다. 제목과 구분선처럼 고를 수 없는 줄은 enabled가 거짓이다.
void RawMenuControls::DescribeMenuItems(std::uint32_t token,platform::Json& output,const std::function<std::string(std::uint32_t,std::uint32_t)>& argument) const {
    auto& s=*impl_;const auto& node=*s.menus.at(token);const auto position=s.common.collection.Position(token);
    // 화면에 그린 항목을 위에서 아래로 읽는다.
    for (std::uint32_t index=0;index<node.itemCount;++index) {
        const auto& item=node.items[index];std::string label;
        // 서식 있는 항목은 글자 조각만 이어 붙인다.
        if (item.styled) for (auto part=item.styled;part;part=s.fragments.fragments.at(part).next) { const auto& bytes=s.fragments.fragments.at(part).text;label.append(bytes.begin(),std::find(bytes.begin(),bytes.end(),'\0')); }
        else label.assign(item.label.begin(),std::find(item.label.begin(),item.label.end(),'\0'));
        label=MenuReportText(label);if (label.empty()) continue;
        ScreenRect rect{};
        if (node.menuFlags&0x40000U) rect={position.x+static_cast<int>(index*node.itemWidth),position.y,position.x+static_cast<int>((index+1)*node.itemWidth),position.y+static_cast<int>(node.height)}; // 가로 메뉴다.
        else { const auto top=position.y+static_cast<int>(s.menu->ItemPosition(token,static_cast<std::int32_t>(index))[1]);rect={position.x,top,position.x+static_cast<int>(node.width),top+static_cast<int>(node.heights[index])}; }
        auto entry=platform::Json::MakeObject();entry.Set("index",static_cast<std::uint32_t>(output.Items().size())).Set("kind","menuItem").Set("label",label)
            .Set("key",item.command ? AgentKey(item.command,argument(item.command,item.parameter)) : std::string{}).Set("enabled",(item.command!=0 || item.childId!=0) && (item.flags&0x200U)==0);if (item.childId) entry.Set("submenu",true); // 하위 메뉴를 여는 줄도 누를 수 있다.
        AgentPoint(entry,rect);output.Push(std::move(entry));
    }
}
platform::Json RawMenuControls::DescribeWindows(const std::function<std::string(std::uint32_t,std::uint32_t)>& argument) const {
    auto& s=*impl_;auto output=platform::Json::MakeArray();std::vector<std::uint32_t> roots;
    const auto shown=[&s](std::uint32_t token) { const auto* node=token ? s.common.node(token) : nullptr;return node && node->parent && (node->flags&1U) && !(node->flags&0x10000U); }; // 붙어 있고 보이며 닫히는 중이 아닌 노드다.
    // 입력을 막는 창을 위에서부터 모은다.
    for (std::uint32_t index=s.common.life.dialogCount;index--;) if (const auto token=s.common.life.dialogs[index];shown(token) && std::find(roots.begin(),roots.end(),token)==roots.end()) roots.push_back(token);
    // 메인 메뉴의 지식 창은 첫 카드가 모달이다. 아래의 메뉴는 가려져 누를 수 없으므로 지식 창 하나만 알린다(2026-12-30 CP1593).
    const bool knowledgeModal=!roots.empty() && KnowledgeOpen() && roots.front()==s.knowledge.front();if (knowledgeModal) roots.clear();
    const auto modal=roots.size();
    // 입력을 막지 않는 HTML 창을 뒤에 더한다.
    for (const auto& [token,node]:s.htmlRoots) if (s.htmlConstructed.contains(token) && shown(token) && std::find(roots.begin(),roots.end(),token)==roots.end()) roots.push_back(token);
    // 창마다 자식을 차례로 읽는다.
    for (std::size_t order=0;order<roots.size();++order) {
        const auto root=roots[order];const bool active=modal ? order==0 : true; // 맨 위의 입력 창만 누를 수 있다.
        auto window=platform::Json::MakeObject();auto buttons=platform::Json::MakeArray(),inputs=platform::Json::MakeArray();std::string text;std::vector<std::tuple<int,int,std::string>> captions;
        const auto* html=Find(s.htmlRoots,root);const auto* help=Find(s.helpWindows,root);std::vector<std::uint32_t> pending{root};std::size_t visited{};
        const auto append=[&s,&text](const auto& hardLines) { // 줄마다 글자 조각을 이어 붙이고 줄바꿈을 넣는다.
            // 줄의 글자 조각을 이어 붙여 읽을 수 있는 문장을 만들고 줄마다 본문에 더한다.
            for (const auto head:hardLines) { std::string line;for (auto part=head;part;part=s.fragments.fragments.at(part).next) { const auto& bytes=s.fragments.fragments.at(part).text;line.append(bytes.begin(),std::find(bytes.begin(),bytes.end(),'\0')); }line=MenuReportText(line);if (!text.empty()) text+='\n';text+=line; }
        };
        // 부모에서 자식으로 내려가며 단추·메뉴·본문·입력 칸을 찾는다.
        while (!pending.empty()) {
            const auto token=pending.back();pending.pop_back();if (++visited>4096) throw std::logic_error("창 조회의 자식 연결 순환");
            const auto* node=s.common.node(token);if (!node || (token!=root && !shown(token))) continue;
            if (const auto* button=Find(s.helpButtons,token);button && token!=root) {
                std::uint32_t command=button->command,parameter{};
                if (html) for (std::uint32_t row=0;row<html->controlCount && row<html->controls.size();++row) if (html->controls[row].child==token) { command=html->controls[row].command;parameter=html->controls[row].parameter; } // 부모가 가진 실제 명령이다.
                std::string key=html ? AgentKey(command,argument(command,parameter)) : help ? (token==help->backButton ? "back" : token==help->learnButton ? (help->learnType ? "sacrifice" : "ok") : token==help->cancelButton ? "cancel" : "") : std::string{};
                if (const auto* save=Find(s.saveFortRoots,root)) key=token==save->ok ? "ok" : token==save->cancel ? "cancel" : key;
                auto entry=platform::Json::MakeObject();entry.Set("index",static_cast<std::uint32_t>(buttons.Items().size())).Set("kind","button")
                    .Set("label",MenuReportText(std::string_view(button->label.data(),std::find(button->label.begin(),button->label.end(),'\0')-button->label.begin()))).Set("key",key).Set("enabled",active);
                AgentPoint(entry,s.common.collection.Bounds(token));buttons.Push(std::move(entry));continue;
            }
            if (const auto list=s.mapLists.find(root);list!=s.mapLists.end() && (token==list->second.previous || token==list->second.next)) { // 화면에 글자가 없는 화살표 버튼이다.
                const bool next=token==list->second.next;auto entry=platform::Json::MakeObject();entry.Set("index",static_cast<std::uint32_t>(buttons.Items().size())).Set("kind","button").Set("label",next ? "Next Page" : "Previous Page").Set("key",next ? "nextPage" : "previousPage").Set("enabled",active && (s.arrows.at(token)->buttonFlags&1U)==0);
                AgentPoint(entry,s.common.collection.Bounds(token));buttons.Push(std::move(entry));continue;
            }
            if (s.menus.contains(token)) DescribeMenuItems(token,buttons,argument);
            if (const auto* body=Find(s.titles,token);body && body->buffer && !s.menus.contains(node->parent)) append(s.buffers->Binding(body->buffer).state->hardLines);
            if (const auto* caption=Find(s.plainTexts,token);caption && caption->head && !s.menus.contains(node->parent)) { // 이름 입력 창과 접속 창의 한 줄 글자다. 2026-12-29 CP1592에서 추가했다.
                const auto at=s.common.collection.Position(token);std::string line;for (auto part=caption->head;part;part=s.fragments.fragments.at(part).next) { const auto& bytes=s.fragments.fragments.at(part).text;line.append(bytes.begin(),std::find(bytes.begin(),bytes.end(),'\0')); } // 글자 조각을 잇는다.
                captions.emplace_back(at.y,at.x,MenuReportText(line));
            }
            if (s.textEntries && s.textEntries->Node(token)) { auto entry=platform::Json::MakeObject();if (const auto list=s.mapLists.find(root);list!=s.mapLists.end()) entry.Set("value",MenuReportText(list->second.query));AgentPoint(entry,s.common.collection.Bounds(token));inputs.Push(std::move(entry)); }
            // 현재 노드의 자식 토큰을 모아 다음에 방문할 대기 목록에 형제 순서대로 넣는다.
            std::vector<std::uint32_t> children;for (auto child=node->child;child;child=s.common.node(child)->next) children.push_back(child);
            pending.insert(pending.end(),children.rbegin(),children.rend()); // 원래 형제 순서로 읽는다.
        }
        std::sort(captions.begin(),captions.end());std::string head;for (const auto& caption:captions) { if (!head.empty()) head+='\n';head+=std::get<2>(caption); }if (!head.empty()) text=text.empty() ? head : head+'\n'+text; // 만든 순서가 거꾸로라서 화면 위에서 아래로 놓는다.
        if (!active) { auto closed=platform::Json::MakeArray();for (auto entry:buttons.Items()) closed.Push(entry.Set("enabled",false));buttons=std::move(closed); } // 위 창에 가려 누를 수 없다.
        // 그림 자리를 채우던 빈 줄이 이어지면 한 줄만 남기고 줄 끝 빈칸을 뺀다.
        std::string body;std::size_t blank{};for (std::size_t begin=0;begin<=text.size();) { const auto end=std::min(text.find('\n',begin),text.size());auto line=text.substr(begin,end-begin);line.erase(line.find_last_not_of(" \t\r")+1);if (line.empty()) ++blank;else { if (!body.empty()) body+=blank ? "\n\n" : "\n";body+=line;blank=0; }begin=end+1; }
        text=std::move(body);const auto* node=s.common.node(root);const auto split=text.find('\n');
        window.Set("id",static_cast<std::uint32_t>(node->serial)).Set("kind",html ? (s.LoadingRoot()==root ? "loading" : "message") : help ? "help" : s.mapLists.contains(root) ? "mapList" : s.saveFortRoots.contains(root) ? "saveName" : "window").Set("modal",order<modal)
            .Set("title",text.substr(0,split)).Set("text",text).Set("buttons",std::move(buttons)).Set("inputs",std::move(inputs));
        if (const auto list=s.mapLists.find(root);list!=s.mapLists.end()) window.Set("page",list->second.view.page+1).Set("pages",list->second.view.pages).Set("found",static_cast<std::uint32_t>(list->second.view.found)); // 맵 목록의 현재 페이지, 전체 페이지, 검색에 맞는 맵 수다.
        output.Push(std::move(window));
    }
    // 지식 화면은 카드 여러 장이라 창이 아니지만 게임을 가리므로 닫는 단추 하나만 가진 창으로 알린다. 카드 내용은 menus에 있다.
    if (!modal && KnowledgeOpen()) {
        ScreenPoint outside{static_cast<int>(s.common.create.screenWidth)-120,static_cast<int>(s.common.create.screenHeight)-120}; // 카드 밖을 누르면 닫힌다. 화면 끝은 틀이라 안쪽을 쓴다. Esc는 위쪽 메뉴를 함께 열어 정지가 남으므로 쓰지 않는다.
        for (int y=outside.y;y>48;y-=16) { bool covered{};for (const auto token:s.knowledge) if (Find(s.menus,token)) { const auto r=s.common.collection.Bounds(token);covered|=outside.x>=r.left && outside.x<r.right && y>=r.top && y<r.bottom; }if (!covered) { outside.y=y;break; } } // 오른쪽 끝에서 카드와 겹치지 않는 첫 높이다.
        auto buttons=platform::Json::MakeArray();buttons.Push(platform::Json::MakeObject().Set("index",0).Set("kind","outside").Set("label","").Set("key","close").Set("enabled",true).Set("x",outside.x).Set("y",outside.y));
        output.Push(platform::Json::MakeObject().Set("id",static_cast<std::uint32_t>(s.common.node(s.knowledge.front())->serial)).Set("kind","knowledge").Set("modal",false).Set("title","").Set("text","").Set("buttons",std::move(buttons)).Set("inputs",platform::Json::MakeArray()));
    }
    return output;
}
// 화면에 보이는 메뉴와 그 항목을 JSON 배열로 만들어 돌려준다.
platform::Json RawMenuControls::DescribeMenus(const std::function<std::string(std::uint32_t,std::uint32_t)>& argument) const {
    auto& s=*impl_;auto output=platform::Json::MakeArray();
    // 보이는 메뉴만 토큰 순서로 넣는다. 토큰은 만든 순서라서 하위 메뉴가 뒤에 온다.
    for (const auto& [token,node]:s.menus) {
        bool visible=node->parent!=0; // 닫혔거나 숨긴 조상이 있으면 거짓이다.
        // 메뉴와 조상 노드를 거슬러 올라가며 숨김이나 닫힘이 있으면 제외한다.
        for (auto current=token;visible && current;current=s.common.node(current)->parent) { const auto flags=s.common.node(current)->flags;if (!(flags&1U) || (flags&0x10000U)) visible=false; }
        if (!visible) continue;
        auto items=platform::Json::MakeArray();DescribeMenuItems(token,items,argument);
        output.Push(platform::Json::MakeObject().Set("object",node->object).Set("items",std::move(items)));
    }
    return output;
}
}
