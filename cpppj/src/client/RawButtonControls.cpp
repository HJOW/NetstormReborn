#include "client/RawStormPowerRefresh.h" //현재 예산 serial과 가상 재부착의 원문 부모다.
#include "client/MoveDialog.h" //현재 모달 포인터를 보존하는 원문 위치 명령이다.
// 가상 함수의 호스트 분배만 구성하며 개별 원본 몸체는 기존 Gump/Button 모듈을 호출한다.
#include "client/RawButtonControls.h"
#include "client/RawMenuControls.h"
#include "client/MainMenuActivity.h" //같은 실제 메인 부모의 idle/모달/활동 기한이다.
#include "client/RawProductionControls.h"
#include "client/RawMinimapControls.h"
#include "client/WarningMessages.h"
#include "client/StoneButtonGump.h"
#include "client/GumpFormBinding.h"
#include "client/RawNsInfoContext.h"
#include "client/RawUberRootControls.h"
#include "client/GumpTextDraw.h" //공통 돌 버튼의 실제 글리프를 메뉴와 같은 현재 픽셀 표면에 출력한다.
#include "client/GumpRedraw.h"
#include <algorithm>
#include <bit>
#include <map>
#include <set> //공통 Draw를 명시 선택한 메인 버튼 가족만 별도로 추적한다.
#include <sstream>
#include <stdexcept>
#include <utility>
#include <vector>

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 RawButtonControls 형식이 있다.
namespace netstorm::client {
// 이 파일 안에서만 쓰는 도우미다: MainMenuNode.
namespace {
// 두 PE의 초기 DWORD 사건 값/타입 BYTE다. 메뉴 명령 번호와 Gump serial은 구별한다.
constexpr std::uint32_t kValueEvent=0x02000070,kClickEvent=0x0200002c,kRightEvent=0x02000012,kRepeatEvent=0x0200002f;
constexpr std::int8_t kButtonType=56,kStoneType=49,kBackgroundType=35;
// Gump 기본/배경 할당 크기와 즉시 버튼 플래그다. 모든 실제 파생 노드는 별도로 소유한다.
constexpr std::size_t kBackgroundSize=0xb8;
constexpr std::uint32_t kInstant=4;
// 보호10.78의005427e4 초기 DWORD다. Overlay는 현재 사건 대신 이 별도 전역을 가상+28에 전달한다.
constexpr std::uint32_t kOverlayEvent=0x0200003b;
// 원본 생산 목록 갱신 문자열 ID의 초기 DWORD다(PATCH00542708/CD00512890).
constexpr std::uint32_t kRefreshProductionEvent=0x02000003;
struct MainMenuNode: GumpCreateNode { //원문120BYTE 부모의 버튼9칸과110 이후 활동 필드를 같은 실제 수명에 둔다.
    std::array<std::uint32_t,9> buttons{}; //a0..c0의 원문 슬롯이며 Intro 부재의5번은0이다.
    std::array<int,9> ids{}; //호스트 DialogAction 번호만 연결하며 Native serial과 구별한다.
    MainMenuActivity activity; //현재 부모가 소유하는 실제 벽시각 기한/포인터다.
};
}
// 기본·돌 버튼·배경은 같은 기본 노드 주소로 조회되며 저장소 이동은 하지 않는다.
struct RawButtonControls::Impl {
    std::int8_t stateRetainedType{11}; //보호PE00540426의 초기0b이며 원문004666d0만 읽는 같은 Client 수명 BYTE다.
    ProductionMaintenanceGlobals productionGlobals; // 전역 TYPE 시계/추첨 순번이며 패널 필드는 실제 생산 노드가 소유한다.
    // create: 등록 표 +0이 실제 루트다. 외부에서 표를 바꿀 때 collection.root도 같은 토큰으로 맞춰야 한다 (GumpCreateState).
    GumpCreateState create;/* life: 원본의 고정 크기 idle/overlay/삭제/dialog 표와 현재 삭제 전역이다 (GumpLifetimeState). */ GumpLifetimeState life;/* treeState: 원본 지도 화면 영역과 패치판의 밀어내기 링크 진단 전역이다 (GumpTreeState). */ GumpTreeState treeState;/* eventState: 원본 전체 트리 커서 선택의 현재 좌표/필터/최소 signed 깊이/선택 토큰 전역이다 (GumpEventState). */ GumpEventState eventState;/* inputState: overlay 처리기는 호출자의 사건 대신 원본의 별도 사건 코드 전역을 사용한다 (GumpInputState). */ GumpInputState inputState;
    std::optional<std::string>* diagnosticDetail{}; //Client의005e4798 상세를 빌리며 UI보다 오래 살아야 한다.
    // buttonState: 실행 중 문자열 ID 전역 네 개와 기본 버튼 색 BYTE다. 사건 ID는 호출자가 실제 초기화 값을 공급한다 (ButtonGumpState).
    ButtonGumpState buttonState{kValueEvent,kClickEvent,kRightEvent,kRepeatEvent,kButtonType};
    // stoneState: 생성 시 읽는 색 BYTE·기본 글자 문맥·팔레트와 현재 배경 타입/프레임 전역이다 (StoneButtonGumpState).
    StoneButtonGumpState stoneState;/* backgroundColor: 배경 색. */ std::int8_t backgroundColor{kBackgroundType};/* assets: 타입·셰이프·팔레트 자산 또는 해당 자산의 처리 경계. */ RawButtonAssets assets;/* hooks: 외부 저장소 조회와 가상 동작을 연결하는 콜백 묶음 (RawButtonHooks). */ RawButtonHooks hooks;
    // bases: 기본노드.
    std::map<std::uint32_t,std::unique_ptr<GumpCreateNode>> bases;
    std::map<std::uint32_t,std::unique_ptr<MainMenuNode>> mainMenus; //Kill된 이전 부모도 실제 scalar 반납까지 주소를 보존한다.
    std::uint32_t mainMenu{};RawMainMenuHooks mainHooks;ScreenPoint pointerPosition{}; //최신 부모와 현재 포인터를 일반 명령 인자/화면 phase에서 분리한다.
    // stones: 돌버튼.
    std::map<std::uint32_t,std::unique_ptr<StoneButtonGumpNode>> stones;
    std::set<std::uint32_t> commonButtonNodes; //선택적 familyDepth로 설치한 메인 버튼/배경만 공통 Draw에 제출한다. 독립 메뉴의 기존 출력 범위는 보존한다.
    // backgrounds: 배경.
    std::map<std::uint32_t,std::unique_ptr<GumpBackgroundNode>> backgrounds;
    // controls: 입력 대상인 UI 컨트롤의 목록.
    std::map<int,std::uint32_t> controls;/* nextToken: 새 등록 대상에 부여할 다음 토큰. */ /* root: 현재 UI 트리의 루트 토큰. */ std::uint32_t nextToken{},root{};/* currentPoll: 사건 하나: 코드와 화면 좌표(창 테두리를 뺀 커서 위치) (InputEvent). */ InputEvent currentPoll{InputCode::kRelease,0,0};
    // activated: 활성화.
    std::optional<int> activated;/* changed: 상태 변경으로 후속 갱신이 필요한지. */ bool changed{};
    std::uint64_t directRectangleCalls{}; //파생 장식/메뉴 행이 원문에서 직접 계산한 실제 사각형 요청 수다.
    std::uint64_t redrawCalls{},rectangleCalls{},structuralCalls{}; //실제 기본 요청/마지막 사각형/영역 없는 변경의 관측이며 게임 판정에는 쓰지 않는다.
    // backgroundAsset: 실제 타입 저장소의 주소 토큰과 +dc SHP 포인터다. frame 조회 중에도 주소가 안정되어야 한다 (GumpBackgroundType).
    GumpBackgroundType backgroundAsset;/* backgroundFrame: 실제 SHP 프레임 헤더 +18/+1a의 signed WORD를 부호 확장하기 전 값이다 (GumpBackgroundFrame). */ GumpBackgroundFrame backgroundFrame;
    // factory: 타입에 맞는 객체를 생성하는 처리기.
    std::unique_ptr<GumpCreate> factory;/* collection: 화면 밖 자식 통과, 최상위 삭제 필터, 원본의 루트별 제한 개수를 보존하는 UI 수집기다 (std::unique_ptr<GumpCollection>). */ std::unique_ptr<GumpCollection> collection;/* tree: 00466750/CD 00493070의 머리 삽입과 원본의 후속 정렬/현재 자식 재배치를 담당한다 (std::unique_ptr<GumpTree>). */ std::unique_ptr<GumpTree> tree;
    // lifetime: 등록된 객체의 삭제·해제를 처리하는 수명 관리자.
    std::unique_ptr<GumpLifetime> lifetime;/* events: 발생한 이벤트 또는 이벤트 처리기. */ std::unique_ptr<GumpEvents> events;/* input: 처리할 입력 또는 입력 분배기. */ std::unique_ptr<GumpInput> input;
    // frame: 사용할 그림 프레임 또는 프레임 처리 자료.
    std::unique_ptr<GumpFrame> frame;/* buttons: 돌 버튼 생성/텍스트/부착은 StoneButtonGump에 맡기는 상태 처리기다. GumpEvents/입력/프레임 훅에 연결한다 (std::unique_ptr<ButtonGump>). */ std::unique_ptr<ButtonGump> buttons;/* backgroundCreate: 기본 생성/등록은 GumpCreate, 부착/파괴는 같은 저장소의 GumpTree/GumpLifetime이 맡는다 (std::unique_ptr<GumpBackgroundCreate>). */ std::unique_ptr<GumpBackgroundCreate> backgroundCreate;
    // stone: 같은 ButtonGump/GumpCreate/GumpTree/GumpLifetime을 사용한다. 자동 Client 연결은 별도 계층이 맡는다 (std::unique_ptr<StoneButtonGump>).
    std::unique_ptr<StoneButtonGump> stone;
    std::vector<std::unique_ptr<RawProductionControls>> productions; // 새/이전 생산 처리기가 같은 등록표에서 실제 자식 소멸까지 함께 산다.
    o::MetadisplayDirtyState minimapState; // 원본전역bitmap/큐/프레임은개별Gump와월드교체보다오래살아있다.
    RawMinimapGlobals minimapGlobals;std::vector<std::unique_ptr<RawMinimapControls>> minimaps; // 현재표시/serial과개별미니맵의동시수명을분리한다.
    std::unique_ptr<RawMenuControls> menus; // 실제 메뉴도 같은 루트/serial/등록표/입력/수명을 공유한다.
    std::unique_ptr<RawUberRootControls> uber; // 같은 공통 등록표의 실제 전체 부모/세 구분선이며 메뉴보다 먼저 반납한다.
    std::unique_ptr<WarningMessages> warnings; // 메뉴보다 먼저 해제하며 같은 현재 루트의 안내 노드만 소유한다.
    // 새/이전 세대 중 해당 실제 토큰을 보유한 처리기만 같은 가상 분배에 공급한다.
    RawProductionControls* ProductionOwner(std::uint32_t token) const { for (const auto& value:productions) if (value->Node(token)) return value.get();return nullptr; }
    // 미부착/삭제대기 노드도 실제 scalar 해제 전까지 같은 주소를 유지한다.
    RawMinimapControls* MinimapOwner(std::uint32_t token) const { for (const auto& value:minimaps) if (value->Node(token)) return value.get();return nullptr; }
    // 원문00557d7c의생성serial을검색하며죽은최신생산대신이전생산으로되돌아가지않는다.
    RawProductionControls* CurrentProduction() const {
        for (const auto& value:productions) { const auto* node=value->Node(value->RootToken());if (node && node->serial==productionGlobals.rootSerial && !(node->flags&0x10000U)) return value.get(); }return nullptr; // 각 현재 루트의 실제serial/죽음만 검사한다.
    }
    // 미니맵은serial 재검색이아닌원문현재포인터를해석하며이전표시로fallback하지않는다.
    RawMinimapControls* CurrentMinimap() const { return MinimapOwner(minimapGlobals.current); }
    // 공통scalar가모든노드를반납한뒤에만호스트처리기/자기출력을반납한다.
    void RetireHudOwners() {
        std::erase_if(productions,[](const auto& value) { return !value->HasNodes(); });
        std::erase_if(minimaps,[](const auto& value) { return !value->RootToken(); });
    }
    // 부분생성의미부착자식도각자실제Close를실행한뒤전체소유자를반납한다.
    void CloseProduction() { for (const auto& value:productions) value->Close();productions.clear(); }
    // 현재월드의관측대여는각소유자소멸이자기연결과일치할때만해제한다.
    void CloseMinimaps() { for (const auto& value:minimaps) value->Close();minimaps.clear(); }
    // 영역 없는 기존 구조 변경은 명시 장치에 전달한다. 개별 영역 요청은 BaseRedraw에서 따로 처리한다.
    void Changed() { changed=true;++structuralCalls;if (hooks.invalidateAll) hooks.invalidateAll(); }
    // 원문 파생에서 완성한 사각형/flags를 바꾸지 않으며 기본 요청/전체 구조 변경 누계와 분리한다.
    void DirectRedraw(ScreenRect rect,std::uint32_t flags) { changed=true;++directRectangleCalls;if (hooks.invalidate) hooks.invalidate(rect,flags); }
    // 같은 저장소/현재 지도에서624의 실제 기본 몸체를 호출한다. 가시성에 따라 사각형 요청이 없을 수도 있다.
    void BaseRedraw(std::uint32_t token,bool erase) {
        changed=true;++redrawCalls;if (!hooks.invalidate) return;
        GumpRedraw redraw(*collection,{[this](auto value) { return Node(value); },[this] { return treeState.mapView; },[this](auto rect,auto flags) { ++rectangleCalls;hooks.invalidate(rect,flags); }});
        redraw.Whole(token,erase ? 1U : 0U);
    }
    // 원래 메뉴/장식의 파생 재그리기는 같은 메뉴 분배기에 맡기고 나머지는 기본 몸체를 호출한다.
    void Redraw(std::uint32_t token,bool erase) { if (menus && menus->Node(token)) menus->Redraw(token,erase);else BaseRedraw(token,erase); }
    // 모든 분배 훅은 실제 호출 때 현재 노드와 처리기를 조회하여 순환 의존을 연결한다.
    Impl(o::OriginalEdition edition,RawButtonHooks supplied,std::uint32_t* sharedFullRefresh):hooks(std::move(supplied)) {
        minimapState.sharedFullRefresh=sharedFullRefresh; // 첫 dirty/미니맵 생성 전 같은005949d4에 연결하며 현재 DWORD를 초기화하지 않는다.
        create.collection.edition=edition;stoneState.color=kStoneType;stoneState.defaultContext={0,0,0,0,0,0,1,1};
        inputState.overlayEvent=kOverlayEvent; // 새 Client 포인터 연결의 원본 별도 사건 전역이며 caller의 raw code와 구별한다.
        factory=std::make_unique<GumpCreate>(create,GumpCreateHooks{
            [this](auto token) { return Node(token); },[this](auto bytes) { return Allocate(bytes); }});
        collection=std::make_unique<GumpCollection>(create.collection,factory->CollectionHooks(hooks.project)); // 월드 부착 Gump도 현재 객체/카메라를 공통 수집기에서 재조회한다.
        GumpTreeHooks treeHooks;treeHooks.node=[this](auto token) { return Node(token); };
        treeHooks.redraw=[this](auto token,auto erase) { Redraw(token,erase); };treeHooks.push=[this](auto token) { tree->Push(token); };
        treeHooks.attach=[this](auto token,float x,float y,auto parent,auto mode) { Attach(token,x,y,parent,mode); };
        treeHooks.kill=[this](auto token) { lifetime->Kill(token); };
        treeHooks.project=hooks.project; // 최초 화면 제한 계산도 위치 수집과 같은 투영 장치를 사용한다.
        treeHooks.diagnostic=[this](std::string_view text) { if (!diagnosticDetail) throw std::logic_error("Gump 부착 Client 상세 owner 미연결");*diagnosticDetail=std::string(text); }; //436d20은 오류를 저장하고 부착을 계속하며 별도 창을 만들지 않는다.
        tree=std::make_unique<GumpTree>(create,treeState,std::move(treeHooks));
        GumpLifetimeHooks lifeHooks;lifeHooks.node=[this](auto token) { return Node(token); };
        lifeHooks.assertion=[](auto condition,auto source,auto line) { throw std::logic_error("원문 Gump 수명 진단 "+std::string(source)+":"+std::to_string(line)+": "+std::string(condition)); }; //실제 진단 UI가 없는 호스트는 선택된 원문 조건만 명시 실패한다.
        lifeHooks.push=[this](auto token) { tree->Push(token); };
        lifeHooks.deleteForm=[this](std::uint32_t form,std::uint32_t flags) { if (!hooks.deleteForm) throw std::logic_error("현재UI Form삭제소비자미연결");hooks.deleteForm(form,flags); };
        lifeHooks.deletingDestructor=[this](auto token,auto flags) {
            if (warnings && warnings->Node(token)) warnings->DeleteScalar(token,flags);else if (uber && uber->Node(token)) uber->DeleteScalar(token,flags);else if (auto* minimap=MinimapOwner(token)) minimap->DeleteScalar(token,flags);else if (auto* production=ProductionOwner(token)) production->DeleteScalar(token,flags);else if (menus && menus->Node(token)) menus->DeleteScalar(token,flags);else if (stones.contains(token)) stone->DeleteScalar(token,flags);else lifetime->DeleteScalar(token,flags);
        };
        lifeHooks.release=[this](auto token) { if (warnings) warnings->Release(token);if (auto* minimap=MinimapOwner(token)) minimap->Release(token);if (auto* production=ProductionOwner(token)) production->Release(token);if (menus) menus->Release(token);if (uber) uber->Release(token);if (mainMenu==token) mainMenu=0;mainMenus.erase(token);commonButtonNodes.erase(token);bases.erase(token);stones.erase(token);backgrounds.erase(token);std::erase_if(controls,[token](const auto& control) { return control.second==token; }); }; //실제 scalar가 반납한 호스트 버튼 별칭만 제거하며 다른 노드/대기 명령은 유지한다.
        lifetime=std::make_unique<GumpLifetime>(create,life,std::move(lifeHooks));
        GumpEventHooks eventHooks;eventHooks.node=[this](auto token) { return Node(token); };
        eventHooks.handle=[this](auto token,auto event,auto first,auto second) { return Handle(token,event,first,second); };
        events=std::make_unique<GumpEvents>(create,life,eventState,*collection,std::move(eventHooks));
        GumpInputHooks inputHooks;inputHooks.node=[this](auto token) { return Node(token); };
        inputHooks.handle=[this](auto token,auto event,auto first,auto second) { return Handle(token,event,first,second); };
        input=std::make_unique<GumpInput>(create,life,inputState,*collection,*events,std::move(inputHooks));
        GumpFrameHooks frameHooks;frameHooks.node=[this](auto token) { return Node(token); };
        frameHooks.redraw=[this](auto token,bool erase) { Redraw(token,erase); };
        frameHooks.idle=[this](auto token) { if (mainMenus.contains(token)) IdleMain(token);else if (warnings && warnings->Node(token)) warnings->Idle(token);else if (stones.contains(token) || (menus && menus->BaseButton(token))) buttons->Idle(token);else if (auto* minimap=MinimapOwner(token)) minimap->Idle(token);else if (auto* production=ProductionOwner(token)) production->Idle(token);else if (menus && menus->Node(token)) menus->Idle(token); };
        frameHooks.broadcast=[this](auto token,auto event,auto first,auto second) {
            if (stones.contains(token) || (menus && menus->BaseButton(token))) buttons->Broadcast(token,event,first,second);
            else if (uber && uber->Node(token)) uber->Broadcast(token,event,first,second);
            else if (auto* production=ProductionOwner(token)) production->Broadcast(token,event,first,second);
            else if (menus && menus->Node(token)) menus->Broadcast(token,event,first,second);
        };
        frame=std::make_unique<GumpFrame>(create,life,std::move(frameHooks));
        ButtonGumpHooks buttonHooks;
        buttonHooks.node=[this](auto token)->ButtonGumpNode* { const auto found=stones.find(token);return found==stones.end() ? (menus ? menus->BaseButton(token) : nullptr) : found->second.get(); };
        buttonHooks.baseNode=[this](auto token) { return Node(token); };
        buttonHooks.backgroundFlags=[this](auto token)->std::uint32_t* { const auto found=backgrounds.find(token);auto* background=found==backgrounds.end() ? (menus ? menus->Background(token) : nullptr) : found->second.get();return background ? &background->backgroundFlags : nullptr; };
        buttonHooks.now=[this] { return hooks.now ? hooks.now() : 0.0; };
        buttonHooks.poll=[this](auto code) { return hooks.poll ? hooks.poll(code) : currentPoll; };
        buttonHooks.redraw=[this](auto token,bool erase) { Redraw(token,erase); };
        buttonHooks.sound=[this] { if (hooks.sound) hooks.sound(); };
        buttonHooks.baseEvent=[this](auto token,auto event,auto first,auto second) { return menus ? menus->Handle(token,event,first,second) : 0U; }; // 같은 기본 GumpHelp로 위임하며 Button Handle을 다시 호출하지 않는다.
        buttons=std::make_unique<ButtonGump>(create,buttonState,*factory,*collection,*events,*input,*lifetime,std::move(buttonHooks));
        GumpBackgroundCreateHooks backgroundHooks;
        backgroundHooks.node=[this](auto token) { const auto found=backgrounds.find(token);return found==backgrounds.end() ? nullptr : found->second.get(); };
        backgroundHooks.type=[this](auto type)->const GumpBackgroundType* { return type==assets.type ? &backgroundAsset : nullptr; };
        backgroundHooks.frame=[this](auto,auto,auto number)->const GumpBackgroundFrame* { return number==assets.frame ? &backgroundFrame : nullptr; };
        backgroundCreate=std::make_unique<GumpBackgroundCreate>(create,*factory,backgroundColor,std::move(backgroundHooks));
        StoneButtonGumpHooks stoneHooks;
        stoneHooks.measure=[this](auto,auto bytes,const auto& context,auto& width,auto& height,auto limit) { if (!menus) throw std::logic_error("공통 돌 버튼의 실제 글꼴 계층 미설치");menus->MeasureText(bytes,context,width,height,limit); }; // Help/화살표 Fit도 같은 원본 측정기다.
        stoneHooks.node=[this](auto token) { const auto found=stones.find(token);return found==stones.end() ? (menus ? menus->Button(token) : nullptr) : found->second.get(); };
        stoneHooks.allocate=[this](auto bytes) { return Allocate(bytes); };stoneHooks.push=[this](auto token) { tree->Push(token); };
        stoneHooks.attach=[this](auto token,float x,float y,auto parent,auto mode) { Attach(token,x,y,parent,mode); };
        stone=std::make_unique<StoneButtonGump>(create,stoneState,*factory,*buttons,*backgroundCreate,*tree,*lifetime,std::move(stoneHooks));
        root=factory->InitializeRoot();
    }
    // 가상 호출 동안 노드 주소는 유지되며 실제 scalar 소멸자에서만 erase한다.
    GumpCreateNode* Node(std::uint32_t token) const {
        if (const auto it=mainMenus.find(token);it!=mainMenus.end()) return it->second.get();
        if (warnings) if (auto* node=warnings->Node(token)) return node;
        if (uber) if (auto* node=uber->Node(token)) return node;
        if (const auto it=stones.find(token);it!=stones.end()) return it->second.get();
        if (const auto it=backgrounds.find(token);it!=backgrounds.end()) return it->second.get();
        if (auto* minimap=MinimapOwner(token)) return minimap->Node(token);
        if (auto* production=ProductionOwner(token)) return production->Node(token);
        if (menus) if (auto* node=menus->Node(token)) return node;
        const auto it=bases.find(token);return it==bases.end() ? nullptr : it->second.get();
    }
    //실제 부모 생존만 조회하며 Kill 예약 뒤 다음 Cleanup까지 남은 주소를 현재 메뉴로 돌려주지 않는다.
    std::uint32_t LiveMain() const { return mainMenu && Node(mainMenu) && !(Node(mainMenu)->flags&0x10000U) ? mainMenu : 0U; }
    //004641d0은 루트 직계 형제의4000만 읽는다. 손자/visible/메뉴 종류의 필터를 추가하지 않는다.
    bool RootPopup() const { for (auto child=Node(create.entries[0])->child;child;child=Node(child)->next) if (Node(child)->flags&0x4000U) return true;return false; }
    //004cee80의 가상 Idle은 같은 실제 현재 모달/포인터와 Client 전역을 빌린다.
    void IdleMain(std::uint32_t token) {
        auto& node=*mainMenus.at(token);const auto enabled=mainHooks.enabled ? mainHooks.enabled() : 0U;const auto html=mainHooks.htmlInstances ? mainHooks.htmlInstances() : 0;
        MainMenuActivityHooks activity;activity.popup=[this] { return RootPopup(); };activity.now=[this] { return hooks.now ? hooks.now() : 0.0; };activity.queue=mainHooks.queue;activity.kill=[this,token] { lifetime->Kill(token);Changed(); };
        IdleMainMenuActivity(node.activity,enabled,html,pointerPosition,life.currentDialog,token,activity);
    }
    // 원본 new 요청 크기에 맞는 파생 저장소를 준비한다. 호스트 토큰은 재사용하지 않는다.
    std::uint32_t Allocate(std::size_t bytes) {
        const auto token=++nextToken;
        if (bytes==kBackgroundSize) backgrounds.emplace(token,std::make_unique<GumpBackgroundNode>());
        else bases.emplace(token,std::make_unique<GumpCreateNode>());
        return token;
    }
    // 돌 버튼 가상 부착의 실제 배경 Push/Attach를 먼저 실행한다.
    void Attach(std::uint32_t token,float x,float y,std::uint32_t parent,std::uint32_t mode) {
        if (uber && uber->Node(token)) uber->Attach(token,x,y,parent,mode);else if (auto* minimap=MinimapOwner(token)) minimap->Attach(token,x,y,parent,mode);else if (auto* production=ProductionOwner(token)) production->Attach(token,x,y,parent,mode);else if (menus && menus->Node(token)) menus->Attach(token,x,y,parent,mode);else if (stones.contains(token)) stone->Attach(token,x,y,parent,mode);else tree->Attach(token,x,y,parent,mode);
    }
    // 루트 부모 click의 serial을 화면 명령 번호로 변환한다. right/repeat는 미지원 상위 명령으로 보존한다.
    std::uint32_t Handle(std::uint32_t token,std::uint32_t event,std::uint32_t first,std::uint32_t second) {
        if (const auto found=mainMenus.find(token);found!=mainMenus.end()) {
            auto& node=*found->second;if (HandleMainMenuActivity(node.activity,event,[this] { return hooks.now ? hooks.now() : 0.0; })) return menus ? menus->Handle(token,event,first,second) : 0U;
            if ((event&0x03ffffffU)==buttonState.clickEvent) {
                if (mainHooks.clearStart) mainHooks.clearStart();
                for (std::size_t slot=0;slot<node.buttons.size();++slot) { //고정9칸의 실제 버튼 serial을 순서대로 비교한다.
                    const auto button=node.buttons[slot];if (button && Node(button)->serial==first) { activated=node.ids[slot];if (slot!=3 && slot!=7) { lifetime->Kill(token);Changed(); }return 1; } //Help/Options는 실제 부모를 유지하고 일반 선택은 같은 callback 안에서 부모/자식을 Kill한다.
                }
            }
            return menus ? menus->Handle(token,event,first,second) : 0U;
        }
        if (stones.contains(token) || (menus && menus->BaseButton(token))) return buttons->Handle(token,event,first,second);
        if (auto* minimap=MinimapOwner(token)) return minimap->Handle(token,event,first,second);
        if (auto* production=ProductionOwner(token)) return production->Handle(token,event,first,second);
        if (menus && menus->Node(token)) return menus->Handle(token,event,first,second);
        if (token==root && (event&0x03ffffffU)==buttonState.clickEvent) {
            // ID와 serial의 크기/순서를 같다고 가정하지 않는다.
            for (const auto& [id,button]:controls) if (Node(button)->serial==first) { activated=id;return 1; }
        }
        if (uber && uber->Node(token)) return uber->Handle(token,event,first,second); // 같은 실제 루트가 현재 divider와 HUD 모드를 처리한다.
        return 0;
    }
    // 자식 먼저 Kill한 실제 큐를 비우며 루트/serial/count를 임의 초기화하지 않는다.
    void Clear(bool preserveWorldUi=false,bool deferCleanup=false) { // 명시 보존 교체는 같은 실제 HTML의 OnExit를 공통 후반 Cleanup까지 남길 수 있다.
        const auto keptMain=preserveWorldUi ? LiveMain() : 0U; //HTML 표시 전환은 실제 뒤쪽 메인 부모/버튼/기한을 보존한다.
        if (preserveWorldUi) {
            // 이 페이지가 만든 돌 버튼과 그 배경만 같은 자식 우선 수명으로 반납한다.
            for (const auto& control:controls) if (!keptMain || Node(control.second)->parent!=keptMain) lifetime->Kill(control.second);
        } else {
            // Kill이 root.child를 바꾸므로 현재 머리를 매번 읽는다.
            while (Node(root)->child) lifetime->Kill(Node(root)->child);
        }
        if (!deferCleanup) lifetime->Cleanup();if (!preserveWorldUi) { CloseMinimaps();CloseProduction();if (menus) { menus->CloseMovies();menus->CloseHtmlWindows();menus->CloseBackgroundGifs();menus->CloseChatWindows();menus->CloseNsInfo();menus->CloseTextEntries(); } }if (keptMain) std::erase_if(controls,[&](const auto& value) { const auto* node=Node(value.second);return !node || node->parent!=keptMain; });else { controls.clear();commonButtonNodes.clear(); }activated.reset();
    }
    void AbandonMainCreation(std::uint32_t previousToken) { // 생성에 실패한 새 가족만 Kill하고 기존 HTML의 지연 삭제 큐는 그대로 보존한다.
        for (const auto token:create.entries) if (token>previousToken && !(Node(token)->flags&0x10000U)) lifetime->Kill(token); // 아직 부모에 붙지 않은 버튼/배경도 실제 등록표에서 찾아 같은 공통 수명으로 반납한다.
        const auto unregistered=[&](const auto& entry) { return entry.first>previousToken && std::find(create.entries.begin(),create.entries.end(),entry.first)==create.entries.end(); }; // 기본 생성 이전 할당 실패의 저장소만 즉시 반납한다.
        std::erase_if(mainMenus,unregistered);std::erase_if(stones,unregistered);std::erase_if(backgrounds,unregistered);std::erase_if(bases,unregistered);
        if (mainMenu>previousToken) mainMenu=0; // 원문 생성자 EH와 달리 호스트의 다음 화면 재합성이 미완성 부모를 재사용하지 않도록 한다.
    }
};
// 구현 주소는 생성 이후 이동하지 않아 순환 훅이 안정된 처리기를 조회한다.
RawButtonControls::RawButtonControls(o::OriginalEdition edition,RawButtonHooks hooks,std::uint32_t* sharedFullRefresh):impl_(std::make_unique<Impl>(edition,std::move(hooks),sharedFullRefresh)) {}
// 소유자 해제 시에도 복원된 가상 소멸자가 실제 저장소/표를 정리한다.
RawButtonControls::~RawButtonControls() { impl_->Clear();impl_->lifetime->Kill(impl_->root);impl_->lifetime->Cleanup(); }
// 쓰기 전에 전체 화면 입력을 검증하고 이전 페이지를 실제 수명 경로로 정리한다.
void RawButtonControls::SetControls(std::span<const GumpControl> controls,std::span<const std::string> labels,
    int width,int height,RawButtonAssets assets,bool preserveWorldUi,bool deferCleanup,std::optional<std::int32_t> familyDepth,bool mainMenuParent) {
    if (deferCleanup && !preserveWorldUi) throw std::invalid_argument("전체 UI 반납에서 HTML 지연 보존을 사용할 수 없음"); // 잘못된 수명 계약을 변경 전에 거부한다.
    auto& state=*impl_;if (width<=0 || height<=0 || controls.size()*2+1>=kGumpRegistryCapacity) throw std::out_of_range("raw 버튼 화면/개수 범위 오류");
    std::map<int,bool> ids;
    // 메뉴 행은 다른 실제 처리기의 대상이므로 돌 버튼 등록에 포함하지 않는다.
    for (const auto& control:controls) if (!control.menu) {
        if (control.id<0 || static_cast<std::size_t>(control.id)>=labels.size() || !ids.emplace(control.id,true).second ||
            control.rect.right<=control.rect.left || control.rect.bottom<=control.rect.top) throw std::invalid_argument("raw 버튼 입력 오류");
    }
    const auto existingMain=mainMenuParent ? state.LiveMain() : 0U;
    if (!existingMain) state.Clear(preserveWorldUi,deferCleanup);state.assets=assets;state.backgroundAsset={assets.type,assets.type};state.backgroundFrame={assets.width,assets.height};
    state.stoneState.palette=assets.palette;state.stoneState.backgroundType=assets.type;state.stoneState.backgroundFrame=assets.frame;
    state.create.screenWidth=width;state.create.screenHeight=height;auto& root=*state.Node(state.root);
    root.baseWidth=root.width=static_cast<float>(width);root.baseHeight=root.height=static_cast<float>(height);
    if (existingMain) {
        auto& node=*state.Node(existingMain);node.baseWidth=node.width=static_cast<float>(width);node.baseHeight=node.height=static_cast<float>(height);
        for (const auto& control:controls) if (!control.menu) { // 언어가 바뀐 라벨만 같은 실제 돌 버튼에서 다시 측정하며 부모/45초 기한을 재생성하지 않는다.
            const auto found=state.controls.find(control.id);if (found==state.controls.end()) throw std::logic_error("메인 재사용의 실제 버튼 누락");
            auto& button=*state.stones.at(found->second);const auto& label=labels[static_cast<std::size_t>(control.id)];
            if (std::string_view(button.label.data())!=label) state.stone->SetLabel(found->second,label.c_str());
        }
        state.Changed();return;
    } //재합성/안내창 복귀는 같은 부모와 버튼을 재사용해45초 기한을 새로 시작하지 않는다.
    const auto previousToken=state.nextToken; // 메인 생성 전의 다른 UI와 이번 부분 가족을 구별한다.
    try {
    if (mainMenuParent) {
        if (!state.menus || state.create.collection.edition!=o::OriginalEdition::Patch1078 || (controls.size()!=8 && controls.size()!=9)) throw std::invalid_argument("원문 메인 부모 생성 계약");
        const auto token=++state.nextToken;state.mainMenus.emplace(token,std::make_unique<MainMenuNode>());state.mainMenu=token;state.factory->Construct(token,0,0,0,1);auto& node=*state.mainMenus.at(token);node.vtable=0x515fd4U;node.command=62; //보호00540459의3e이며 유지를 허용하는 타입11로 바꾸지 않는다.
        node.activity.deadline=(state.hooks.now ? state.hooks.now() : 0.0)+45.0;node.activity.pointer={0,0};node.baseWidth=node.width=static_cast<float>(width);node.baseHeight=node.height=static_cast<float>(height);
        state.tree->Attach(token,0,0,state.root,0);state.tree->AddDepth(token,0U-80U-node.depth);state.commonButtonNodes.insert(token);
    }
    // 화면이 공급한 전체 버튼 경계를 같은 생성자/입력/Draw 저장소에 전달한다.
    for (const auto& control:controls) if (!control.menu) {
        const auto token=++state.nextToken;state.stones.emplace(token,std::make_unique<StoneButtonGumpNode>());
        state.stone->Construct(token,control.rect.right-control.rect.left,control.rect.bottom-control.rect.top,labels[static_cast<std::size_t>(control.id)].c_str());
        if (state.menus) { auto& node=*state.stones.at(token);state.menus->MeasureText(node.label,node.textContext,node.textWidth,node.textHeight,0xffffffffU); } //Stone의 같은 실제 문맥/글꼴 측정기로 가운데 배치한다. 예전 canvas DrawPlan의 부수 측정에 의존하지 않는다.
        state.controls.emplace(control.id,token);if (control.instant) state.stones.at(token)->buttonFlags|=kInstant;
        state.buttons->SetEnabled(token,control.enabled);state.stone->Attach(token,static_cast<float>(control.rect.left),static_cast<float>(control.rect.top),mainMenuParent ? state.mainMenu : state.root,1);
        if (mainMenuParent) { auto& parent=*state.mainMenus.at(state.mainMenu);const auto index=static_cast<std::size_t>(std::distance(controls.data(),&control));const auto slot=controls.size()==8 && index>=5 ? index+1 : index;parent.buttons[slot]=token;parent.ids[slot]=control.id; } //Intro 없는 경우에도 원문5번은 비워 Credits/Options/Quit의 슬롯6/7/8을 유지한다.
        if (familyDepth) { state.tree->AddDepth(token,std::bit_cast<std::uint32_t>(*familyDepth)-state.Node(token)->depth);state.commonButtonNodes.insert(token);state.commonButtonNodes.insert(state.stones.at(token)->background); } //원문 MainMenu 자식-83/배경-82를 맞추고 이 가족만 공통 Draw에 명시 제출한다.
    }
    if (mainMenuParent) { state.lifetime->SetIdle(state.mainMenu,true);state.menus->SetMainMenuSerial(state.Node(state.mainMenu)->serial);state.menus->SetMainMenuModal(state.mainMenu); } //생성자의 같은 serial을 Help 허용 조회에 쓴 뒤 실제 모달을 연다. 이름 창이나 맵 목록이 떠 있으면 그 아래에 둔다.
    state.Changed();
    }catch (...) { if (mainMenuParent) state.AbandonMainCreation(previousToken);throw; } // 정상 원문 순서는 유지하며 실패한 호스트 부모만 재사용 대상에서 제외한다.
}
// 명령은 부모 가상 통지 시에만 생성된다. release의 화면 위치만으로 새 명령을 만들지 않는다.
std::optional<int> RawButtonControls::Event(InputEvent event) { return RouteInput(event).activated; }
// 성공 Gump 토큰을 잃지 않아 같은 사건을 UI와 월드에 두 번 적용하지 않는다.
RawButtonInputResult RawButtonControls::RouteInput(InputEvent event) {
    auto& state=*impl_;state.activated.reset();state.currentPoll=event;
    const auto consumed=state.input->Route(event.code,std::bit_cast<std::uint32_t>(event.x),std::bit_cast<std::uint32_t>(event.y)); // 현재 공통 focus/dialog/root 순서를 그대로 쓴다.
    return {consumed,state.activated};
}
// 루트 교체 뒤에도 처음 생성한 토큰의 사본을 반환하지 않는다.
std::uint32_t RawButtonControls::RootToken() const { return impl_->create.entries[0]; }
const std::uint32_t& RawButtonControls::RootTokenValue() const { return impl_->create.entries[0]; } //슬롯을복사하지않고현재루트교체결과를같은주소에서읽는다.
// 현재 화면 번호에 대응하는 실제 버튼만 조회한다. 생성 순서나 serial을 화면 번호로 간주하지 않는다.
std::uint32_t RawButtonControls::ControlGump(int id) const { const auto found=impl_->controls.find(id);return found==impl_->controls.end() ? 0U : found->second; }
void RawButtonControls::BindMainMenu(RawMainMenuHooks hooks) { if (!hooks.enabled || !hooks.htmlInstances || !hooks.queue) throw std::invalid_argument("메인 현재 Client 경계 없음");impl_->mainHooks=std::move(hooks); } //장치 연결은 부모를 만들거나 옵션을 읽어 쓰지 않는다.
void RawButtonControls::BindChecking(o::RawCheckingFlag checking,std::optional<std::string>* detail) { impl_->life.checking=checking;impl_->treeState.checking=checking;impl_->diagnosticDetail=detail; } //뷰 객체의 주소가 아닌 같은 원래 owner 주소/자체값과 상세 저장소를 빌린다.
std::uint32_t RawButtonControls::MainMenuToken() const { return impl_->LiveMain(); } //실제 dead 관문만 사용한다.
std::string RawButtonControls::MainMenuReport() const { const auto& s=*impl_;std::ostringstream out;const auto token=s.LiveMain();out<<"main_menu_parent\t"<<token;if (token) { const auto& node=*s.mainMenus.at(token);out<<'\t'<<node.serial<<'\t'<<node.activity.deadline<<'\t'<<node.activity.pointer.x<<'\t'<<node.activity.pointer.y; }out<<'\n';return out.str(); } //읽기 전용 검사이며 기한/모달을 수정하지 않는다.
// 메인 버튼을 현재 글꼴로 측정하고 가장 넓은 폭으로 통일한 뒤 첫4개/나머지의 두 행을 각각 가운데에 둔다.
// 원본: 004ce940(10.78), 간격00502314=4, y=SCREENH/3+55 또는+78이다. 실제 메인 부모가 있으면 그 자식으로, 독립 배치 검사에서는 공통 루트 아래에 같은 깊이로 둔다.
void RawButtonControls::LayoutMainMenuControls(std::span<GumpControl> controls) {
    auto& s=*impl_;if (s.create.collection.edition!=o::OriginalEdition::Patch1078 || controls.size()<4 || controls.size()>9) throw std::invalid_argument("10.78 메인 버튼 배치 계약");
    float maximum{}; // 원문 local_10의 현재 최대 글자맞춤 폭이다.
    for (const auto& control:controls) { // 모든 실제 버튼을 측정한 뒤에만 공통 폭을 적용한다.
        const auto token=ControlGump(control.id);if (control.menu || !token) throw std::invalid_argument("메인 배치의 실제 돌 버튼 없음");
        s.stone->FitToText(token);const auto width=s.Node(token)->baseWidth;if (maximum<width) maximum=width;
    }
    for (const auto& control:controls) { // 높이는 각 글자맞춤 결과를 유지하고 기본/배율 폭만 같은 값으로 바꾼다.
        auto& node=*s.Node(ControlGump(control.id));node.baseWidth=maximum;node.width=static_cast<float>(static_cast<double>(maximum)*node.scale);
    }
    for (std::size_t start=0;start<controls.size();start+=4) { // 첫 행4개와 선택적 Intro를 포함한 나머지 최대5개를 각각 배치한다.
        const auto end=start==0 ? std::size_t{4} : controls.size();float total{};
        for (auto index=start;index<end;++index) total=static_cast<float>(static_cast<double>(total)+s.Node(ControlGump(controls[index].id))->baseWidth+4.0); // 원문은 존재하는 버튼에만 간격을 더한다.
        float x=static_cast<float>((static_cast<double>(s.Node(s.create.entries[0])->baseWidth)-(static_cast<double>(total)-4.0))*0.5);
        // 원본은 y=SCREENH/3+55(+78)다. 1024x768에서 로고 그림(640x480, 가운데 배치) 아래 167이다. 4차 와이드(높이 800 초과)에서는 같은 식이 버튼을 로고 위로 올리므로
        // 그림 기준 같은 위치((H-480)/2+112+55)를 쓴다. 800 이하는 기존 원문/호환 값 그대로다. 원본과 다른 Windows10/11 와이드 호환 처리다.
        const int baseline=s.create.screenHeight>800 ? (s.create.screenHeight-480)/2+112 : s.create.screenHeight/3;
        const auto y=static_cast<float>(baseline+(start ? 78 : 55));
        for (auto index=start;index<end;++index) { // 같은 실제 버튼을 재부착하고 그 결과 경계로 클릭 위치도 갱신한다.
            auto& control=controls[index];const auto token=ControlGump(control.id);const auto depth=s.Node(token)->depth;
            s.tree->Push(token); // 원본 부모는 미부착 자식을 받지만 현재 호스트는 이미 임시 배치를 마쳤으므로 기존 형제 링크를 먼저 해제한다.
            s.stone->Attach(token,x,y,s.LiveMain() ? s.LiveMain() : s.create.entries[0],0);s.tree->AddDepth(token,depth-s.Node(token)->depth);control.rect=s.collection->Bounds(token);
            x=static_cast<float>(static_cast<double>(x)+s.Node(token)->baseWidth+4.0);
        }
        if (end==controls.size()) break;
    }
    s.Changed();
}
// count/visible로 대체하지 않고 원문처럼 고정 등록칸과 현재 serial/dead만 읽는다.
std::uint32_t RawButtonControls::SerialGump(std::uint32_t serial) const { return FindCurrentGumpSerial(impl_->create.entries,serial,[this](auto token) { return impl_->Node(token); }); }
std::uint32_t RawButtonControls::GumpSerial(std::uint32_t token) const { const auto* node=impl_->Node(token);if (!node) throw std::out_of_range("현재 Gump serial의 실제 노드 없음");return node->serial; } //원문의 직접+2c 읽기이며 visible/dead/등록 필터를 추가하지 않는다.
// 원문은 등록 ID를 읽으며 serial이나 명령으로 다시 검색하지 않는다.
// 채팅/현재 HUD가 같은 원문 알림 등록 ID를 조회한다.
std::uint32_t& RawButtonControls::ChatAlertSerial() { return impl_->productionGlobals.chatAlertSerial; }
bool RawButtonControls::PulseRegisteredIfIdle(std::uint32_t id) {
    auto& s=*impl_;if (id>=s.create.entries.size()) throw std::out_of_range("점멸 대상의 원본 등록 ID 범위");const auto token=s.create.entries[id];if (!token) return false;
    if (const auto* node=s.Node(token);node && node->vtable==0x51503cU) { const auto& root=*static_cast<const UberRootNode*>(node);if (root.minimapDivider || root.vertical || (root.minimap&0x10U)) return false;throw std::logic_error("필수 자식 없는 Uber의 원문 버튼 점멸 가상 호출"); }
    auto* button=s.stones.contains(token) ? static_cast<ButtonGumpNode*>(s.stones.at(token).get()) : s.menus ? s.menus->BaseButton(token) : nullptr;
    if (!button) throw std::logic_error("원본 버튼 점멸 대상의 실제+a0/+a4/+ac 미복원");if (button->pressed || button->value || (button->buttonFlags&0x10U)) return false;s.buttons->SetPulse(token,true);return true;
}
//004666d0은 같은 현재 표의 유지 타입과 dead를 제외해 실제 Kill만 예약한다.
void RawButtonControls::KillStateGumps() { impl_->lifetime->KillExceptType(impl_->stateRetainedType); } //현재 실제 등록표의 원문 필터를 재사용하며 Cleanup은 별도다.
// 원문 현재 예산 serial의 같은 노드를 Push/Attach하며 금액/시각/전체 화면을 새로 쓰지 않는다.
void RawButtonControls::RefreshStormPower() {
    auto& s=*impl_;RefreshStormPowerGump(s.create.entries,s.productionGlobals.budgetSerial,{[&s](auto token) { return s.Node(token); },[&s](auto token) { s.tree->Push(token); },[&s](auto token,float x,float y,auto parent,auto mode) { s.Attach(token,x,y,parent,mode); }});
}
// Kill에서 즉시 해제하지 않아 현재 메뉴 입력 callback의 나머지 실행을 보존한다.
void RawButtonControls::KillGump(std::uint32_t token) { impl_->lifetime->Kill(token);impl_->Changed(); }
// 004d68c2의 현재 focus/dialog 관문 뒤004d69f4의 raw 사건 통지를 일반 큐보다 먼저 실행한다.
RawButtonPointerResult RawButtonControls::NotifyPointer(InputEvent event,std::uint32_t mode,bool cursorActive,bool allowOverlay) {
    auto& state=*impl_;state.currentPoll=event;state.pointerPosition={event.x,event.y};state.activated.reset();
    RawButtonPointerResult result; // 미호출 Overlay와 실제 반환0을 구별하여 커서 fallback을 상위에 전달한다.
    if (!(event.code&InputCode::kOutside)) {
        const bool overlayAllowed=state.life.currentDialog!=0 || (allowOverlay && mode==0 && !state.life.focus && !cursorActive); // 실제 modal OR는 host 차단/focus/활성 커서 조건보다 바깥이며 현재 Pick이 modal 앞 대상을 고른다.
        if (overlayAllowed) result.overlay=state.input->Overlay(event.code,{event.x,event.y});
        state.frame->Broadcast(event.code,std::bit_cast<std::uint32_t>(event.x),std::bit_cast<std::uint32_t>(event.y));
    }
    // 원본 밖 포인터는 이 두 통지를 건너뛴다. 합성 release 보정은 별도 입력 준비 경계이며 여기서 캡처를 임의 해제하지 않는다.
    result.activated=std::exchange(state.activated,{});result.changed=std::exchange(state.changed,false);return result;
}
// Kill 예약을 같은 공통 표의 가상 소멸로 옮긴다. 현재 삭제 큐 재조회는 기존 GumpLifetime이 소유한다.
bool RawButtonControls::CleanupGumps() { impl_->lifetime->Cleanup();impl_->RetireHudOwners();return std::exchange(impl_->changed,false); }
// 같은 idle 표에 대한 실제 가상 분배만 실행한다. Idle 중 Kill한 대상은 다음 Cleanup까지 실제 저장소에 남는다.
bool RawButtonControls::IdleGumps() { impl_->frame->Idle();return std::exchange(impl_->changed,false); }
void RawButtonControls::RedrawRoots() { impl_->frame->RedrawRoots(); } //실제 공통 필터와 각 노드의 현재 redraw를 사용한다.
// 기존 독립 검사 계약을 유지하는 결합 경계다. Client 프레임 연결에서는 사용하지 않는다.
bool RawButtonControls::Poll(InputEvent event) {
    auto& state=*impl_;state.currentPoll=event;state.pointerPosition={event.x,event.y};
    if (event.code&InputCode::kOutside) Cancel();
    state.frame->Broadcast(0,std::bit_cast<std::uint32_t>(event.x),std::bit_cast<std::uint32_t>(event.y));state.frame->Idle();
    const bool result=state.changed;state.changed=false;return result;
}
// 캡처/idle/누름 해제는 같은 ButtonGump의 release 몸체를 사용한다.
void RawButtonControls::Cancel() {
    auto& state=*impl_;if (state.life.focus) state.input->Route(InputCode::kLeftButton|InputCode::kRelease,0xffffffffU,0xffffffffU);
    state.activated.reset();
}
// 현재 입력 드레인의 후속 사건이 반납된 HTML 자식을 다시 pick/발화하지 못하게 한다.
void RawButtonControls::RetirePageControls() {
    auto& state=*impl_;
    for (const auto& control:state.controls) state.lifetime->Kill(control.second); // 버튼/자식 배경은 기존 가상 Kill을 따른다.
    state.controls.clear();state.activated.reset();state.Changed();
}
// 캡처 우선 및 includeHidden=1의 실제 원본 분배이며 UI 상태를 임의 갱신하지 않는다.
void RawButtonControls::RefreshProduction() { impl_->input->Route(kRefreshProductionEvent,0,0,true); }
// 원문004b7444의 includeHidden1을 실제 공통 Route에 전달하며 포인터 폴링 기록을 새로 쓰지 않는다.
std::uint32_t RawButtonControls::NotifyHudMode(std::uint32_t command) { return NotifyHudMode(command,1); }
// 실제 원문00466200의 현재 캡처 우선/선택 modal/루트 분배를 그대로 사용한다.
std::uint32_t RawButtonControls::NotifyHudMode(std::uint32_t command,std::uint32_t mode) { return impl_->input->Route(command,mode,0,true); }
// 공통 등록표와 현재 파생 가상 분배를 그대로 빌려 메뉴 처리기를 생성한다.
RawMenuControls& RawButtonControls::EnableMenus(const GameAssets& assets,FontStore& fonts,RawMenuHooks hooks) {
    auto& s=*impl_;if (s.menus) throw std::logic_error("실제 메뉴 계층은 한 번만 연결 가능");
    s.productionGlobals.backgroundType=static_cast<std::uint32_t>(assets.Find("fortGump").block+o::kFirstAssetTypeNumber); // 초기 HUD도 실제 원문 타입 연결 뒤 같은 배경 전역을 읽는다.
    RawMenuTree tree{s.create,s.life,*s.factory,*s.collection,*s.tree,*s.lifetime,*s.events,*s.input,*s.stone,
        [&s](auto token) -> GumpBackgroundNode* { if (s.uber) if (auto* node=s.uber->Background(token)) return node;const auto it=s.backgrounds.find(token);const auto* production=s.ProductionOwner(token);return it==s.backgrounds.end() ? (production ? production->Background(token) : nullptr) : it->second.get(); },
        [&s] { return ++s.nextToken; },[&s](auto token) { return s.Node(token); },
        [&s](auto token,float x,float y,auto parent,auto mode) { s.Attach(token,x,y,parent,mode); },[&s] { s.Changed(); },[&s](auto token,bool erase) { s.BaseRedraw(token,erase); },[&s](auto rect,auto flags) { s.DirectRedraw(rect,flags); }};
    s.menus=std::make_unique<RawMenuControls>(std::move(tree),assets,fonts,std::move(hooks));
    RawMenuExternalGumps commonButtons;commonButtons.owns=[&s](auto token) { return s.commonButtonNodes.contains(token); }; //명시 선택한 메인 버튼과 실제 배경 자식만 분배하며 기존 독립 메뉴 호출은 바꾸지 않는다.
    commonButtons.draw=[&s,&fonts](auto token,GumpPixelTarget& target,GumpGlyphColorState& colors,GumpBackgroundDraw& background) {
        if (s.stones.contains(token)) { GumpTextDraw text(fonts,MakeGumpGlyphPixelHooks(target,colors),s.create.collection.edition);s.stone->Draw(token,*s.collection,text,target); } //선/글자는 원문 Stone.Draw가 그리며 배경은 자신의 정렬 항목에서 그린다.
        else if (!s.mainMenus.contains(token)) background.Draw(token); //메인 부모의 원문 Draw는 빈 몸체이며 자식은 같은 수집/정렬 항목으로 그린다.
    };
    s.menus->BindCommonButtons(std::move(commonButtons));return *s.menus;
}
// 별도 메뉴 트리 사본을 만들지 않고 같은 현재 확장 계층을 반환한다.
RawMenuControls* RawButtonControls::Menus() const { return impl_->menus.get(); }
// 장치 밖의 실제 현재 전역은 호출자에게 맡기고 공통 배경/등록/수명은 기존 단일 소유자를 사용한다.
RawUberRootControls& RawButtonControls::EnableUberRoot(RawUberRootContext context) {
    auto& s=*impl_;if (s.uber || !s.menus) throw std::logic_error("전체 Uber 공통 메뉴/단일 처리기 수명 오류");
    RawMenuTree tree{s.create,s.life,*s.factory,*s.collection,*s.tree,*s.lifetime,*s.events,*s.input,*s.stone,
        [&s](auto token) -> GumpBackgroundNode* { if (s.uber) if (auto* node=s.uber->Background(token)) return node;return s.menus->Background(token); },
        [&s] { return ++s.nextToken; },[&s](auto token) { return s.Node(token); },
        [&s](auto token,float x,float y,auto parent,auto mode) { s.Attach(token,x,y,parent,mode); },[&s] { s.Changed(); },[&s](auto token,bool erase) { s.BaseRedraw(token,erase); },[&s](auto rect,auto flags) { s.DirectRedraw(rect,flags); }};
    const auto read=context.root.read;const auto write=context.root.write;const auto replaced=context.replaced; // 원문 공유 배경 세 필드와 호스트 루트 별칭만 이 소유자에 연결한다.
    context.root.read=[&s,read](auto address) -> std::uint32_t { switch (address) {
        case 0x540451:return 54;case 0x542664:return 1;case 0x5c78f0:return static_cast<std::uint32_t>(s.create.screenWidth);case 0x5c78f4:return static_cast<std::uint32_t>(s.create.screenHeight);
        case 0x5ca920:return s.productionGlobals.backgroundType;case 0x5ca924:return s.productionGlobals.backgroundFrame;case 0x5ca928:return s.productionGlobals.panelFrame;
        default:if (!read) throw std::logic_error("Uber 현재 전역 읽기 미연결");return read(address);
    } };
    context.root.write=[&s,write](auto address,auto value) { switch (address) {
        case 0x5ca920:s.productionGlobals.backgroundType=value;return;case 0x5ca924:s.productionGlobals.backgroundFrame=value;return;case 0x5ca928:s.productionGlobals.panelFrame=value;return;
        default:if (!write) throw std::logic_error("Uber 현재 전역 쓰기 미연결");write(address,value);
    } };
    context.replaced=[&s,replaced](auto token) { s.root=token;if (replaced) replaced(token); }; // 실제 등록0과 SetControls의 같은 루트 주소를 맞춘다.
    s.uber=std::make_unique<RawUberRootControls>(std::move(tree),*s.menus,std::move(context));return *s.uber;
}
RawUberRootControls* RawButtonControls::UberRoot() const { return impl_->uber.get(); } // 같은 실제 파생 저장소의 고정 소유자다.
void RawButtonControls::RecreateUberRoot() { if (!impl_->uber) throw std::logic_error("전체 HUD 재생성의 실제 Uber 처리기 미설치");impl_->uber->Recreate(); } //선택 위치에서만 장치를 요구하며 현재 등록0은 원문 부모가 조회한다.
ScreenRect& RawButtonControls::MapViewRect() { return impl_->treeState.mapView; } // 실제 정렬 처리기와 같은 저장소다.
std::uint32_t RawButtonControls::CurrentOverride() const { return impl_->create.collection.overrideHead; } //현재 MovieGump 등 실제 override만 같은 프레임 관문에 공급한다.
std::uint32_t RawButtonControls::BubbleGump(std::uint32_t token,std::uint32_t event,std::uint32_t first,std::uint32_t second) { return impl_->events->Bubble(token,event,first,second); } // 자신의 입력/필터와 부모 전달을 구별한다.
// 같은 현재 배경 전역과 실제 기본 버튼을 전체 NSInfo 생성자에 연결한다.
std::uint32_t RawButtonControls::ConstructNsInfo(RawNsInfoContext context) {
    auto& s=*impl_;if (!s.menus) throw std::logic_error("NSInfo 공통 메뉴/문자 계층 미연결");const auto supplied=context.read;
    context.read=[&s,supplied](auto address) { if (address==0x5427a8U) return s.buttonState.clickEvent;if (address==0x5ca920U) return s.productionGlobals.backgroundType;if (address==0x5ca924U) return s.productionGlobals.backgroundFrame;if (address==0x5ca928U) return s.productionGlobals.panelFrame;if (!supplied) throw std::logic_error("NSInfo 실제 TYPE/색 전역 미연결");return supplied(address); }; //NSInfo도 실제 Button 처리기의 같은 현재 clickEvent를 읽는다.
    context.constructButton=[&s](auto token,auto width,auto height,auto flags) { s.buttons->ConstructBase(token,width,height,flags); };context.enabled=[&s](auto token,bool enabled) { s.buttons->SetEnabled(token,enabled); };context.value=[&s](auto token,auto value) { s.buttons->SetValue(token,value); };return s.menus->CreateNsInfo(std::move(context)); //같은현재Button처리기를파생메타배치에도빌린다.
}
// 같은 공통 참조를 빌려 실제 Warning/Pause를 가상 분배와 원본 정렬 Draw에 연결한다.
WarningMessages& RawButtonControls::EnableWarnings(std::function<double()> now,std::function<void()> sound,MessageGumpHooks pauseContext,std::function<bool()> suppressed) {
    auto& s=*impl_;if (s.warnings || !s.menus) throw std::logic_error("Warning 공통 트리/메뉴 수명 오류");
    RawMenuTree tree{s.create,s.life,*s.factory,*s.collection,*s.tree,*s.lifetime,*s.events,*s.input,*s.stone,
        [&s](auto token) { const auto it=s.backgrounds.find(token);return it==s.backgrounds.end() ? nullptr : it->second.get(); },
        [&s] { return ++s.nextToken; },[&s](auto token) { return s.Node(token); },
        [&s](auto token,float x,float y,auto parent,auto mode) { s.Attach(token,x,y,parent,mode); },[&s] { s.Changed(); },[&s](auto token,bool erase) { s.BaseRedraw(token,erase); },[&s](auto rect,auto flags) { s.DirectRedraw(rect,flags); }};
    s.warnings=std::make_unique<WarningMessages>(std::move(tree),*s.menus,std::move(now),std::move(sound),std::move(pauseContext),std::move(suppressed));return *s.warnings;
}
// 소유권을 넘기지 않고 같은 현재 처리기를 빌린다.
WarningMessages* RawButtonControls::Warnings() const { return impl_->warnings.get(); }
// 같은 공통 참조와 가상 분배를 생산 노드에도 빌려 준다.
RawProductionControls& RawButtonControls::EnableProduction(RawCampaignSession& session,const GameAssets& assets,RawProductionHooks hooks) {
    auto& s=*impl_;if (s.CurrentProduction() || !s.menus) throw std::logic_error("생산 패널 수명/메뉴 연결 오류");
    RawMenuTree tree{s.create,s.life,*s.factory,*s.collection,*s.tree,*s.lifetime,*s.events,*s.input,*s.stone,
        [&s](auto token) { const auto it=s.backgrounds.find(token);return it==s.backgrounds.end() ? nullptr : it->second.get(); },
        [&s] { return ++s.nextToken; },[&s](auto token) { return s.Node(token); },
        [&s](auto token,float x,float y,auto parent,auto mode) { s.Attach(token,x,y,parent,mode); },[&s] { s.Changed(); },[&s](auto token,bool erase) { s.BaseRedraw(token,erase); },[&s](auto rect,auto flags) { s.DirectRedraw(rect,flags); }};
    if (!hooks.poll) hooks.poll=[&s](auto code) { return s.hooks.poll ? s.hooks.poll(code) : s.currentPoll; }; // 같은 공통 폴링 기록을 구분선도 읽는다.
    auto value=std::make_unique<RawProductionControls>(std::move(tree),*s.menus,session,assets,s.productionGlobals,std::move(hooks));auto& result=*value;s.productions.push_back(std::move(value));result.Open();return result;
}
// 실제 전체 생성 경계를 같은 등록표/노드/문자열 수명에 연결한다.
RawProductionControls& RawButtonControls::ConstructProduction(ProductionControlContext context,const GameAssets& assets,RawProductionHooks hooks) {
    auto& s=*impl_;if (!s.menus) throw std::logic_error("초기 생산 생성의 공통 메뉴 미연결");
    RawMenuTree tree{s.create,s.life,*s.factory,*s.collection,*s.tree,*s.lifetime,*s.events,*s.input,*s.stone,
        [&s](auto token) { const auto it=s.backgrounds.find(token);return it==s.backgrounds.end() ? nullptr : it->second.get(); },
        [&s] { return ++s.nextToken; },[&s](auto token) { return s.Node(token); },[&s](auto token,float x,float y,auto parent,auto mode) { s.Attach(token,x,y,parent,mode); },[&s] { s.Changed(); },[&s](auto token,bool erase) { s.BaseRedraw(token,erase); },[&s](auto rect,auto flags) { s.DirectRedraw(rect,flags); }};
    if (!hooks.poll) hooks.poll=[&s](auto code) { return s.hooks.poll ? s.hooks.poll(code) : s.currentPoll; };
    auto value=std::make_unique<RawProductionControls>(std::move(tree),*s.menus,std::move(context),assets,s.productionGlobals,std::move(hooks));auto& result=*value;s.productions.push_back(std::move(value));result.Construct();return result;
}
RawProductionControls* RawButtonControls::Production() const { return impl_->CurrentProduction(); } // 실제현재생성serial만조회하며이전소유자로되돌아가지않는다.
// 테스트 전용 임시 조작이며 원본 분석 결과가 아니다. 게임 설정 파일에 저장하지 않는다.
void RawButtonControls::ConfigureTestBridgePatterns(std::string_view patterns) { impl_->productionGlobals.ConfigureTestBridgePatterns(patterns); }
void RawButtonControls::DisableProduction() { impl_->CloseProduction(); } // 모든실제세대의노드를먼저반납하며전역TYPE시계/순번은유지한다.

// 같은 등록표/수명/입력/원본 셀 그림을 현재Session과 공유한다.
RawMinimapControls& RawButtonControls::EnableMinimap(RawCampaignSession& session,RawMinimapHooks hooks) {
    auto& minimap=EnableMinimap(session.World().Storage(),std::move(hooks));minimap.BindWorld(session.Core());return minimap;
}
// 초기 전체 HUD의 생성도 같은 토큰/공통 수명/실제 물리를 사용한다.
RawMinimapControls& RawButtonControls::EnableMinimap(std::shared_ptr<RawSurfaceStorage> storage,RawMinimapHooks hooks) {
    auto& s=*impl_;if (s.CurrentMinimap() || !s.menus) throw std::logic_error("미니맵 공통 트리/수명 오류");
    RawMenuTree tree{s.create,s.life,*s.factory,*s.collection,*s.tree,*s.lifetime,*s.events,*s.input,*s.stone,
        [&s](auto token) { const auto it=s.backgrounds.find(token);return it==s.backgrounds.end() ? nullptr : it->second.get(); },
        [&s] { return ++s.nextToken; },[&s](auto token) { return s.Node(token); },
        [&s](auto token,float x,float y,auto parent,auto mode) { s.Attach(token,x,y,parent,mode); },[&s] { s.Changed(); },[&s](auto token,bool erase) { s.BaseRedraw(token,erase); },[&s](auto rect,auto flags) { s.DirectRedraw(rect,flags); }};
    auto value=std::make_unique<RawMinimapControls>(std::move(tree),*s.menus,std::move(storage),s.minimapState,s.minimapGlobals,std::move(hooks));auto& result=*value;s.minimaps.push_back(std::move(value));result.Open();return result;
}
// 같은 실제 미니맵의 안정된 처리기만 빌린다.
RawMinimapControls* RawButtonControls::Minimap() const { return impl_->CurrentMinimap(); }
// 원본00480810의 현재 포인터 분기와 생성 후 부착/전체갱신 순서를 유지한다.
void RawButtonControls::ToggleMinimap(const std::function<std::uint32_t()>& create) {
    auto& s=*impl_;
    if (s.minimapGlobals.current) {
        auto* current=s.CurrentMinimap();if (!current) throw std::logic_error("미니맵 전환의 현재 포인터 소유자 누락");
        current->UnbindWorld();s.lifetime->Kill(s.minimapGlobals.current);s.minimapGlobals.current=0;s.minimapState.displayPresent=false;s.Changed();return;
    }
    if (!create) throw std::logic_error("미니맵 전환의 실제 생성 공장 누락");
    const auto token=create();auto* current=s.CurrentMinimap(); // 원문 공장 뒤 현재 포인터를 다시 조회한다.
    if (!current || token!=s.minimapGlobals.current) throw std::logic_error("미니맵 전환의 생성/현재 포인터 불일치");
    current->Attach(token,100,100,s.create.collection.root,0);++s.minimapState.FullRefresh();s.Changed();
}
// 새Uber가이전표시를반납하기전에실제미부착새미니맵공장을실행한다.
RawMinimapControls& RawButtonControls::ConstructMinimap(std::shared_ptr<RawSurfaceStorage> storage,RawMinimapHooks hooks) {
    auto& s=*impl_;if (!s.menus) throw std::logic_error("초기 미니맵 생성의 공통 메뉴 미연결");
    RawMenuTree tree{s.create,s.life,*s.factory,*s.collection,*s.tree,*s.lifetime,*s.events,*s.input,*s.stone,
        [&s](auto token) { const auto it=s.backgrounds.find(token);return it==s.backgrounds.end() ? nullptr : it->second.get(); },
        [&s] { return ++s.nextToken; },[&s](auto token) { return s.Node(token); },
        [&s](auto token,float x,float y,auto parent,auto mode) { s.Attach(token,x,y,parent,mode); },[&s] { s.Changed(); },[&s](auto token,bool erase) { s.BaseRedraw(token,erase); },[&s](auto rect,auto flags) { s.DirectRedraw(rect,flags); }};
    auto value=std::make_unique<RawMinimapControls>(std::move(tree),*s.menus,std::move(storage),s.minimapState,s.minimapGlobals,std::move(hooks));auto& result=*value;s.minimaps.push_back(std::move(value));result.Construct();return result;
}
// Pop/Unpop이현재Session의해제된dirty를호출하지않도록노드보다먼저월드를반납하지않는다.
void RawButtonControls::HideMinimapRows(int rows) { impl_->minimapGlobals.colors.hiddenRows=rows; } // 다음 셀 갱신부터 적용되므로 월드를 만들기 전에 정한다.
void RawButtonControls::DisableMinimap() { impl_->CloseMinimaps(); }

// Form소유ID는알림시점의등록표에서해석하고기본가상+4의지연Kill만요청한다.
o::GumpFormNotice RawButtonControls::ObjectNotice() const {
    auto* current=impl_.get();return MakeGumpFormNotice(current->create,[current](std::uint32_t token,o::Sid object) {
        if (auto* production=current->ProductionOwner(token)) production->ParentGone(token,object.value);else ReleaseGumpObject(*current->lifetime,token,object);current->Changed();
    });
}
// 원본00463ff0과 같은 실제 등록 배열을 요청 시 읽는다. 등록 없는0은 그대로 반환한다.
std::uint32_t RawButtonControls::RegisteredGump(std::uint32_t id) const {
    if (id>=impl_->create.entries.size()) throw std::out_of_range("현재 Gump 등록ID 물리 범위 오류");
    return impl_->create.entries[id];
}
// 실제 노드가 존재하는 대상의 가상 처리기에만 직접 보낸다.
std::uint32_t RawButtonControls::HandleGump(std::uint32_t token,std::uint32_t event,std::uint32_t first,std::uint32_t second) {
    if (!token || !impl_->Node(token)) throw std::out_of_range("현재 직접 Gump 가상 처리 대상 없음");
    return impl_->Handle(token,event,first,second);
}
// 커서 Query의465ed0은 전체 자식 선택466020과 달리 루트 직계 자식만 검사한다.
std::uint32_t RawButtonControls::PickGump(ScreenPoint point) const { return impl_->events->PickTopLevel(point); }
// 실제 사건처럼 자식부터 보며 입력 처리기는 호출하지 않는다. 최상위 HUD 아래 생산 아이콘도 검사한다.
LongPressUiTarget RawButtonControls::LongPressAt(ScreenPoint point) const {
    auto& s=*impl_;const auto root=s.life.currentDialog ? s.life.currentDialog : PickGump(point);
    if (!root) return {};
    std::size_t visits{}; // 손상된 트리의 순환/한도 초과만 거부한다.
    const auto visit=[&](auto&& self,std::uint32_t token)->LongPressUiTarget { // 자식 우선 조회이며 부모 도움말은 자식이 소비하지 않을 때만 선택한다.
        if (++visits>kGumpRegistryCapacity) throw std::runtime_error("길게 누르기 UI 트리 순환/한도 초과");
        const auto* node=s.Node(token);if (!node || !(node->flags&1U) || (node->flags&0x10000U)) return {};
        const bool inside=GumpControlInput::Contains(s.collection->Bounds(token),point);
        if (!inside && !(node->flags&0x20U)) return {};
        if (inside && s.menus && s.menus->LongPressExcluded(token)) return {true,false,true,token,node->serial};
        for (auto child=node->child;child;child=s.Node(child)->next) { // 원래 입력 분배와 같은 자식 순서로 오른쪽 동작을 찾는다.
            const auto result=self(self,child);if (result.token) return result;
        }
        if (!inside || !(node->flags&0x200U)) return {};
        if (auto* production=s.ProductionOwner(token);production && production->LongPressRightTarget(token,point)) return {true,true,false,token,node->serial};
        const auto stone=s.stones.find(token);const auto* button=stone!=s.stones.end() ? stone->second.get() : (s.menus ? s.menus->BaseButton(token) : nullptr);
        if (button && (button->buttonFlags&1U)) return {true,false,false,token,node->serial};
        if (node->alternateTextPointer || (s.menus && s.menus->LongPressRightTag(token,point))) return {true,true,false,token,node->serial};
        if (button) return {true,false,false,token,node->serial}; // 도움말 없는 오른쪽 버튼 통지는 부모 도움말로 넘기지 않는다.
        return {};
    };
    auto result=visit(visit,root);result.present=true;return result;
}
// 같은 등록표/수명/현재 노드로4651b0을 호출하며 성공 처리기의 DWORD를 토큰으로 대체하는 원본 계약을 유지한다.
std::uint32_t RawButtonControls::DispatchGump(std::uint32_t token,std::uint32_t event,std::uint32_t first,std::uint32_t second,bool includeHidden) const {
    if (!token || !impl_->Node(token)) throw std::out_of_range("현재 재귀 Gump 처리 대상 없음");
    return impl_->events->Dispatch(token,event,first,second,includeHidden);
}
// 원본 커서의cursorLegalGump->parentSid는 UI 트리 부모가 아니라+24의게임 SID다.
std::uint32_t RawButtonControls::GumpParentSid(std::uint32_t token) const {
    const auto* node=token ? impl_->Node(token) : nullptr;
    if (!node) throw std::out_of_range("현재 Gump 부모 SID 조회 대상 없음");
    return node->object;
}
// 캐시를 만들지 않아 파생 부착/깊이 갱신 직후에도 현재 저장 필드를 읽는다.
std::uint32_t RawButtonControls::GumpDepth(std::uint32_t token) const {
    const auto* node=token ? impl_->Node(token) : nullptr;
    if (!node) throw std::out_of_range("현재 Gump 깊이 조회 대상 없음");
    return node->depth;
}
// 같은 메뉴 처리기가 사용하는 현재 루트/수명에 Kill을 요청하고 실제 해제는 기존 후속 정리에 맡긴다.
void RawButtonControls::RequestClosePopups() {
    if (!impl_->menus) throw std::logic_error("실제 Gump 팝업 수명 처리기 미연결");
    impl_->menus->RequestClosePopups();
}
// 원본처럼 현재 직계 연결을 순회한다. dead/visible 필터를 추가하지 않는다.
bool RawButtonControls::BlockingGumpOpen() const {
    return impl_->RootPopup(); //메인 Idle과 같은 실제 루트의 같은4000 검색 몸체를 사용한다.
}
// HTML/Help/미션 안내가 공유하는 같은 원문 모달 표의 현재 개수다.
std::uint32_t RawButtonControls::DialogCount() const { return impl_->life.dialogCount; }
// Guide와 일반 입력이 같은 활성 부모 포인터를 읽는다.
std::uint32_t RawButtonControls::CurrentDialog() const { return impl_->life.currentDialog; }
// 원문565dd4를 먼저 캡처하며 공통00466750을 파생 가상 부착으로 바꾸지 않는다.
void RawButtonControls::MoveCurrentDialog(std::string_view location) {
    auto& s=*impl_;const auto token=s.life.currentDialog;auto* node=token ? s.Node(token) : nullptr;
    if (token && !node) throw std::logic_error("MoveDialog의 현재 모달 노드 미연결");
    MoveDialog(node,location,s.create.screenWidth,s.create.screenHeight,{[&s,token] { s.tree->Push(token); },[&s,token](auto x,auto y,auto parent,auto mode) { s.tree->Attach(token,x,y,parent,mode); }});
}
// 렌더링이 이전 어댑터의 캡처 사본을 조회하지 않게 현재 raw 상태만 읽는다.
std::optional<int> RawButtonControls::Pressed() const {
    // 표시 명령 번호 순서는 부모 트리 방문 순서와 구별한다.
    for (const auto& [id,token]:impl_->controls) { const auto& node=*impl_->stones.at(token);if (node.value || node.pressed) return id; }
    return {};
}
// 기존 별도 사각형 캡처 사본이 아닌 실제 GumpInput focus 전역이다.
bool RawButtonControls::HasCapture() const { return impl_->life.focus!=0; }
// 원본 Draw가 현재 edge 전역을 읽는 반면 잉크/그림자는 생성 시 복사된 문맥을 읽는다.
void RawButtonControls::SetPalette(ButtonPalette palette) { impl_->assets.palette=palette;impl_->stoneState.palette=palette;impl_->Changed(); }
// 새 호스트 노드의 마지막 바이트는 0이며 원본 생성자의 보존/복사 범위는 StoneButtonGump가 처리한다.
std::string RawButtonControls::Label(int id) const {
    const auto& bytes=impl_->stones.at(impl_->controls.at(id))->label;
    return {bytes.begin(),std::find(bytes.begin(),bytes.end(),'\0')};
}
// 글자 측정은 기존 Renderer가 공급하되 좌표/문맥/상태는 실제 돌 버튼 저장소에서 읽는다.
ButtonDrawPlan RawButtonControls::DrawPlan(int id,std::int32_t textWidth,std::int32_t textHeight) const {
    auto& state=*impl_;const auto found=state.controls.find(id);if (found==state.controls.end()) throw std::out_of_range("raw 출력 버튼 ID 없음");
    auto& node=*state.stones.at(found->second);node.textWidth=textWidth;node.textHeight=textHeight;return state.stone->DrawPlan(found->second);
}
// 부착 생성자가 만든 실제 자식의 현재 raw 값만 사용한다.
std::vector<GumpTexturePass> RawButtonControls::BackgroundPlan(int id,ScreenRect clip) const {
    const auto& state=*impl_;const auto button=state.controls.at(id);const auto token=state.stones.at(button)->background;
    const auto& background=*state.backgrounds.at(token);
    return PlanGumpBackground(state.collection->Bounds(token),clip,static_cast<std::int16_t>(background.tileWidth),
        static_cast<std::int16_t>(background.tileHeight),background.backgroundFlags);
}
// 검사 보고는 UI 실행 상태를 드러내며 게임 플레이 완료를 뜻하지 않는다.
std::string RawButtonControls::Report() const {
    const auto& state=*impl_;std::ostringstream out;
    out<<"RawButtons\t"<<state.controls.size()<<'\t'<<state.create.count<<'\t'<<state.create.serial<<'\t'<<state.life.focus<<'\t'
       <<std::count_if(state.life.idle.begin(),state.life.idle.end(),[](auto token) { return token!=0; })<<'\t'
       <<state.bases.size()+state.stones.size()+state.backgrounds.size();
    out<<"\nraw_hud_owners\t"<<state.productions.size()<<'\t'<<state.minimaps.size()<<'\t'<<state.productionGlobals.rootSerial<<'\t'<<state.minimapGlobals.current<<'\t'<<state.minimapGlobals.serial; // 실제소유자수와원문현재대상을동시에읽는다.
    for (const auto& value:state.productions) out<<'\n'<<value->Report(); // 새/이전각세대의실제노드를보고한다.
    for (const auto& value:state.minimaps) if (value->RootToken()) out<<'\n'<<value->Report(); // 현재전역과구별되는살아있는모든표시노드다.
    out<<"\nraw_ui_dirty\t"<<state.redrawCalls<<'\t'<<state.rectangleCalls<<'\t'<<state.structuralCalls; //관측은 실제 요청 누계만 읽는다.
    out<<"\nraw_ui_direct_dirty\t"<<state.directRectangleCalls; //원문 파생의 직접 영역 요청만 읽는 진단이다.
    if (state.uber) out<<'\n'<<state.uber->Report(); // 실제 루트/구분선과 지도 전역을 같은 보고에서 읽는다.
    return out.str();
}
}
