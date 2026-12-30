// 실제 캠페인 부모와 일반 지형·저장 객체를 동일 raw 월드에 설치한다.
#pragma once
#include "client/RawCampaignOwnership.h"
#include "client/RawNormalTerrainWorldBinding.h"
#include "o/RawCampaignWorldLoad.h"
#include <memory>
#include <optional>

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 RawExistingFortChildren, RawCampaignInstallData, RawCampaignInstallEffects 등 형식이 있다.
namespace netstorm::client {
// 일반Fort의기존완료Money/Meta몸체와각wrapper안에서늦게선택하는실제stream이다.
struct RawExistingFortChildren {
    std::function<void(std::uint32_t)> loadObjects; // 실제 객체 child에서 현재 manager의 스트림을 읽으며 생성한다. 독립 값형 입력은 기존 로더를 사용할 수 있다.
    std::shared_ptr<void> stateOwner; //factory의장기상태소유자를모듈/selector보다나중에반납한다.이미Client장기소유면비울수있다.
    std::shared_ptr<o::RawFortMoneyLoad> money; //같은Session SP/Player/깊이를빌리는실제Money모듈이다.
    std::shared_ptr<o::RawFortMetaLoad> meta; //Client의단일6160BYTE Badges/같은Technology내용물모듈이다.
    std::function<void(const o::FortTemplate&,std::uint32_t)> selectMoney; //wrapper진입전에현재manager존재/정책전역을같은MoneyState에동기화한다.
    std::function<o::FortMoneyCursor&(const o::FortTemplate&,std::uint32_t)> moneyStream; //깊이/진단뒤같은현재manager Money를선택한다.
    std::function<void(const o::FortTemplate&,std::uint32_t,bool)> selectMeta; //고정this/현재owner/manager 상태를실제MetaState에선택한다.
    std::function<o::FortMetaStream&(const o::FortTemplate&,bool)> metaStream; //기술부모조회뒤Technology/Badges를실제manager에서선택한다.
};
// 상위 로그인/Template 계층이 소유하는 현재 저장소를 그대로 빌린다.
struct RawCampaignInstallData {
    std::span<const o::FortTemplate> templates; // 현재9 Template의 실제 값형 해석 자료다.
    std::span<o::FortTerritoryStream> territories; // 같은9 Template의 Territory cursor/120BYTE 저장소다.
    std::span<std::uint8_t> headers; // 실제9×20BYTE header이며 부모가 현재 owner의+8에 쓴다.
    std::span<std::uint8_t> handle; // 실제 mySubHandle의 NUL 포함 저장소다.
    std::function<const o::FortTemplate&(std::uint32_t)> templateAt; // 실제 Client는 현재 manager를 조회해 빌린 자료도 같은 객체로 반환한다.
    std::function<o::FortTerritoryStream&(std::uint32_t)> territoryAt; // 같은 manager의 현재 지형 cursor다. 기존 독립 입력은 위 span을 유지한다.
    std::function<RawExistingFortChildren(const o::RawFortObjectLoad&)> existingFort; //실제Object모듈생성뒤같은모듈을재사용해Money/Meta를구성한다.캠페인은비워둔다.
    std::function<void(const o::RawFortObjectLoad&,std::uint32_t)> campaignObjects; // 실제 Session의 캠페인도 같은 원시 Objects 부모를 사용한다. 독립 값형 Runtime만 기존 레코드 입력을 유지한다.
};
// Core 밖의 실제 UI/번역/가상 상태/진단 경계만 공급한다. gameplay 효과는 아래 실제 모듈을 사용한다.
struct RawCampaignInstallEffects {
    std::function<std::span<const std::uint8_t>()> translateYou; // 현재 번역키 You의 실제 NUL 포함 바이트다.
    std::function<void(std::string_view,std::span<const std::uint8_t>)> setConfig; // 현재 fort.mySubHandle을 저장한다.
    std::function<void()> refreshWindowTitle,resetCamera; // 원본 창 제목 갱신과 카메라 재설정의 실제 소비자다.
    std::function<void(o::RawIslandBuilderAssertion)> builderAssertion; // PlaceAll의 실제 진단이다.
    std::function<void(o::FortWorldLoadAssertion)> territoryAssertion; // 현재 Territory의 누락/범위 진단이다.
    std::function<void(o::Sid)> notifySurface; // 저장 QA 지정 뒤 다리의 실제 표면 통지다.
    std::function<void(o::Sid,std::uint32_t)> setState; // Factory 상태의 실제 가상+84 분배기다.
    std::function<std::int32_t(o::Sid)> virtualCount; // 실제 가상+80이며 편집 분기에서도 기본1로 바꾸지 않는다.
    const o::CanonDecoderDiagnostics* decoderDiagnostics{}; // 현재 Canon 진단 owner를 같은 섬/지형/설치 수명 동안 빌린다.
    std::function<void()> preparePriests; // 같은 Session의 현재 기술·지역 사제 준비를 실제 World 부모가 호출한다.
    std::function<void(const o::RawIslandBuilderState&,std::int32_t)> populateIsland; // Fort alternate 로드의 섬0 채우기(원문 0046e630)를 같은 Session 장치로 실행한다. 비면 미연결 오류를 유지한다(M6-n).
};
// Player/사제/Asset PostPop을 먼저 같은 Core에 등록한 뒤 첫 객체 생성 전에 구성한다.
// 이 연결은 전투 프레임/Ready/경제 스크립트 부모를 대신하지 않는다.
class RawCampaignWorldRuntime {
public:
    // 모든 자료와 실제 모듈은 이 연결보다 오래 살아야 한다. 다른 Pool/Player 기록은 거부한다.
    RawCampaignWorldRuntime(RawSurfaceWorld& world,o::ChunkMap& chunks,o::RawIslandRuntime& islands,
        o::RawPlayerWorld& player,RawNormalTerrainWorldBinding& normal,o::GameRandom& random,const o::SquidReward& hp,
        RawCampaignOwnership& ownership,o::RawFortFinishOwner& finish,const o::RawContainedCreate& contained,
        o::FortObjectLoadState& objects,o::CampaignWorldGlobals& globals,std::uint32_t& puzzlePiece,
        std::int32_t& noRegion,RawCampaignInstallData data,RawCampaignInstallEffects effects);
    // 내부 훅의 고정 주소를 유지하며 복사/이동하지 않는다.
    ~RawCampaignWorldRuntime();
    // 내부 훅이 객체의 고정 주소를 참조하므로 복사 생성을 금지한다.
    RawCampaignWorldRuntime(const RawCampaignWorldRuntime&)=delete;
    // 내부 훅이 객체의 고정 주소를 참조하므로 복사 대입을 금지한다.
    RawCampaignWorldRuntime& operator=(const RawCampaignWorldRuntime&)=delete;
    // BeginLoad→실제 캠페인 부모→Graph(false) 이후 종료를 한 번 실행한다. 실패를 로드 완료로 바꾸지 않는다.
    void Load();
    // BeginLoad 뒤 실제 Player/CoreData/회복을 실행하고004b5f70에 원문 alternate를 전달한다. 전체 Editor 완료와 구별한다.
    void LoadExistingFort(const std::function<void()>& beforeWorld,std::int32_t alternate=0); // 부재에서 새 자료를 만든 경우 원문 alternate1을 보존한다.
    void FinishMissionPriests() const; //같은RawCampaignWorldLoad의실제923e0관문을외곽정확한순서에서재사용한다.
    // 검사/후속 미션 부모가 같은 Pool과 저장객체 몸체를 확인할 때 사용한다.
    const o::SidPool& Pool() const;
    // 저장 객체를 읽어 들이는 로더를 돌려준다.
    const o::RawFortObjectLoad& Objects() const;
    void ReadTerritory(std::uint32_t slot,std::span<std::uint8_t,120> output) const; // 같은 실제 Territory getter를 snapshot 부모에서도 재사용한다.
private:
    struct Impl; // 동일 Core와 실제 세 로더 몸체를 고정 주소에 소유한다.
    std::unique_ptr<Impl> impl_; // 공급한 상태와 객체는 이 구현보다 오래 살아야 한다.
};
}
